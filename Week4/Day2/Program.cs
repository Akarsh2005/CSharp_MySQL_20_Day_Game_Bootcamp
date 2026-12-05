// Week 4, Day 2 (Day 17): Entity Framework Core: DbContext, relationships and async queries
// Needs the QuestHub MySQL container: run QuestHub/Stage4/setup.ps1 once.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().AddEnvironmentVariables().Build();
string? baseConnection = configuration.GetConnectionString("QuestHubLessons");
if (baseConnection == null)
{
    Console.WriteLine("No connection string. Run QuestHub/Stage4/setup.ps1 first.");
    return;
}
// A separate throw-away database for this lesson
string connection = new MySqlConnectionStringBuilder(baseConnection) { Database = "questhub_lessons_day2" }.ConnectionString;

await using (var db = new LessonContext(connection))
{
    await db.Database.EnsureDeletedAsync();
    await db.Database.EnsureCreatedAsync();        // lesson only: the game uses migrations

    var arya = new Hero { Name = "Arya", Coins = 20 };
    arya.Items.Add(new BagItem { Name = "Food", Quantity = 2 });
    db.Heroes.Add(arya);
    db.Heroes.Add(new Hero { Name = "Bran", Coins = 5 });
    await db.SaveChangesAsync();                   // one transaction for all of it
    Console.WriteLine($"Saved Arya with id {arya.Id}");
}

await using (var db = new LessonContext(connection))
{
    // Change tracking: load, change, save
    Hero? hero = await db.Heroes.Include(h => h.Items).FirstOrDefaultAsync(h => h.Name == "Arya");
    if (hero == null) return;                      // always handle a missing record
    Console.WriteLine($"Loaded {hero.Name} with {hero.Items.Count} item row(s)");
    hero.Coins -= 5;
    hero.Items[0].Quantity++;
    await db.SaveChangesAsync();
}

await using (var db = new LessonContext(connection))
{
    // Projection: ask only for what the report needs
    var report = await db.Heroes.AsNoTracking()
        .OrderBy(h => h.Name)
        .Select(h => new { h.Name, h.Coins, Items = h.Items.Sum(i => i.Quantity) })
        .ToListAsync();
    foreach (var row in report) Console.WriteLine($"{row.Name}: {row.Coins} coins, {row.Items} items");

    // A database rule broken
    db.Heroes.Add(new Hero { Name = "Arya", Coins = 1 });
    try
    {
        await db.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
        Console.WriteLine("Duplicate name rejected by the unique index");
    }
}

public class Hero
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Coins { get; set; }
    public List<BagItem> Items { get; set; } = [];   // navigation property
}

public class BagItem
{
    public int Id { get; set; }
    public int HeroId { get; set; }                  // foreign key
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
}

public class LessonContext(string connectionString) : DbContext
{
    public DbSet<Hero> Heroes => Set<Hero>();

    protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseMySQL(connectionString);

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Hero>(e =>
        {
            e.Property(h => h.Name).HasMaxLength(50).IsRequired();
            e.HasIndex(h => h.Name).IsUnique();
            e.HasMany(h => h.Items).WithOne().HasForeignKey(i => i.HeroId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<BagItem>().Property(i => i.Name).HasMaxLength(50).IsRequired();
    }
}
