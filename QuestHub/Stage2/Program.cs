// QuestHub: The Lost Temple (Week 2). Program starts the game.
// Run: dotnet run              play
//      dotnet run -- --check   run the built-in rule checks
//      dotnet run -- 7         repeatable game using seed 7
using QuestHub;

if (args.Contains("--check"))
    return SelfCheck.Run();

int? seed = null;
if (args.Length > 0 && int.TryParse(args[0], out int value)) seed = value;
new Game(seed).Run();
return 0;
