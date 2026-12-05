using QuestHub.Models;
using QuestHub.Services;

namespace QuestHub.UI;

public class AnalyticsScreen
{
    private readonly AnalyticsService analytics;
    private readonly ExportScreen export;

    public AnalyticsScreen(AnalyticsService analytics, ExportScreen export)
    {
        this.analytics = analytics;
        this.export = export;
    }

    public async Task ShowAsync(Player player)
    {
        while (true)
        {
            Console.WriteLine("\n========== ADVENTURE ANALYTICS ==========");
            Console.WriteLine("1. Recent Events\n2. Enemy Statistics\n3. Quest Rewards\n4. Location Summary\n5. Export Analytics");
            Console.WriteLine("6. Filters\n7. Group Summaries\n8. Quest History Report\n9. Deferred Execution Demo\n0. Return to Main Menu");

            switch (Input.Text("Choose an option: "))
            {
                case "1": Records(analytics.Recent()); break;
                case "2": Enemies(); break;
                case "3": QuestRewards(player.Journal); break;
                case "4": Locations(); break;
                case "5": await export.ExportAllAsync(player, "reports"); break;
                case "6": Filters(player.Journal); break;
                case "7": Groups(player.Journal); break;
                case "8": QuestHistory(player.Journal); break;
                case "9": Deferred(); break;
                case "0": return;
                default: Console.WriteLine("Invalid selection."); break;
            }
        }
    }

    public static void Records(IReadOnlyCollection<AdventureRecord> records)
    {
        if (records.Count == 0) { Console.WriteLine("No matching records."); return; }
        Console.WriteLine("ID   Time      Event           Location      Coins     Damage  Description");
        foreach (AdventureRecord r in records)
            Console.WriteLine($"{r.Id,-5}{r.Timestamp:HH:mm:ss}  {r.Type,-16}{r.Location,-14}{r.CoinsChange,-10:0.00}{r.DamageReceived,-8}{r.Description}");
    }

    private void Enemies()
    {
        var stats = analytics.EnemiesByVictories();
        Console.WriteLine("\nENEMY STATISTICS");
        Console.WriteLine("Enemy              Wins  Losses  Escapes  Avg damage");
        foreach (EnemyStats s in stats)
            Console.WriteLine($"{s.Enemy,-19}{s.Wins,-6}{s.Losses,-8}{s.Escapes,-9}{s.AverageDamage:0.0}");
        Console.WriteLine($"Total battles: {stats.Sum(s => s.Wins + s.Losses + s.Escapes)}");
        Console.WriteLine($"Total victories: {stats.Sum(s => s.Wins)}");
        Console.WriteLine($"Total defeats: {stats.Sum(s => s.Losses)}");
    }

    private void QuestRewards(QuestJournal journal)
    {
        foreach (Quest q in analytics.QuestsByReward(journal))
            Console.WriteLine($"{q.Id}  {q.Title,-24}{q.RewardEarned?.Coins ?? 0} coins, {q.RewardEarned?.Xp ?? 0} XP");
        var total = analytics.TotalQuestRewards(journal);
        Console.WriteLine($"Total earned from completed quests: {total.Coins} coins, {total.Xp} XP");
    }

    private void Locations()
    {
        Console.WriteLine("\nLocations ranked by coins earned");
        foreach (var (location, earned) in analytics.LocationsByCoinsEarned())
            Console.WriteLine($"{location,-15}{earned:0.00}");
    }

    private void Filters(QuestJournal journal)
    {
        Console.WriteLine("1. Completed quests  2. Battles won  3. Battles lost  4. Events at a location");
        Console.WriteLine("5. Earned more than 10 coins  6. Short summary");
        switch (Input.Text("Choose a filter: "))
        {
            case "1":
                var done = analytics.CompletedQuests(journal);
                if (done.Count == 0) Console.WriteLine("No completed quests yet.");
                foreach (Quest q in done) Console.WriteLine($"{q.Id}  {q.Title}  {q.CompletionDate:yyyy-MM-dd}");
                break;
            case "2": Records(analytics.Battles(BattleResult.Won)); break;
            case "3": Records(analytics.Battles(BattleResult.Lost)); break;
            case "4":
                var places = Enum.GetValues<Location>();
                for (int i = 0; i < places.Length; i++) Console.WriteLine($"{i + 1}. {places[i]}");
                Records(analytics.EventsAt(places[Input.Number("Location: ", 1, places.Length) - 1]));
                break;
            case "5": Records(analytics.EarningsOver(10m)); break;
            case "6":
                foreach (EventSummary s in analytics.Summaries())
                    Console.WriteLine($"{s.Type,-16}{s.Location,-14}{s.Outcome}");
                break;
            default: Console.WriteLine("Invalid selection."); break;
        }
    }

    private void Groups(QuestJournal journal)
    {
        Table("By event type", analytics.ByEventType());
        Table("By location", analytics.ByLocation());
        Enemies();
        Console.WriteLine("\nBy quest status");
        foreach (QuestStatusStats s in analytics.ByQuestStatus(journal))
            Console.WriteLine($"{s.Status,-12} quests {s.Quests}, reward value {s.CoinRewards} coins, {s.XpRewards} XP");
    }

    private static void Table(string title, List<GroupStats> rows)
    {
        Console.WriteLine($"\n{title}");
        Console.WriteLine("Group           Events  Earned  Spent   Lost    Damage  Won  Lost  Avg dmg/battle");
        foreach (GroupStats g in rows)
            Console.WriteLine($"{g.Group,-16}{g.Events,-8}{g.Earned,-8:0.00}{g.Spent,-8:0.00}{g.Lost,-8:0.00}" +
                              $"{g.Damage,-8}{g.Wins,-5}{g.Losses,-6}{g.AverageDamagePerBattle:0.0}");
    }

    private void QuestHistory(QuestJournal journal)
    {
        foreach (QuestReportRow row in analytics.QuestReport(journal))
        {
            string when = row.CompletedAt?.ToString("yyyy-MM-dd HH:mm") ?? "incomplete";
            Console.WriteLine($"{row.Id}  {row.Title,-24}{when,-18}{row.Reward} coins");
        }
    }

    private static void Deferred()
    {
        var (deferred, materialised) = AnalyticsService.DeferredDemo();
        Console.WriteLine("A query is defined with Where, then an item is added to the list.");
        Console.WriteLine($"Deferred query count: {deferred} (runs now, so it sees the new item)");
        Console.WriteLine($"ToList() copy count : {materialised} (ran earlier, so it does not)");
    }
}

public class ExportScreen
{
    private readonly IAdventureHistory history;
    private readonly AnalyticsService analytics;
    private readonly FileService files;

    public ExportScreen(IAdventureHistory history, AnalyticsService analytics, FileService files)
    {
        this.history = history;
        this.analytics = analytics;
        this.files = files;
    }

    public async Task ShowAsync(Player player)
    {
        Console.WriteLine("\n1. Export history and report  2. Read a history file  3. Read a report file  4. Return");
        switch (Input.Text("Choose an option: "))
        {
            case "1":
                string folder = Input.Text("Folder (Enter for 'reports'): ");
                await ExportAllAsync(player, folder.Length == 0 ? "reports" : folder);
                break;
            case "2":
                LoadResult loaded = await files.LoadHistoryAsync(Input.Text("History file path: "));
                Console.WriteLine(loaded.Message);
                if (loaded.Success) AnalyticsScreen.Records(loaded.Records.TakeLast(10).ToList());
                break;
            case "3":
                var (success, lines, message) = await files.ReadAsync(Input.Text("Report file path: "));
                Console.WriteLine(message);
                if (success) Input.Show(lines);
                break;
            case "4": break;
            default: Console.WriteLine("Invalid selection."); break;
        }
    }

    public async Task ExportAllAsync(Player player, string folder)
    {
        Console.WriteLine("Exporting adventure report...");
        await ExportOneAsync(Path.Combine(folder, "adventure-history.csv"), ReportFormatter.History(history.Records));
        await ExportOneAsync(Path.Combine(folder, "adventure-report.csv"),
                             ReportFormatter.Summary(analytics, player.Journal));
    }

    private async Task ExportOneAsync(string path, IEnumerable<string> lines)
    {
        ExportResult result = await files.ExportAsync(path, lines);
        Console.WriteLine(result.Message);
        Console.WriteLine($"File: {result.Path}");
    }
}
