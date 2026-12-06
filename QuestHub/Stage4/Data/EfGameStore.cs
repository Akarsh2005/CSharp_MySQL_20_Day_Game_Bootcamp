using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using QuestHub.Models;
using QuestHub.Persistence;

namespace QuestHub.Data;

// A point between two database writes. Tests use it to make a save fail half way through.
public interface ISaveCheckpoint
{
    Task AfterFirstWriteAsync();
}

public class NoCheckpoint : ISaveCheckpoint
{
    public Task AfterFirstWriteAsync() => Task.CompletedTask;
}

public class EfGameStore(QuestHubDbContext db, ISaveCheckpoint checkpoint) : IGameStore
{
    public Task<int?> FindIdAsync(string name, CancellationToken token = default) =>
        db.Players.Where(p => p.Name == name.Trim()).Select(p => (int?)p.Id).FirstOrDefaultAsync(token);

    public async Task<GameSnapshot?> LoadAsync(int playerId, CancellationToken token = default)
    {
        // Read-only load of the player and the parts needed to play. History is not loaded here.
        PlayerEntity? p = await db.Players.AsNoTracking().AsSplitQuery()
            .Include(x => x.EquippedWeapon)
            .Include(x => x.EquippedArmor)
            .Include(x => x.Inventory).ThenInclude(i => i.Item)
            .Include(x => x.Quests)
            .Include(x => x.Locations)
            .FirstOrDefaultAsync(x => x.Id == playerId, token);
        if (p == null) return null;

        int events = await db.AdventureEvents.CountAsync(e => e.PlayerId == playerId, token);

        return new GameSnapshot
        {
            PlayerId = p.Id,
            Version = p.Version,
            Name = p.Name,
            Type = p.CharacterType,
            Health = p.Health,
            MaxHealth = p.MaxHealth,
            Coins = p.Coins,
            Xp = p.Xp,
            Level = p.Level,
            Status = p.Status,
            GameStartDate = p.GameStartDate,
            DaysPassed = p.DaysPassed,
            Turns = p.Turns,
            NextItemSlot = p.NextItemSlot,
            RuinsRewardDay = p.RuinsRewardDay,
            RuinsRewardsToday = p.RuinsRewardsToday,
            ClueFound = p.ClueFound,
            TigerDefeatedOn = p.TigerDefeatedOn,
            GuardianDefeated = p.GuardianDefeated,
            RiddleA = p.RiddleA,
            RiddleB = p.RiddleB,
            MapAnnounced = p.MapAnnounced,
            GateOpen = p.GateOpen,
            Weapon = p.EquippedWeapon?.Name,
            Armor = p.EquippedArmor?.Name,
            Inventory = p.Inventory.Select(i => new ItemState(i.SlotNumber, i.Item.Name, i.Quantity)).ToList(),
            Quests = p.Quests.Select(q => new QuestState(q.QuestId, q.Status, q.StartDate, q.CompletionDate, q.Deadline)).ToList(),
            Visited = p.Locations.Select(l => l.Location).ToList(),
            EventCount = events
        };
    }

    public async Task<int> CreateAsync(GameSnapshot game, CancellationToken token = default)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        try
        {
            var player = new PlayerEntity { Name = game.Name, CharacterType = game.Type };
            var items = await ItemIdsAsync(token);
            CopyValues(game, player, items);
            player.Version = 1;
            db.Players.Add(player);
            await db.SaveChangesAsync(token);                  // the database now assigns the Id

            await SynchroniseAsync(game, player, items, token);
            await db.SaveChangesAsync(token);

            await checkpoint.AfterFirstWriteAsync();
            await AddEventsAsync(game, player.Id, token);
            await db.SaveChangesAsync(token);

            await transaction.CommitAsync(token);
            return player.Id;
        }
        catch (DbUpdateException ex) when (IsDuplicateKey(ex))
        {
            throw new DuplicatePlayerException(game.Name);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    // One transaction: player values, inventory, quests, reward claims and history are saved together.
    // If anything fails, disposing the uncommitted transaction rolls everything back.
    public async Task<int> SaveAsync(GameSnapshot game, CancellationToken token = default)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        try
        {
            PlayerEntity player = await db.Players.AsSplitQuery()
                .Include(p => p.Inventory)
                .Include(p => p.Quests)
                .Include(p => p.Locations)
                .FirstOrDefaultAsync(p => p.Id == game.PlayerId, token)
                ?? throw new SaveConflictException();
            if (player.Version != game.Version) throw new SaveConflictException();

            var items = await ItemIdsAsync(token);
            CopyValues(game, player, items);
            player.Version = game.Version + 1;
            await SynchroniseAsync(game, player, items, token);
            await db.SaveChangesAsync(token);                  // step 1: coins, items, quests

            await checkpoint.AfterFirstWriteAsync();
            await AddEventsAsync(game, player.Id, token);
            await db.SaveChangesAsync(token);                  // step 2: history

            await transaction.CommitAsync(token);              // both steps, or neither
            return game.Version + 1;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new SaveConflictException();
        }
        catch (DbUpdateException ex) when (IsDuplicateKey(ex))
        {
            throw new SaveConflictException();
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    // The whole history, for analytics and export
    public async Task<IReadOnlyList<AdventureRecord>> HistoryAsync(int playerId, CancellationToken token = default) =>
        await Records(EventsOf(playerId).OrderBy(e => e.Sequence)).ToListAsync(token);

    // Only the newest rows leave the database; they are returned oldest first
    public async Task<IReadOnlyList<AdventureRecord>> RecentHistoryAsync(int playerId, int take,
        CancellationToken token = default)
    {
        var newest = await Records(EventsOf(playerId).OrderByDescending(e => e.Sequence).Take(take)).ToListAsync(token);
        newest.Reverse();
        return newest;
    }

    private IQueryable<AdventureEventEntity> EventsOf(int playerId) =>
        db.AdventureEvents.AsNoTracking().Where(e => e.PlayerId == playerId);

    // A projection: only the columns the reports need
    private static IQueryable<AdventureRecord> Records(IQueryable<AdventureEventEntity> events) =>
        events.Select(e => new AdventureRecord(e.Sequence, e.OccurredAt, e.EventType, e.Location, e.EnemyName,
                                               e.QuestId, e.CoinsChange, e.DamageReceived, e.BattleResult, e.Description));

    private Task<Dictionary<string, int>> ItemIdsAsync(CancellationToken token) =>
        db.Items.AsNoTracking().ToDictionaryAsync(i => i.Name, i => i.Id, token);

    private static void CopyValues(GameSnapshot game, PlayerEntity player, Dictionary<string, int> items)
    {
        player.LastPlayedUtc = DateTime.UtcNow;
        player.Health = game.Health;
        player.MaxHealth = game.MaxHealth;
        player.Coins = game.Coins;
        player.Xp = game.Xp;
        player.Level = game.Level;
        player.Status = game.Status;
        player.GameStartDate = game.GameStartDate;
        player.DaysPassed = game.DaysPassed;
        player.Turns = game.Turns;
        player.NextItemSlot = game.NextItemSlot;
        player.RuinsRewardDay = game.RuinsRewardDay;
        player.RuinsRewardsToday = game.RuinsRewardsToday;
        player.ClueFound = game.ClueFound;
        player.TigerDefeatedOn = game.TigerDefeatedOn;
        player.GuardianDefeated = game.GuardianDefeated;
        player.RiddleA = game.RiddleA;
        player.RiddleB = game.RiddleB;
        player.MapAnnounced = game.MapAnnounced;
        player.GateOpen = game.GateOpen;
        player.EquippedWeaponId = game.Weapon == null ? null : items[game.Weapon];
        player.EquippedArmorId = game.Armor == null ? null : items[game.Armor];
    }

    // Make the child rows match the game
    private async Task SynchroniseAsync(GameSnapshot game, PlayerEntity player, Dictionary<string, int> items,
                                        CancellationToken token)
    {
        var wanted = game.Inventory.ToDictionary(i => items[i.Item]);
        player.Inventory.RemoveAll(row => !wanted.ContainsKey(row.ItemId));
        foreach (var (itemId, state) in wanted)
        {
            PlayerInventoryEntity? row = player.Inventory.Find(r => r.ItemId == itemId);
            if (row == null)
            {
                row = new PlayerInventoryEntity { PlayerId = player.Id, ItemId = itemId };
                player.Inventory.Add(row);
            }
            row.SlotNumber = state.Slot;
            row.Quantity = state.Quantity;
        }

        foreach (QuestState state in game.Quests)
        {
            PlayerQuestEntity? row = player.Quests.Find(r => r.QuestId == state.QuestId);
            if (row == null)
            {
                row = new PlayerQuestEntity { PlayerId = player.Id, QuestId = state.QuestId };
                player.Quests.Add(row);
            }
            row.Status = state.Status;
            row.StartDate = state.StartDate;
            row.CompletionDate = state.CompletionDate;
            row.Deadline = state.Deadline;
            row.RewardClaimed = state.Status == QuestStatus.Completed;
        }

        // Record each newly paid reward exactly once
        var claimed = await db.QuestRewardClaims.Where(c => c.PlayerId == player.Id)
            .Select(c => c.QuestId).ToListAsync(token);
        var journal = new QuestJournal();
        foreach (QuestState state in game.Quests)
        {
            if (state.Status != QuestStatus.Completed || claimed.Contains(state.QuestId)) continue;
            QuestReward reward = journal.Get(state.QuestId).Reward;
            db.QuestRewardClaims.Add(new QuestRewardClaimEntity
            {
                PlayerId = player.Id,
                QuestId = state.QuestId,
                Coins = reward.Coins,
                Xp = reward.Xp,
                ClaimedOn = state.CompletionDate!.Value
            });
        }

        foreach (Location location in game.Visited)
        {
            if (!player.Locations.Exists(l => l.Location == location))
                player.Locations.Add(new PlayerLocationEntity { PlayerId = player.Id, Location = location });
        }
    }

    private async Task AddEventsAsync(GameSnapshot game, int playerId, CancellationToken token)
    {
        if (game.NewEvents.Count == 0) return;
        var enemies = await db.Enemies.AsNoTracking().ToDictionaryAsync(e => e.Name, token);

        foreach (AdventureRecord record in game.NewEvents)
        {
            var row = new AdventureEventEntity
            {
                PlayerId = playerId,
                Sequence = record.Id,
                OccurredAt = record.Timestamp,
                EventType = record.Type,
                Location = record.Location,
                EnemyName = record.EnemyName,
                QuestId = record.QuestId,
                CoinsChange = record.CoinsChange,
                DamageReceived = record.DamageReceived,
                BattleResult = record.Battle,
                Description = record.Description
            };
            db.AdventureEvents.Add(row);

            if (record.Type == EventType.Combat && record.Battle is BattleResult outcome && record.EnemyName != null)
            {
                EnemyEntity enemy = enemies[record.EnemyName];
                db.CombatHistory.Add(new CombatHistoryEntity
                {
                    PlayerId = playerId,
                    EnemyId = enemy.Id,
                    AdventureEvent = row,
                    Outcome = outcome,
                    DamageReceived = record.DamageReceived,
                    CoinsReward = record.CoinsChange,
                    XpReward = outcome == BattleResult.Won ? enemy.XpReward : 0,
                    FoughtAt = record.Timestamp
                });
            }
        }
    }

    private static bool IsDuplicateKey(DbUpdateException ex) =>
        ex.InnerException is MySqlException { Number: 1062 };
}
