using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace QuestHub.Data;

// Where connection strings come from. They are never written in source files.
public static class QuestHubSettings
{
    // Key "ConnectionStrings:<name>" from user secrets or environment variables (ConnectionStrings__<name>)
    public static string ConnectionString(string name = "QuestHub")
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(QuestHubSettings).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();
        return configuration.GetConnectionString(name) ?? throw Missing(name);
    }

    public static InvalidOperationException Missing(string name) => new(
        $"Connection string '{name}' is not set. See QuestHub/Stage4/README.md, section 'Setup'.");

    public static DbContextOptions<QuestHubDbContext> Options(string connectionString) =>
        new DbContextOptionsBuilder<QuestHubDbContext>().UseMySQL(connectionString).Options;
}

// Used only by the "dotnet ef" tool. Migrations use the owner account, which may change tables.
public class DesignTimeFactory : IDesignTimeDbContextFactory<QuestHubDbContext>
{
    public QuestHubDbContext CreateDbContext(string[] args)
    {
        string connection;
        try { connection = QuestHubSettings.ConnectionString("QuestHubOwner"); }
        catch (InvalidOperationException) { connection = "server=127.0.0.1;port=3306;database=questhub"; }
        return new QuestHubDbContext(QuestHubSettings.Options(connection));
    }
}
