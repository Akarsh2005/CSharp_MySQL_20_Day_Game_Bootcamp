namespace QuestHub.Models;

public enum EventType { Exploration, Combat, QuestCompleted, Purchase, ItemUse, LevelUp, Victory, Defeat }

public enum BattleResult { Won, Lost, Escaped }

// One thing that happened. CoinsChange is positive for gains and negative for coins that left the purse.
public record AdventureRecord(
    int Id,
    DateTime Timestamp,
    EventType Type,
    Location Location,
    string? EnemyName,
    string? QuestId,
    decimal CoinsChange,
    int DamageReceived,
    BattleResult? Battle,
    string Description);
