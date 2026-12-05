using QuestHub.Models;
using QuestHub.Persistence;
using QuestHub.Services;
using QuestHub.UI;

namespace QuestHub;

// Menu coordination only. The rules are in Core and the database code is in Data.
public class Game
{
    private const string LogPath = "logs/questhub.log";

    private readonly IGameStore store;
    private readonly IRandomSource random;
    private readonly IDiagnosticLog log = new FileDiagnosticLog(LogPath);
    private readonly CombatScreen combat = new();
    private GameSession session = null!;
    private Location location = Location.Village;   // where the last action happened
    private bool playing = true;

    public Game(IGameStore store, int? seed)
    {
        this.store = store;
        random = new RandomSource(seed);
    }

    private Player Player => session.Player;

    public async Task<int> RunAsync()
    {
        Console.WriteLine("========================================");
        Console.WriteLine("     QUESTHUB: THE LOST TEMPLE");
        Console.WriteLine("========================================");
        try
        {
            await LoadOrCreateAsync();
        }
        catch (Exception ex)
        {
            log.Error("Start the game", ex);
            Console.WriteLine($"Cannot reach the database. Is MySQL running? Details are in {LogPath}.");
            return 1;
        }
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
            catch (GameRuleException ex)
            {
                Console.WriteLine(ex.Message);
            }
            catch (Exception ex)
            {
                // Last line of defence: record the details and go back to the last saved game
                log.Error($"Menu option '{choice}'", ex);
                Console.WriteLine(ex is SaveConflictException ? ex.Message : $"Something went wrong. Details were saved to {LogPath}.");
                await ReloadAsync();
            }
        }
        Console.WriteLine("Your progress is saved. Thanks for playing!");
        return 0;
    }

    private async Task LoadOrCreateAsync()
    {
        string name = Input.Text("Enter your name: ");
        while (name.Length is 0 or > 50)
        {
            Console.WriteLine("Enter a name of 1 to 50 characters.");
            name = Input.Text("Enter your name: ");
        }

        int? id = await store.FindIdAsync(name);
        if (id != null)
        {
            session = GameSession.Restore((await store.LoadAsync(id.Value))!, random);
            Console.WriteLine($"\nWelcome back, {Player.Name}! (player id {session.PlayerId})");
            if (session.Status != GameStatus.Active)
                Console.WriteLine($"This adventure is finished ({session.Status}). You can still view status and reports.");
            return;
        }

        Console.WriteLine("New adventurer!");
        Console.WriteLine("1. Warrior (-5 physical damage)\n2. Ranger (+10% exploration coins)\n3. Healer (+5 from potions)");
        var type = (CharacterType)(Input.Number("Choose your character: ", 1, 3) - 1);
        session = GameSession.CreateNew(name, type, random);
        int newId = await store.CreateAsync(session.Snapshot());
        session.MarkSaved(newId, 1);
        Console.WriteLine($"Saved as player id {newId}.");
    }

    // Everything changed since the last save is stored in one transaction
    private async Task SaveAsync()
    {
        int version = await store.SaveAsync(session.Snapshot());
        session.MarkSaved(session.PlayerId, version);
    }

    private async Task ReloadAsync()
    {
        try
        {
            session = GameSession.Restore((await store.LoadAsync(session.PlayerId))!, random);
            Console.WriteLine("Your last saved game has been loaded again.");
        }
        catch (Exception ex)
        {
            log.Error("Reload after a failure", ex);
            Console.WriteLine("The database is not available, so the game must stop.");
            playing = false;
        }
    }

    private async Task HandleAsync(string choice)
    {
        switch (choice)
        {
            case "1": Explore(Location.Forest); break;
            case "2": Explore(Location.Cave); break;
            case "3":
                location = Location.Village;
                await ShopScreen.ShowAsync(session, SaveAsync);
                break;
            case "4": await InventoryScreen.ShowAsync(session, location, SaveAsync); break;
            case "5": ShowStatus(); break;
            case "6": await JournalScreen.ShowAsync(session, SaveAsync); break;
            case "7": ExploreRuins(); break;
            case "8": EnterGate(); break;
            case "9": await (await ReportsAsync()).Analytics.ShowAsync(Player); break;
            case "10": await (await ReportsAsync()).Export.ShowAsync(Player); break;
            case "11": playing = !Input.Confirm("Are you sure you want to exit? (y/n): "); break;
            default: Console.WriteLine("Invalid option. Please choose 1 to 11."); break;
        }
    }

    // Reports are built from the history stored in the database, including earlier sessions
    private async Task<(AnalyticsScreen Analytics, ExportScreen Export)> ReportsAsync()
    {
        var history = new AdventureHistory(session.Clock, await store.HistoryAsync(session.PlayerId));
        var analytics = new AnalyticsService(history);
        var export = new ExportScreen(history, analytics, new FileService(log));
        return (new AnalyticsScreen(analytics, export), export);
    }

    private void Explore(Location place)
    {
        location = place;
        ExplorationStep step = session.BeginExploration(place);
        Console.WriteLine($"\nYou explore the {place}. Random number: {step.Number}");
        Input.Show(step.Messages);

        int? guess = step.BonusDue ? Input.Number("Bonus pouch! Guess a number from 1 to 100: ", 1, 100) : null;
        ExplorationOutcome outcome = session.CompleteExploration(step, guess);
        if (step.BonusDue)
            Console.WriteLine(outcome.BonusWon > 0
                ? $"The number was {step.Number}. Close enough! You win {outcome.BonusWon:0.00} coins."
                : $"The number was {step.Number}. No bonus.");

        if (outcome.Enemy is Enemy enemy)
        {
            CombatResult result = combat.Fight(session, enemy, place);
            Input.Show(session.FinishBattle(place, enemy, result));
        }
        Console.WriteLine($"\nHealth: {Player.Health} / {Player.MaxHealth}\nCoins: {Player.Coins:0.00}");
    }

    private void ExploreRuins()
    {
        location = Location.AncientRuins;
        RuinsChallenge challenge = session.NewRiddle();
        Console.WriteLine("\nYou enter the Ancient Ruins. A stone door asks a riddle.");
        int answer = Input.Number($"What is {challenge.A} x {challenge.B}? ", 0, 1000);

        RuinsResult result = session.AnswerRiddle(answer);
        Console.WriteLine(result.Message);
        Input.Show(result.QuestMessages);
    }

    private void EnterGate()
    {
        location = Location.LockedGate;
        GateResult gate = session.OpenGate();
        if (gate.State == GateState.Locked)
        {
            Console.WriteLine("The gate is locked. You need the Temple Key: complete 'Find the Clue',");
            Console.WriteLine("then explore the Cave (even number) or solve riddles in the Ancient Ruins.");
            return;
        }
        if (gate.KeyUsed) Console.WriteLine("You use the Temple Key. The gate opens!");
        if (gate.State == GateState.Sealed)
        {
            Console.WriteLine("The Temple stays sealed until quests Q1, Q2 and Q3 are completed.");
            return;
        }

        location = Location.LostTemple;
        Enemy guardian = gate.Guardian!;
        CombatResult result = combat.Fight(session, guardian, location);
        session.FinishBattle(location, guardian, result);
        if (result.Outcome != CombatOutcome.Victory) return;

        Input.Text("Press Enter to claim the treasure...");
        Input.Show(session.DefeatGuardian());
        Console.WriteLine("\nVICTORY! You claimed the treasure of the Lost Temple!");
        ShowStatus();
    }

    private async Task AfterActionAsync()
    {
        bool wasActive = session.Status == GameStatus.Active;
        List<string> messages = session.AfterAction(location);
        Input.Show(messages);
        await SaveAsync();

        bool defeated = wasActive && session.Status == GameStatus.Defeated;
        bool justWon = session.Status == GameStatus.Won && location == Location.LostTemple;
        if (!defeated && !justWon) return;

        if (defeated) ShowStatus();
        if (Input.Confirm("Export your adventure report before leaving? (y/n): "))
            await (await ReportsAsync()).Export.ExportAllAsync(Player, "reports");
        playing = false;
    }

    private void ShowStatus()
    {
        ExplorationService exploration = session.Exploration;
        Console.WriteLine($"\nPlayer: {Player.Name}\nCharacter: {Player.Type}\nLevel: {Player.Level}\nXP: {Player.Xp % 100} / 100");
        Console.WriteLine($"Health: {Player.Health} / {Player.MaxHealth}\nCoins: {Player.Coins:0.00}");
        Console.WriteLine($"Weapon: {Player.Equipment.Weapon?.Name ?? "none"}\nArmor: {Player.Equipment.Armor?.Name ?? "none"}");
        Console.WriteLine($"Inventory quantity: {Player.Inventory.TotalQuantity}");
        Console.WriteLine($"Unlocked locations: {string.Join(", ", exploration.Unlocked)}");
        Console.WriteLine($"Visited locations ({exploration.Visited.Count}): {string.Join(", ", exploration.Visited)}");
        Console.WriteLine($"Exploration turns: {exploration.Turns}");
    }
}
