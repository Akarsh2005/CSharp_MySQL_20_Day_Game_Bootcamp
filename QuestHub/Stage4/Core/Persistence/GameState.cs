using QuestHub.Models;

namespace QuestHub.Persistence;

public enum GameStatus { Active, Won, Defeated }

public record ItemState(int Slot, string Item, int Quantity);

public record QuestState(string QuestId, QuestStatus Status, DateOnly? StartDate, DateOnly? CompletionDate, DateOnly? Deadline);

// Everything needed to continue a game after a restart. Plain data, no database code.
public record GameSnapshot
{
    public int PlayerId { get; init; }
    public int Version { get; init; }                 // changes on every save
    public required string Name { get; init; }
    public CharacterType Type { get; init; }
    public int Health { get; init; }
    public int MaxHealth { get; init; }
    public decimal Coins { get; init; }
    public int Xp { get; init; }
    public int Level { get; init; }
    public GameStatus Status { get; init; }
    public DateOnly GameStartDate { get; init; }
    public int DaysPassed { get; init; }
    public int Turns { get; init; }
    public int NextItemSlot { get; init; }
    public DateOnly? RuinsRewardDay { get; init; }
    public int RuinsRewardsToday { get; init; }
    public bool ClueFound { get; init; }
    public DateOnly? TigerDefeatedOn { get; init; }
    public bool GuardianDefeated { get; init; }
    public int? RiddleA { get; init; }
    public int? RiddleB { get; init; }
    public bool MapAnnounced { get; init; }
    public bool GateOpen { get; init; }
    public string? Weapon { get; init; }
    public string? Armor { get; init; }
    public IReadOnlyList<ItemState> Inventory { get; init; } = [];
    public IReadOnlyList<QuestState> Quests { get; init; } = [];
    public IReadOnlyList<Location> Visited { get; init; } = [];
    public int EventCount { get; init; }              // events already saved
    public IReadOnlyList<AdventureRecord> NewEvents { get; init; } = [];
}

// The boundary between the game and the database
public interface IGameStore
{
    Task<int?> FindIdAsync(string name, CancellationToken token = default);
    Task<GameSnapshot?> LoadAsync(int playerId, CancellationToken token = default);
    Task<int> CreateAsync(GameSnapshot game, CancellationToken token = default);

    // Saves all changes together, or none of them. Returns the new version.
    Task<int> SaveAsync(GameSnapshot game, CancellationToken token = default);

    Task<IReadOnlyList<AdventureRecord>> HistoryAsync(int playerId, CancellationToken token = default);
    Task<IReadOnlyList<AdventureRecord>> RecentHistoryAsync(int playerId, int take, CancellationToken token = default);
}

public class DuplicatePlayerException(string name) : Exception($"A player called '{name}' already exists.");

public class SaveConflictException() : Exception("The game was changed somewhere else. Load it again and retry.");
