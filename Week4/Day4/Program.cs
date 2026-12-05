// Week 4, Day 4 (Day 19): secure configuration and integration testing against a real database
// Needs the QuestHub MySQL container: run QuestHub/Stage4/setup.ps1 once.
using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;

// 1. Secrets come from outside the source code. Later sources win.
IConfiguration configuration = new ConfigurationBuilder()
    .AddUserSecrets<Program>()          // development: stored in your user profile
    .AddEnvironmentVariables()          // deployment: ConnectionStrings__QuestHubLessons
    .Build();

string? connectionString = configuration.GetConnectionString("QuestHubLessons");
if (connectionString == null)
{
    Console.WriteLine("No connection string. Run QuestHub/Stage4/setup.ps1 first.");
    return;
}

// 2. Never print or log a password
var parts = new MySqlConnectionStringBuilder(connectionString);
Console.WriteLine($"Connecting to {parts.Server}:{parts.Port} as {parts.UserID} (password hidden)");

await using var connection = new MySqlConnection(connectionString);
await connection.OpenAsync();

async Task<object?> Run(string sql, MySqlTransaction? transaction = null)
{
    await using var command = new MySqlCommand(sql, connection, transaction);
    return await command.ExecuteScalarAsync();
}

// 3. Arrange, Act, Assert against the real database
int failures = 0;
async Task Test(string name, Func<Task<bool>> body)
{
    await Run("DROP TABLE IF EXISTS Purse");
    await Run("CREATE TABLE Purse (Id INT PRIMARY KEY, Coins INT NOT NULL CHECK (Coins >= 0))");
    await Run("INSERT INTO Purse VALUES (1, 10)");           // every test starts the same way
    bool passed = await body();
    if (!passed) failures++;
    Console.WriteLine($"{(passed ? "PASS" : "FAIL")} {name}");
}

await Test("Committed change is stored", async () =>
{
    await using var transaction = await connection.BeginTransactionAsync();   // Arrange
    await Run("UPDATE Purse SET Coins = Coins - 4", transaction);            // Act
    await transaction.CommitAsync();
    return Convert.ToInt32(await Run("SELECT Coins FROM Purse")) == 6;       // Assert
});

await Test("Failed operation is rolled back", async () =>
{
    try
    {
        await using var transaction = await connection.BeginTransactionAsync();
        await Run("UPDATE Purse SET Coins = Coins - 4", transaction);
        throw new InvalidOperationException("simulated failure");
    }
    catch (InvalidOperationException) { }                    // disposing without commit rolls back
    return Convert.ToInt32(await Run("SELECT Coins FROM Purse")) == 10;
});

await Test("Constraint refuses negative coins", async () =>
{
    try
    {
        await Run("UPDATE Purse SET Coins = Coins - 99");
        return false;
    }
    catch (MySqlException)
    {
        return Convert.ToInt32(await Run("SELECT Coins FROM Purse")) == 10;
    }
});

await Run("DROP TABLE Purse");                               // clean up
Console.WriteLine(failures == 0 ? "All tests passed." : $"{failures} test(s) failed.");
Environment.ExitCode = failures == 0 ? 0 : 1;
