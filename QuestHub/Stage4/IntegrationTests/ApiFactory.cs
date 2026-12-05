using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MySql.Data.MySqlClient;
using QuestHub.Data;
using QuestHub.Services;

namespace QuestHub.IntegrationTests;

// Every random number is the value the test chooses (limited to the allowed range)
public class ChosenRandom : IRandomSource
{
    public int Value { get; set; } = 41;
    public int Next(int minInclusive, int maxExclusive) => Math.Clamp(Value, minInclusive, maxExclusive - 1);
}

// Makes a save fail between its two database writes
public class SwitchableCheckpoint : ISaveCheckpoint
{
    public bool Fail { get; set; }
    public Task AfterFirstWriteAsync() =>
        Fail ? throw new InvalidOperationException("secret-internal-detail: simulated failure") : Task.CompletedTask;
}

// Creates a throw-away database, runs the real API against it, and drops it afterwards
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public ChosenRandom Random { get; } = new();
    public SwitchableCheckpoint Checkpoint { get; } = new();
    public string ConnectionString { get; }

    public ApiFactory()
    {
        var builder = new MySqlConnectionStringBuilder(QuestHubSettings.ConnectionString("QuestHubTest"))
        {
            Database = "questhub_test_" + Guid.NewGuid().ToString("N")[..12]   // never the real database
        };
        ConnectionString = builder.ConnectionString;
    }

    public QuestHubDbContext NewDbContext() => new(QuestHubSettings.Options(ConnectionString));

    public async Task InitializeAsync()
    {
        await using var db = NewDbContext();
        await db.Database.MigrateAsync();      // also proves the migrations work on an empty database
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var db = NewDbContext()) await db.Database.EnsureDeletedAsync();
        await DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:QuestHub", ConnectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRandomSource>();
            services.AddSingleton<IRandomSource>(Random);
            services.RemoveAll<ISaveCheckpoint>();
            services.AddSingleton<ISaveCheckpoint>(Checkpoint);
        });
    }
}
