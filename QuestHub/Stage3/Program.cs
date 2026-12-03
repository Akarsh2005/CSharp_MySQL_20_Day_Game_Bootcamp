// QuestHub: The Lost Temple (Week 3). Program starts the game.
// Run: dotnet run          play
//      dotnet run -- 7     repeatable random numbers using seed 7
using QuestHub;

int? seed = null;
if (args.Length > 0 && int.TryParse(args[0], out int value)) seed = value;
await new Game(seed).RunAsync();
