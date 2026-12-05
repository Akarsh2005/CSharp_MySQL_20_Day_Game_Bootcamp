using QuestHub.Models;
using QuestHub.Persistence;

namespace QuestHub.Data;

// One class per table. Only the data layer sees these.
public class PlayerEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public CharacterType CharacterType { get; set; }
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    public decimal Coins { get; set; }
    public int Xp { get; set; }
    public int Level { get; set; }
    public GameStatus Status { get; set; }
    public DateOnly GameStartDate { get; set; }
    public int DaysPassed { get; set; }
    public int Turns { get; set; }
    public int NextItemSlot { get; set; }
    public DateOnly? RuinsRewardDay { get; set; }
    public int RuinsRewardsToday { get; set; }
    public bool ClueFound { get; set; }
    public DateOnly? TigerDefeatedOn { get; set; }
    public bool GuardianDefeated { get; set; }
    public int? RiddleA { get; set; }
    public int? RiddleB { get; set; }
    public bool MapAnnounced { get; set; }
    public bool GateOpen { get; set; }
    public int? EquippedWeaponId { get; set; }
    public int? EquippedArmorId { get; set; }
    public int Version { get; set; }
    public DateTime? LastPlayedUtc { get; set; }   // added by the second migration

    // Navigation properties
    public ItemEntity? EquippedWeapon { get; set; }
    public ItemEntity? EquippedArmor { get; set; }
    public List<PlayerInventoryEntity> Inventory { get; set; } = [];
    public List<PlayerQuestEntity> Quests { get; set; } = [];
    public List<PlayerLocationEntity> Locations { get; set; } = [];
}

public class ItemEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public ItemCategory Category { get; set; }
    public decimal BasePrice { get; set; }
    public int Healing { get; set; }
    public int AttackBonus { get; set; }
    public int Defence { get; set; }
}

public class PlayerInventoryEntity
{
    public int PlayerId { get; set; }
    public int ItemId { get; set; }
    public int SlotNumber { get; set; }
    public int Quantity { get; set; }
    public ItemEntity Item { get; set; } = null!;
}

public class QuestEntity
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int RewardCoins { get; set; }
    public int RewardXp { get; set; }
    public int? DaysAllowed { get; set; }
}

public class QuestPrerequisiteEntity
{
    public string QuestId { get; set; } = "";
    public string RequiredQuestId { get; set; } = "";
}

public class PlayerQuestEntity
{
    public int PlayerId { get; set; }
    public string QuestId { get; set; } = "";
    public QuestStatus Status { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? CompletionDate { get; set; }
    public DateOnly? Deadline { get; set; }
    public bool RewardClaimed { get; set; }
}

// The primary key (PlayerId, QuestId) makes a second reward claim impossible
public class QuestRewardClaimEntity
{
    public int PlayerId { get; set; }
    public string QuestId { get; set; } = "";
    public int Coins { get; set; }
    public int Xp { get; set; }
    public DateOnly ClaimedOn { get; set; }
}

public class PlayerLocationEntity
{
    public int PlayerId { get; set; }
    public Location Location { get; set; }
}

public class AdventureEventEntity
{
    public long Id { get; set; }
    public int PlayerId { get; set; }
    public int Sequence { get; set; }
    public DateTime OccurredAt { get; set; }
    public EventType EventType { get; set; }
    public Location Location { get; set; }
    public string? EnemyName { get; set; }
    public string? QuestId { get; set; }
    public decimal CoinsChange { get; set; }
    public int DamageReceived { get; set; }
    public BattleResult? BattleResult { get; set; }
    public string Description { get; set; } = "";
}

public class EnemyEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int MaxHealth { get; set; }
    public int AttackDamage { get; set; }
    public int CoinReward { get; set; }
    public int XpReward { get; set; }
}

public class CombatHistoryEntity
{
    public long Id { get; set; }
    public int PlayerId { get; set; }
    public int EnemyId { get; set; }
    public long AdventureEventId { get; set; }
    public BattleResult Outcome { get; set; }
    public int DamageReceived { get; set; }
    public decimal CoinsReward { get; set; }
    public int XpReward { get; set; }
    public DateTime FoughtAt { get; set; }

    public AdventureEventEntity AdventureEvent { get; set; } = null!;
}
