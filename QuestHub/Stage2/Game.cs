using QuestHub.Models;
using QuestHub.Services;
using QuestHub.UI;

namespace QuestHub;

// Menu coordination only; the rules live in the services
public class Game
{
    private const decimal TreasureMapCoins = 50m;

    private readonly IRandomSource random;
    private readonly GameClock clock = new();
    private readonly QuestService quests;
    private readonly ExplorationService exploration;
    private readonly ShopService shop;
    private readonly CombatScreen combat;
    private Player player = null!;
    private bool playing = true;
    private bool mapAnnounced;

    public Game(int? seed)
    {
        random = new RandomSource(seed);
        quests = new QuestService(clock);
        exploration = new ExplorationService(random);
        shop = new ShopService(random);
        combat = new CombatScreen(new CombatService(random));
    }

    public void Run()
    {
        Console.WriteLine("========================================");
        Console.WriteLine("     QUESTHUB: THE LOST TEMPLE");
        Console.WriteLine("========================================");
        player = CreatePlayer();
        quests.Start(player, QuestJournal.FindClue);
        ShowStatus();

        while (playing)
        {
            Console.WriteLine();
            Console.WriteLine("1. Explore Forest\n2. Explore Cave\n3. Visit Village\n4. View Inventory\n5. View Player Status");
            Console.WriteLine("6. View Quest Journal\n7. Explore Ancient Ruins\n8. Enter Locked Gate\n9. Exit Game");

            switch (Input.Text("Choose an option: "))
            {
                case "1": Explore(Location.Forest); break;
                case "2": Explore(Location.Cave); break;
                case "3":
                    if (player.Coins >= ShopService.EntryFee) exploration.MarkVisited(Location.Village);
                    ShopScreen.Show(player, shop);
                    break;
                case "4": InventoryScreen.Show(player); break;
                case "5": ShowStatus(); break;
                case "6": JournalScreen.Show(player, quests, clock); break;
                case "7": ExploreRuins(); break;
                case "8": EnterGate(); break;
                case "9": playing = !Input.Confirm("Are you sure you want to exit? (y/n): "); break;
                default: Console.WriteLine("Invalid option. Please choose 1 to 9."); break;
            }

            if (playing) AfterAction();
        }
        Console.WriteLine("Thanks for playing!");
    }

    private static Player CreatePlayer()
    {
        string name = Input.Text("Enter your name: ");
        while (name.Length == 0)
        {
            Console.WriteLine("Name cannot be blank.");
            name = Input.Text("Enter your name: ");
        }

        Console.WriteLine("1. Warrior (-5 physical damage)\n2. Ranger (+10% exploration coins)\n3. Healer (+5 from potions)");
        var type = (CharacterType)(Input.Number("Choose your character: ", 1, 3) - 1);
        return new Player(name, type);
    }

    private void Explore(Location location)
    {
        int number = exploration.Roll();
        Console.WriteLine($"\nYou explore the {location}. Random number: {number}");
        Input.Show(exploration.Explore(player, location, number));

        if (player.Health > 0 && ExplorationService.IsBonusNumber(number))
        {
            int guess = Input.Number("Bonus pouch! Guess a number from 1 to 100: ", 1, 100);
            decimal won = exploration.ResolveBonus(player, number, guess);
            Console.WriteLine(won > 0
                ? $"The number was {number}. Close enough! You win {won:0.00} coins."
                : $"The number was {number}. No bonus.");
        }

        if (player.Health > 0)
        {
            Enemy? enemy = exploration.RollEncounter();
            if (enemy != null && combat.Fight(player, enemy).Outcome == CombatOutcome.Victory)
                Input.Show(quests.EnemyDefeated(player, enemy, location));
        }
        Console.WriteLine($"\nHealth: {player.Health} / {player.MaxHealth}\nCoins: {player.Coins:0.00}");
    }

    private void ExploreRuins()
    {
        exploration.MarkVisited(Location.AncientRuins);
        Console.WriteLine("\nYou enter the Ancient Ruins. A stone door asks a riddle.");
        int a = random.Next(2, 10);
        int b = random.Next(2, 10);

        if (Input.Number($"What is {a} x {b}? ", 0, 1000) != a * b)
        {
            player.TakeDamage(10);
            Console.WriteLine($"Wrong! A trap hits you. Health: {player.Health}");
            return;
        }

        if (!player.Journal.IsCompleted(QuestJournal.FindClue))
        {
            Console.WriteLine("You discover an inscription: the Temple Clue!");
            var messages = new List<string>();
            quests.TryComplete(player, QuestJournal.FindClue, messages);
            Input.Show(messages);
        }
        else
        {
            Console.WriteLine(exploration.RuinsLoot(player));
        }
    }

    private void EnterGate()
    {
        exploration.MarkVisited(Location.LockedGate);
        bool wasOpen = exploration.GateOpen;
        if (!exploration.TryOpenGate(player))
        {
            Console.WriteLine("The gate is locked. You need the Temple Key: complete 'Find the Clue',");
            Console.WriteLine("then explore the Cave (even number) or solve riddles in the Ancient Ruins.");
            return;
        }
        if (!wasOpen) Console.WriteLine("You use the Temple Key. The gate opens!");

        if (!exploration.CanEnterTemple(player))
        {
            Console.WriteLine("The Temple stays sealed until quests Q1, Q2 and Q3 are completed.");
            return;
        }

        exploration.MarkVisited(Location.LostTemple);
        quests.Start(player, QuestJournal.EnterTemple);
        var guardian = new TempleGuardian();
        if (combat.Fight(player, guardian).Outcome != CombatOutcome.Victory) return;

        Input.Text("Press Enter to claim the treasure...");
        var results = new List<string>();
        quests.TryComplete(player, QuestJournal.EnterTemple, results);
        Input.Show(results);
        Console.WriteLine("\nVICTORY! You claimed the treasure of the Lost Temple!");
        ShowStatus();
        playing = false;
    }

    private void AfterAction()
    {
        if (player.Health == 0)
        {
            Console.WriteLine("\nYou have been defeated.");
            ShowStatus();
            playing = false;
            return;
        }

        Input.Show(quests.Update(player));

        // The Week 1 goal of 50 coins completes Stage 1; the game continues to the Lost Temple
        if (!mapAnnounced && player.Coins >= TreasureMapCoins)
        {
            mapAnnounced = true;
            Console.WriteLine("\n==== STAGE 1 COMPLETE: 50 coins, the first treasure is unlocked! ====\n" +
                              "You found a clue to the Lost Temple. Stage 2: finish the quests and defeat the Guardian.");
        }
    }

    private void ShowStatus()
    {
        Console.WriteLine($"\nPlayer: {player.Name}\nCharacter: {player.Type}\nLevel: {player.Level}\nXP: {player.Xp % 100} / 100");
        Console.WriteLine($"Health: {player.Health} / {player.MaxHealth}\nCoins: {player.Coins:0.00}");
        Console.WriteLine($"Weapon: {player.Equipment.Weapon?.Name ?? "none"}\nArmor: {player.Equipment.Armor?.Name ?? "none"}");
        Console.WriteLine($"Inventory quantity: {player.Inventory.TotalQuantity}");
        Console.WriteLine($"Unlocked locations: {string.Join(", ", exploration.Unlocked)}");
        Console.WriteLine($"Visited locations ({exploration.Visited.Count}): {string.Join(", ", exploration.Visited)}");
        Console.WriteLine($"Exploration turns: {exploration.Turns}");
    }
}
