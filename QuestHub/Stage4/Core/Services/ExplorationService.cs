using QuestHub.Models;

namespace QuestHub.Services;

public class ExplorationService
{
    // Array: a fixed set of messages
    private static readonly string[] PenaltyMessages =
    {
        "You lost your coin pouch.",
        "You had to pay a security guard.",
        "You had to repair damaged tools."
    };

    private readonly IRandomSource random;

    // HashSet: each location is stored once
    private readonly HashSet<Location> visited = new();
    private readonly HashSet<Location> unlocked = new()
    {
        Location.Forest, Location.Cave, Location.Village, Location.AncientRuins
    };

    public IReadOnlyCollection<Location> Visited => visited;
    public IReadOnlyCollection<Location> Unlocked => unlocked;
    public int Turns { get; private set; }
    public bool GateOpen => unlocked.Contains(Location.LostTemple);

    public ExplorationService(IRandomSource random) => this.random = random;

    public void MarkVisited(Location location) => visited.Add(location);

    // Used only when a saved game is loaded
    public void Restore(IEnumerable<Location> savedVisited, bool gateOpen, int turns)
    {
        visited.UnionWith(savedVisited);
        Turns = turns;
        if (gateOpen) UnlockGate();
    }

    private void UnlockGate()
    {
        unlocked.Add(Location.LockedGate);
        unlocked.Add(Location.LostTemple);
    }

    public int Roll() => random.Next(1, 101);

    // Week 1 parity rules for the Forest and the Cave
    public List<string> Explore(Player player, Location location, int number)
    {
        if (location != Location.Forest && location != Location.Cave)
            throw new ArgumentException("Only the Forest and Cave use parity rules.");

        Turns++;
        MarkVisited(location);
        var messages = new List<string>();
        bool match = location == Location.Forest ? number % 2 != 0 : number % 2 == 0;

        if (match)
        {
            decimal gained = player.EarnExplorationCoins(location == Location.Forest ? 5m : 10m);
            messages.Add($"The number matches! You gained {gained:0.00} coins.");

            Quest keyQuest = player.Journal.Get(QuestJournal.ObtainKey);
            if (location == Location.Cave && keyQuest.Status == QuestStatus.InProgress && GiveKey(player))
                messages.Add("You found the Temple Key!");
        }
        else
        {
            decimal lost = Math.Min(player.Coins, 5m);
            player.SpendCoins(lost);
            messages.Add($"{PenaltyMessages[random.Next(0, PenaltyMessages.Length)]} You lost {lost:0.00} coins.");
            if (number % 3 == 0)
            {
                player.TakeDamage(10);
                messages.Add("You were injured! Health -10.");
            }
        }
        return messages;
    }

    public static bool IsBonusNumber(int number) => number % 25 == 0;

    public decimal ResolveBonus(Player player, int number, int guess) =>
        guess >= 1 && guess <= 100 && Math.Abs(guess - number) <= 10 ? player.EarnExplorationCoins(20m) : 0m;

    // 40% chance. Tigers can appear in both places; only a Forest Tiger counts for Q3
    public Enemy? RollEncounter()
    {
        if (random.Next(1, 101) > 40) return null;
        return random.Next(0, 3) switch
        {
            0 => new Frog(),
            1 => new Snake(),
            _ => new Tiger()
        };
    }

    // Reward for solving the Ruins challenge: coins, a potion or the key
    public string RuinsLoot(Player player)
    {
        int roll = random.Next(0, 3);
        if (roll == 2 && player.Journal.IsCompleted(QuestJournal.FindClue) && GiveKey(player))
            return "You found the Temple Key!";
        if (roll == 1)
        {
            player.Inventory.Add(ItemCatalogue.HealingPotion);
            return "You found a Healing Potion.";
        }
        return $"You found {player.EarnExplorationCoins(5m):0.00} coins.";
    }

    private bool GiveKey(Player player)
    {
        if (GateOpen || player.Inventory.Owns(ItemCatalogue.TempleKey)) return false;
        player.Inventory.Add(ItemCatalogue.TempleKey);
        return true;
    }

    // Consuming the key opens the gate for good
    public bool TryOpenGate(Player player)
    {
        if (GateOpen) return true;
        if (!player.Inventory.Remove(ItemCatalogue.TempleKey)) return false;
        UnlockGate();
        return true;
    }

    public bool CanEnterTemple(Player player) =>
        GateOpen && player.Journal.PrerequisitesMet(player.Journal.Get(QuestJournal.EnterTemple));
}
