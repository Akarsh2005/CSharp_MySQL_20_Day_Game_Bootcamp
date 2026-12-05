using System.ComponentModel.DataAnnotations;
using QuestHub.Models;
using QuestHub.Persistence;

namespace QuestHub.Api;

// Request DTOs: only what a client is allowed to send. There is no way to set coins or quest status.
public record CreatePlayerRequest
{
    [Required, StringLength(50, MinimumLength = 1)]
    public string? Name { get; init; }

    [Required]
    public CharacterType? CharacterType { get; init; }
}

public record BuyItemRequest
{
    [Required, StringLength(50)]
    public string? ItemName { get; init; }

    [Required, Range(1, 99)]
    public int? Quantity { get; init; }
}

public record EquipRequest
{
    [Required, StringLength(50)]
    public string? ItemName { get; init; }
}

public record ExploreRequest
{
    [Required]
    public Location? Location { get; init; }

    [Range(1, 100)]
    public int? BonusGuess { get; init; }       // used if the number is 25, 50, 75 or 100

    [Range(0, 1000)]
    public int? Answer { get; init; }           // Ancient Ruins riddle answer
}

// Response DTOs: database entities are never returned
public record PlayerResponse(int Id, string Name, CharacterType CharacterType, int Health, int MaxHealth,
                             decimal Coins, int Level, int Xp, GameStatus Status, string? Weapon, string? Armor,
                             bool GateOpen, int Turns);

public record InventoryItemResponse(int Slot, string Name, ItemCategory Category, int Quantity, bool Equipped);

public record PurchaseResponse(string ItemName, int Quantity, decimal EntryFee, decimal ItemTotal, decimal CoinsLeft);

public record RiddleResponse(int A, int B, string Question);

public record ExploreResponse(Location Location, int? Number, RiddleResponse? Riddle, IReadOnlyList<string> Messages,
                              PlayerResponse Player);

public record QuestResponse(string Id, string Title, string Description, string Status, int RewardCoins, int RewardXp,
                            DateOnly? StartDate, DateOnly? CompletionDate, DateOnly? Deadline, bool CanComplete);

public record QuestCompletedResponse(string QuestId, IReadOnlyList<string> Messages, PlayerResponse Player);

public record HistoryResponse(int Id, DateTime Timestamp, string Type, string Location, string? EnemyName,
                              string? QuestId, decimal CoinsChange, int DamageReceived, string? Battle, string Description);

public record EnemyStatsResponse(string Enemy, int Wins, int Losses, int Escapes, double AverageDamage);

public record LocationEarningsResponse(string Location, decimal Earned);

public record AnalyticsResponse(int Events, decimal CoinsEarned, decimal CoinsSpent, decimal CoinsLost,
                                int DamageReceived, int BattlesWon, int BattlesLost, int QuestsCompleted,
                                int QuestRewardCoins, int QuestRewardXp,
                                IReadOnlyList<EnemyStatsResponse> Enemies,
                                IReadOnlyList<LocationEarningsResponse> Locations);
