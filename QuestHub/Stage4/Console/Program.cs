// QuestHub: The Lost Temple (Week 4). The game now saves to MySQL.
// Run: dotnet run --project Console          play
//      dotnet run --project Console -- 7     repeatable random numbers using seed 7
using QuestHub;
using QuestHub.Data;

int? seed = null;
if (args.Length > 0 && int.TryParse(args[0], out int value)) seed = value;

string connection;
try { connection = QuestHubSettings.ConnectionString(); }
catch (InvalidOperationException ex)
{
    Console.WriteLine(ex.Message);
    return 1;
}

await using var db = new QuestHubDbContext(QuestHubSettings.Options(connection));
return await new Game(new EfGameStore(db, new NoCheckpoint()), seed).RunAsync();
