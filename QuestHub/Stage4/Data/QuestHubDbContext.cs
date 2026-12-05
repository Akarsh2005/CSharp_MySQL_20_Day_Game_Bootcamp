using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using QuestHub.Models;
using QuestHub.Persistence;

namespace QuestHub.Data;

public class DateOnlyAsDate() : ValueConverter<DateOnly, DateTime>(
    date => date.ToDateTime(TimeOnly.MinValue), value => DateOnly.FromDateTime(value));

public class QuestHubDbContext(DbContextOptions<QuestHubDbContext> options) : DbContext(options)
{
    public DbSet<PlayerEntity> Players => Set<PlayerEntity>();
    public DbSet<ItemEntity> Items => Set<ItemEntity>();
    public DbSet<PlayerInventoryEntity> PlayerInventory => Set<PlayerInventoryEntity>();
    public DbSet<QuestEntity> Quests => Set<QuestEntity>();
    public DbSet<QuestPrerequisiteEntity> QuestPrerequisites => Set<QuestPrerequisiteEntity>();
    public DbSet<PlayerQuestEntity> PlayerQuests => Set<PlayerQuestEntity>();
    public DbSet<QuestRewardClaimEntity> QuestRewardClaims => Set<QuestRewardClaimEntity>();
    public DbSet<PlayerLocationEntity> PlayerLocations => Set<PlayerLocationEntity>();
    public DbSet<AdventureEventEntity> AdventureEvents => Set<AdventureEventEntity>();
    public DbSet<EnemyEntity> Enemies => Set<EnemyEntity>();
    public DbSet<CombatHistoryEntity> CombatHistory => Set<CombatHistoryEntity>();

    // Enums are stored as readable text, money as DECIMAL(10,2)
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<CharacterType>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ItemCategory>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<QuestStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<GameStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<Location>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<EventType>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<BattleResult>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<decimal>().HavePrecision(10, 2);
        // MySql.EntityFrameworkCore cannot read a DATE column straight into DateOnly
        configurationBuilder.Properties<DateOnly>().HaveConversion<DateOnlyAsDate>().HaveColumnType("date");
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<PlayerEntity>(e =>
        {
            e.ToTable("Players", t =>
            {
                t.HasCheckConstraint("CK_Players_Health", "Health >= 0 AND Health <= MaxHealth AND MaxHealth > 0");
                t.HasCheckConstraint("CK_Players_Coins", "Coins >= 0");
                t.HasCheckConstraint("CK_Players_Progress", "Xp >= 0 AND Level >= 1");
            });
            e.Property(p => p.Name).HasMaxLength(50).IsRequired();
            e.HasIndex(p => p.Name).IsUnique();
            e.Property(p => p.Version).IsConcurrencyToken();   // two writers cannot overwrite each other
            e.HasOne(p => p.EquippedWeapon).WithMany().HasForeignKey(p => p.EquippedWeaponId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.EquippedArmor).WithMany().HasForeignKey(p => p.EquippedArmorId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<ItemEntity>(e =>
        {
            e.ToTable("Items", t => t.HasCheckConstraint("CK_Items_Price", "BasePrice >= 0"));
            e.HasKey(i => i.Id);
            e.Property(i => i.Name).HasMaxLength(50).IsRequired();
            e.HasIndex(i => i.Name).IsUnique();
        });

        model.Entity<PlayerInventoryEntity>(e =>
        {
            e.ToTable("PlayerInventory", t => t.HasCheckConstraint("CK_PlayerInventory_Quantity", "Quantity > 0"));
            e.HasKey(i => new { i.PlayerId, i.ItemId });          // one row per player and item
            e.HasOne<PlayerEntity>().WithMany(p => p.Inventory).HasForeignKey(i => i.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.Item).WithMany().HasForeignKey(i => i.ItemId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<QuestEntity>(e =>
        {
            e.ToTable("Quests", t => t.HasCheckConstraint("CK_Quests_Reward", "RewardCoins >= 0 AND RewardXp >= 0"));
            e.Property(q => q.Id).HasMaxLength(5);
            e.Property(q => q.Title).HasMaxLength(100).IsRequired();
            e.HasIndex(q => q.Title).IsUnique();
            e.Property(q => q.Description).HasMaxLength(300).IsRequired();
        });

        model.Entity<QuestPrerequisiteEntity>(e =>
        {
            e.ToTable("QuestPrerequisites");
            e.HasKey(p => new { p.QuestId, p.RequiredQuestId });
            e.HasOne<QuestEntity>().WithMany().HasForeignKey(p => p.QuestId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<QuestEntity>().WithMany().HasForeignKey(p => p.RequiredQuestId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<PlayerQuestEntity>(e =>
        {
            e.ToTable("PlayerQuests", t => t.HasCheckConstraint("CK_PlayerQuests_Dates",
                "CompletionDate IS NULL OR (StartDate IS NOT NULL AND CompletionDate >= StartDate)"));
            e.HasKey(q => new { q.PlayerId, q.QuestId });
            e.HasIndex(q => new { q.PlayerId, q.Status });
            e.HasOne<PlayerEntity>().WithMany(p => p.Quests).HasForeignKey(q => q.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<QuestEntity>().WithMany().HasForeignKey(q => q.QuestId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<QuestRewardClaimEntity>(e =>
        {
            e.ToTable("QuestRewardClaims");
            e.HasKey(c => new { c.PlayerId, c.QuestId });
            e.HasOne<PlayerEntity>().WithMany().HasForeignKey(c => c.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<QuestEntity>().WithMany().HasForeignKey(c => c.QuestId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<PlayerLocationEntity>(e =>
        {
            e.ToTable("PlayerLocations");
            e.HasKey(l => new { l.PlayerId, l.Location });
            e.HasOne<PlayerEntity>().WithMany(p => p.Locations).HasForeignKey(l => l.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<AdventureEventEntity>(e =>
        {
            e.ToTable("AdventureEvents");
            e.Property(a => a.EnemyName).HasMaxLength(50);
            e.Property(a => a.QuestId).HasMaxLength(5);
            e.Property(a => a.Description).HasMaxLength(300).IsRequired();
            e.HasIndex(a => new { a.PlayerId, a.Sequence }).IsUnique();
            e.HasIndex(a => new { a.PlayerId, a.EventType });
            e.HasOne<PlayerEntity>().WithMany().HasForeignKey(a => a.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<QuestEntity>().WithMany().HasForeignKey(a => a.QuestId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<EnemyEntity>(e =>
        {
            e.ToTable("Enemies", t => t.HasCheckConstraint("CK_Enemies_Values", "MaxHealth > 0 AND AttackDamage >= 0"));
            e.Property(n => n.Name).HasMaxLength(50).IsRequired();
            e.HasIndex(n => n.Name).IsUnique();
        });

        model.Entity<CombatHistoryEntity>(e =>
        {
            e.ToTable("CombatHistory");
            e.HasIndex(c => new { c.PlayerId, c.EnemyId });
            e.HasOne<PlayerEntity>().WithMany().HasForeignKey(c => c.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<EnemyEntity>().WithMany().HasForeignKey(c => c.EnemyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.AdventureEvent).WithMany().HasForeignKey(c => c.AdventureEventId).OnDelete(DeleteBehavior.Cascade);
        });

        Seed(model);
    }

    // Reference data comes from the game classes, so the numbers are written only once
    private static void Seed(ModelBuilder model)
    {
        model.Entity<ItemEntity>().HasData(ItemCatalogue.All.Select((item, index) => new ItemEntity
        {
            Id = index + 1,
            Name = item.Name,
            Category = item.Category,
            BasePrice = item.BasePrice,
            Healing = (item as Consumable)?.Healing ?? 0,
            AttackBonus = (item as Weapon)?.AttackBonus ?? 0,
            Defence = (item as Armor)?.Defence ?? 0
        }));

        var quests = new QuestJournal().Quests;
        model.Entity<QuestEntity>().HasData(quests.Select(q => new QuestEntity
        {
            Id = q.Id,
            Title = q.Title,
            Description = q.Description,
            RewardCoins = q.Reward.Coins,
            RewardXp = q.Reward.Xp,
            DaysAllowed = q.DaysAllowed
        }));
        model.Entity<QuestPrerequisiteEntity>().HasData(quests.SelectMany(q =>
            q.Prerequisites.Select(p => new QuestPrerequisiteEntity { QuestId = q.Id, RequiredQuestId = p })));

        Enemy[] enemies = [new Frog(), new Snake(), new Tiger(), new TempleGuardian()];
        model.Entity<EnemyEntity>().HasData(enemies.Select((enemy, index) => new EnemyEntity
        {
            Id = index + 1,
            Name = enemy.Name,
            MaxHealth = enemy.MaxHealth,
            AttackDamage = enemy.AttackDamage,
            CoinReward = enemy.CoinReward,
            XpReward = enemy.XpReward
        }));
    }
}
