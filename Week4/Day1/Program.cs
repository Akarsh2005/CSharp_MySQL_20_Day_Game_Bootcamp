// Week 4, Day 1 (Day 16): SQL from C#: tables, constraints, CRUD, joins and transactions
// Needs the QuestHub MySQL container: run QuestHub/Stage4/setup.ps1 once.
using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;

var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().AddEnvironmentVariables().Build();
string? connectionString = configuration.GetConnectionString("QuestHubLessons");
if (connectionString == null)
{
    Console.WriteLine("No connection string. Run QuestHub/Stage4/setup.ps1 first.");
    return;
}

await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();

// Helper: parameters (@name) are sent separately from the SQL text, which prevents SQL injection
async Task<int> Execute(string sql, params (string Name, object Value)[] values)
{
    await using var command = new MySqlCommand(sql, connection);
    foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value);
    return await command.ExecuteNonQueryAsync();
}

async Task Print(string title, string sql)
{
    Console.WriteLine(title);
    await using var command = new MySqlCommand(sql, connection);
    await using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync())
        Console.WriteLine("  " + string.Join(" | ", Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetValue(i))));
}

// Start clean each run
await Execute("DROP TABLE IF EXISTS Bag, Heroes");
await Execute(@"CREATE TABLE Heroes (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(50) NOT NULL UNIQUE,
    Coins INT NOT NULL CHECK (Coins >= 0))");
await Execute(@"CREATE TABLE Bag (
    HeroId INT NOT NULL,
    Item VARCHAR(50) NOT NULL,
    Quantity INT NOT NULL CHECK (Quantity > 0),
    PRIMARY KEY (HeroId, Item),
    FOREIGN KEY (HeroId) REFERENCES Heroes(Id) ON DELETE CASCADE)");

// CREATE
await Execute("INSERT INTO Heroes (Name, Coins) VALUES (@name, @coins)", ("@name", "Arya"), ("@coins", 20));
await Execute("INSERT INTO Heroes (Name, Coins) VALUES (@name, @coins)", ("@name", "Bran"), ("@coins", 5));
await Execute("INSERT INTO Bag VALUES (1, 'Food', 2)");

// UPDATE
await Execute("UPDATE Heroes SET Coins = Coins + @extra WHERE Name = @name", ("@extra", 10), ("@name", "Arya"));

// READ with a join: LEFT JOIN keeps heroes who own nothing
await Print("Heroes and bags:",
    "SELECT h.Name, h.Coins, COALESCE(b.Item, '-'), COALESCE(b.Quantity, 0) " +
    "FROM Heroes h LEFT JOIN Bag b ON b.HeroId = h.Id ORDER BY h.Id");

// The database enforces the rules
try
{
    await Execute("UPDATE Heroes SET Coins = -1 WHERE Name = 'Bran'");
}
catch (MySqlException ex)
{
    Console.WriteLine($"Rejected by the database (error {ex.Number}): negative coins");
}

// DELETE: the cascade removes the bag rows too
await Execute("DELETE FROM Heroes WHERE Name = @name", ("@name", "Bran"));

// TRANSACTION: the second step fails, so the first one is undone
await using (var transaction = await connection.BeginTransactionAsync())
{
    try
    {
        await using var pay = new MySqlCommand("UPDATE Heroes SET Coins = Coins - 25 WHERE Id = 1", connection, transaction);
        await pay.ExecuteNonQueryAsync();
        await using var add = new MySqlCommand("INSERT INTO Bag VALUES (1, 'Food', 1)", connection, transaction);
        await add.ExecuteNonQueryAsync();          // fails: Arya already has a Food row
        await transaction.CommitAsync();
    }
    catch (MySqlException)
    {
        await transaction.RollbackAsync();
        Console.WriteLine("Purchase failed, rolled back");
    }
}
await Print("After rollback:", "SELECT Name, Coins FROM Heroes");

await Print("Totals:", "SELECT COUNT(*), SUM(Coins) FROM Heroes");
