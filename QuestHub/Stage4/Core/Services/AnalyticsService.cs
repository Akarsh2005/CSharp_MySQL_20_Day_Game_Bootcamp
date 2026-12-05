using QuestHub.Models;

namespace QuestHub.Services;

public record EventSummary(EventType Type, Location Location, string Outcome);
public record EnemyStats(string Enemy, int Wins, int Losses, int Escapes, int Damage, double AverageDamage);
public record GroupStats(string Group, int Events, decimal Earned, decimal Spent, decimal Lost,
                         int Damage, int Wins, int Losses, double AverageDamagePerBattle);
public record QuestStatusStats(QuestStatus Status, int Quests, int CoinRewards, int XpRewards);
public record QuestReportRow(string Id, string Title, bool Completed, DateTime? CompletedAt, decimal Reward);

// LINQ queries only. Formatting for the screen or a file happens elsewhere.
public class AnalyticsService
{
    private readonly IAdventureHistory history;
    public AnalyticsService(IAdventureHistory history) => this.history = history;

    private IEnumerable<AdventureRecord> Records => history.Records;

    // ---------- filter and project: Where, Select ----------
    public List<Quest> CompletedQuests(QuestJournal journal) =>
        journal.Quests.Where(q => q.Status == QuestStatus.Completed).ToList();

    public List<AdventureRecord> Battles(BattleResult result) =>
        Records.Where(r => r.Type == EventType.Combat && r.Battle == result).ToList();

    public List<AdventureRecord> EventsAt(Location location) =>
        Records.Where(r => r.Location == location).ToList();

    public List<AdventureRecord> EarningsOver(decimal amount) =>
        Records.Where(r => r.CoinsChange > amount).ToList();

    public List<EventSummary> Summaries() =>
        Records.Select(r => new EventSummary(r.Type, r.Location, r.Description)).ToList();

    // ---------- sort and rank: OrderBy, ThenBy, Take ----------
    public List<AdventureRecord> Recent(int count = 5) =>
        Records.OrderByDescending(r => r.Timestamp).ThenByDescending(r => r.Id).Take(count).ToList();

    public List<Quest> QuestsByReward(QuestJournal journal) =>
        journal.Quests
            .OrderByDescending(q => q.RewardEarned?.Coins ?? 0)
            .ThenByDescending(q => q.RewardEarned?.Xp ?? 0)
            .ThenBy(q => q.Id)
            .ToList();

    public List<(Location Location, decimal Earned)> LocationsByCoinsEarned() =>
        Records.GroupBy(r => r.Location)
            .Select(g => (Location: g.Key, Earned: g.Where(r => r.CoinsChange > 0).Sum(r => r.CoinsChange)))
            .OrderByDescending(x => x.Earned)
            .ThenBy(x => x.Location)
            .ToList();

    // ---------- group and aggregate: GroupBy, Count, Sum, Average ----------
    public List<EnemyStats> EnemiesByVictories() =>
        Records.Where(r => r.Type == EventType.Combat && r.EnemyName != null)
            .GroupBy(r => r.EnemyName!)
            .Select(g => new EnemyStats(
                g.Key,
                g.Count(r => r.Battle == BattleResult.Won),
                g.Count(r => r.Battle == BattleResult.Lost),
                g.Count(r => r.Battle == BattleResult.Escaped),
                g.Sum(r => r.DamageReceived),
                g.Average(r => r.DamageReceived)))
            .OrderByDescending(s => s.Wins)
            .ThenBy(s => s.Enemy)
            .ToList();

    public List<GroupStats> ByEventType() => Group(r => r.Type.ToString());

    public List<GroupStats> ByLocation() => Group(r => r.Location.ToString());

    private List<GroupStats> Group(Func<AdventureRecord, string> key) =>
        Records.GroupBy(key).Select(g => Totals(g.Key, g.ToList())).OrderBy(s => s.Group).ToList();

    public GroupStats Overall() => Totals("All", Records.ToList());

    private static GroupStats Totals(string name, List<AdventureRecord> items)
    {
        // Materialised once, then reused
        var battles = items.Where(r => r.Type == EventType.Combat).ToList();
        return new GroupStats(
            name,
            items.Count,
            items.Where(r => r.CoinsChange > 0).Sum(r => r.CoinsChange),
            -items.Where(r => r.CoinsChange < 0 && r.Type == EventType.Purchase).Sum(r => r.CoinsChange),
            -items.Where(r => r.CoinsChange < 0 && r.Type != EventType.Purchase).Sum(r => r.CoinsChange),
            items.Sum(r => r.DamageReceived),
            battles.Count(r => r.Battle == BattleResult.Won),
            battles.Count(r => r.Battle == BattleResult.Lost),
            battles.Count == 0 ? 0 : battles.Average(r => r.DamageReceived));
    }

    public List<QuestStatusStats> ByQuestStatus(QuestJournal journal) =>
        journal.Quests.GroupBy(q => q.Status)
            .Select(g => new QuestStatusStats(g.Key, g.Count(), g.Sum(q => q.Reward.Coins), g.Sum(q => q.Reward.Xp)))
            .OrderBy(s => s.Status)
            .ToList();

    public (int Coins, int Xp) TotalQuestRewards(QuestJournal journal)
    {
        var done = CompletedQuests(journal);
        return (done.Sum(q => q.RewardEarned?.Coins ?? 0), done.Sum(q => q.RewardEarned?.Xp ?? 0));
    }

    // ---------- join: GroupJoin keeps quests that have no completion record ----------
    public List<QuestReportRow> QuestReport(QuestJournal journal) =>
        journal.Quests.GroupJoin(
            Records.Where(r => r.Type == EventType.QuestCompleted),
            quest => quest.Id,
            record => record.QuestId,
            (quest, matches) =>
            {
                AdventureRecord? done = matches.FirstOrDefault();
                return new QuestReportRow(quest.Id, quest.Title, done != null, done?.Timestamp, done?.CoinsChange ?? 0);
            }).ToList();

    // ---------- deferred execution against materialisation ----------
    public static (int Deferred, int Materialised) DeferredDemo()
    {
        var damage = new List<int> { 5, 20 };
        IEnumerable<int> deferred = damage.Where(d => d >= 10);   // defined, not run
        List<int> materialised = deferred.ToList();               // runs now and keeps a copy
        damage.Add(30);
        return (deferred.Count(), materialised.Count);            // 2 and 1
    }
}
