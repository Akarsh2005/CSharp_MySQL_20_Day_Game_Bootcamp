using QuestHub.Models;

namespace QuestHub.Services;

public interface IAdventureHistory
{
    IReadOnlyList<AdventureRecord> Records { get; }

    AdventureRecord Add(EventType type, Location location, string description, decimal coins = 0m,
                        int damage = 0, string? enemy = null, string? questId = null, BattleResult? battle = null);
}

// The only place that stores history
public class AdventureHistory : IAdventureHistory
{
    private readonly IClock clock;
    private readonly List<AdventureRecord> records = new();

    public AdventureHistory(IClock clock) => this.clock = clock;

    public IReadOnlyList<AdventureRecord> Records => records;

    public AdventureRecord Add(EventType type, Location location, string description, decimal coins = 0m,
                               int damage = 0, string? enemy = null, string? questId = null, BattleResult? battle = null)
    {
        var record = new AdventureRecord(records.Count + 1, clock.Now, type, location, enemy, questId,
                                         coins, damage, battle, description);
        records.Add(record);
        return record;
    }
}

// Turns game results into history records
public class AdventureRecorder
{
    private readonly IAdventureHistory history;
    private readonly HashSet<string> recordedQuests = new();
    private int recordedLevel = 1;

    public AdventureRecorder(IAdventureHistory history) => this.history = history;

    public void Exploration(Location location, decimal coinsChange, int damage, string description) =>
        history.Add(EventType.Exploration, location, description, coinsChange, damage);

    public void Battle(Location location, CombatResult result)
    {
        BattleResult battle = result.Outcome switch
        {
            CombatOutcome.Victory => BattleResult.Won,
            CombatOutcome.Defeat => BattleResult.Lost,
            _ => BattleResult.Escaped
        };
        history.Add(EventType.Combat, location, $"{battle} against {result.EnemyName}", result.Coins,
                    result.DamageReceived, result.EnemyName, battle: battle);
    }

    public void Purchase(string what, decimal cost) =>
        history.Add(EventType.Purchase, Location.Village, $"Paid for {what}", -cost);

    public void ItemUse(Location location, string itemName) =>
        history.Add(EventType.ItemUse, location, $"Used {itemName}");

    public void End(Location location, bool won) =>
        history.Add(won ? EventType.Victory : EventType.Defeat, location,
                    won ? "Claimed the treasure" : "The adventurer was defeated");

    // Records quests and level-ups that have not been recorded yet, once each
    public void SyncProgress(Player player, Location location)
    {
        foreach (Quest quest in player.Journal.Quests)
        {
            if (quest.Status == QuestStatus.Completed && recordedQuests.Add(quest.Id))
                history.Add(EventType.QuestCompleted, location, $"Completed {quest.Title}",
                            quest.RewardEarned?.Coins ?? 0, questId: quest.Id);
        }

        while (recordedLevel < player.Level)
        {
            recordedLevel++;
            history.Add(EventType.LevelUp, location, $"Reached level {recordedLevel}");
        }
    }
}
