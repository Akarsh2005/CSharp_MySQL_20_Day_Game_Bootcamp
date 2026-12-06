using QuestHub.Models;
using QuestHub.Services;
using QuestHub.UI;

namespace QuestHub;

// Menu coordination only; the rules live in the services
public class Game
{
    private const decimal TreasureMapCoins = 50m;
    private const string LogPath = "logs/questhub.log";

    private readonly IRandomSource random;
    private readonly GameClock clock = new();
    private readonly IDiagnosticLog log = new FileDiagnosticLog(LogPath);
    private readonly QuestService quests;
    private readonly ExplorationService exploration;
    private readonly RuinsService ruins;
    private readonly ShopService shop;
    private readonly AdventureRecorder recorder;
    private readonly CombatScreen combat;
    private readonly AnalyticsScreen analyticsScreen;
    private readonly ExportScreen exportScreen;
    private Player player = null!;
    private Location location = Location.Village;   // where the last action happened
    private bool playing = true;
    private bool mapAnnounced;

    public Game(int? seed)
    {
        random = new RandomSource(seed);
        quests = new QuestService(clock);
        exploration = new ExplorationService(random);
        ruins = new RuinsService(random, clock, quests, exploration);
        shop = new ShopService(random);

        var history = new AdventureHistory(clock);
        var analytics = new AnalyticsService(history);
        recorder = new AdventureRecorder(history);
        combat = new CombatScreen(new CombatService(random), recorder);
        exportScreen = new ExportScreen(history, analytics, new FileService(log));
        analyticsScreen = new AnalyticsScreen(analytics, exportScreen);
    }

    public async Task RunAsync()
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
            Console.WriteLine("6. View Quest Journal\n7. Explore Ancient Ruins\n8. Enter Locked Gate");
            Console.WriteLine("9. Adventure Analytics\n10. Export Adventure Report\n11. Exit Game");
            string choice = Input.Text("Choose an option: ");

            try
            {
                await HandleAsync(choice);
                if (playing) await AfterActionAsync();
            }
            catch (Exception ex)
            {
                // Last line of defence: record the details and keep the game running
                log.Error($"Menu option '{choice}'", ex);
                Console.WriteLine($"Something went wrong. Details were saved to {LogPath}.");
            }
        }
        Console.WriteLine("Thanks for playing!");
    }

    private async Task HandleAsync(string choice)
    {
        switch (choice)
        {
            case "1": Explore(Location.Forest); break;
            case "2": Explore(Location.Cave); break;
            case "3":
                location = Location.Village;
                if (player.Coins >= ShopService.EntryFee) exploration.MarkVisited(Location.Village);
                ShopScreen.Show(player, shop, recorder);
                break;
            case "4": InventoryScreen.Show(player, recorder, location); break;
            case "5": ShowStatus(); break;
            case "6": JournalScreen.Show(player, quests, clock); break;
            case "7": ExploreRuins(); break;
            case "8": await EnterGateAsync(); break;
            case "9": await analyticsScreen.ShowAsync(player); break;
            case "10": await exportScreen.ShowAsync(player); break;
            case "11": playing = !Input.Confirm("Are you sure you want to exit? (y/n): "); break;
            default: Console.WriteLine("Invalid option. Please choose 1 to 11."); break;
        }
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

    private void Explore(Location place)
    {
        location = place;
        decimal coinsBefore = player.Coins;
        int healthBefore = player.Health;

        int number = exploration.Roll();
        Console.WriteLine($"\nYou explore the {place}. Random number: {number}");
        Input.Show(exploration.Explore(player, place, number));

        if (player.Health > 0 && ExplorationService.IsBonusNumber(number))
        {
            int guess = Input.Number("Bonus pouch! Guess a number from 1 to 100: ", 1, 100);
            decimal won = exploration.ResolveBonus(player, number, guess);
            Console.WriteLine(won > 0
                ? $"The number was {number}. Close enough! You win {won:0.00} coins."
                : $"The number was {number}. No bonus.");
        }
        recorder.Exploration(place, player.Coins - coinsBefore, healthBefore - player.Health, $"Rolled {number}");

        if (player.Health > 0)
        {
            Enemy? enemy = exploration.RollEncounter();
            if (enemy != null)
            {
                CombatResult result = combat.Fight(player, enemy, place);
                recorder.Battle(place, result);
                if (result.Outcome == CombatOutcome.Victory) Input.Show(quests.EnemyDefeated(player, enemy, place));
            }
        }
        Console.WriteLine($"\nHealth: {player.Health} / {player.MaxHealth}\nCoins: {player.Coins:0.00}");
    }

    private void ExploreRuins()
    {
        location = Location.AncientRuins;
        Console.WriteLine("\nYou enter the Ancient Ruins. A stone door asks a riddle.");
        RuinsChallenge challenge = ruins.NewChallenge();
        int answer = Input.Number($"What is {challenge.A} x {challenge.B}? ", 0, 1000);

        decimal coinsBefore = player.Coins;
        RuinsResult result = ruins.Solve(player, challenge, answer);
        Console.WriteLine(result.Message);
        Input.Show(result.QuestMessages);

        // Quest coins are recorded with the quest, so they are not counted twice here
        decimal questCoins = result.QuestMessages.Count > 0 ? player.Journal.Get(QuestJournal.FindClue).RewardEarned?.Coins ?? 0 : 0;
        recorder.Exploration(location, player.Coins - coinsBefore - questCoins, result.Damage, result.Message);
    }

    private async Task EnterGateAsync()
    {
        location = Location.LockedGate;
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

        location = Location.LostTemple;
        exploration.MarkVisited(Location.LostTemple);
        quests.Start(player, QuestJournal.EnterTemple);
        var guardian = new TempleGuardian();
        CombatResult result = combat.Fight(player, guardian, location);
        recorder.Battle(location, result);
        if (result.Outcome != CombatOutcome.Victory) return;

        Input.Text("Press Enter to claim the treasure...");
        var results = new List<string>();
        quests.TryComplete(player, QuestJournal.EnterTemple, results);
        Input.Show(results);
        recorder.SyncProgress(player, location);
        recorder.End(location, won: true);
        Console.WriteLine("\nVICTORY! You claimed the treasure of the Lost Temple!");
        ShowStatus();
        await OfferFinalReportAsync();
    }

    // The game is over, but the history can still be exported
    private async Task OfferFinalReportAsync()
    {
        playing = false;
        if (Input.Confirm("Export your adventure report before leaving? (y/n): "))
            await exportScreen.ExportAllAsync(player, "reports");
    }

    private async Task AfterActionAsync()
    {
        if (player.Health == 0)
        {
            recorder.SyncProgress(player, location);
            recorder.End(location, won: false);
            Console.WriteLine("\nYou have been defeated.");
            ShowStatus();
            await OfferFinalReportAsync();
            return;
        }

        Input.Show(quests.Update(player));
        recorder.SyncProgress(player, location);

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
