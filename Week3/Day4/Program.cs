// Week 3 Day 4: IDisposable, using, async/await and file I/O
string folder = Path.Combine(Path.GetTempPath(), "questhub-day4");
string path = Path.Combine(folder, "report.csv");

Directory.CreateDirectory(folder);

await using (var writer = new StreamWriter(path))
{
    await writer.WriteLineAsync("Enemy,Wins");
    await writer.WriteLineAsync("Frog,4");
}   // the file is closed here
Console.WriteLine("Report written.");

string[] lines = await File.ReadAllLinesAsync(path);
foreach (string line in lines) Console.WriteLine($"  {line}");

try
{
    await File.ReadAllLinesAsync(Path.Combine(folder, "missing.csv"));
}
catch (FileNotFoundException)
{
    Console.WriteLine("Missing file handled.");
}

try
{
    using var resource = new Resource("scroll");
    throw new InvalidOperationException("Something failed while reading.");
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Caught: {ex.Message}");
}

Directory.Delete(folder, recursive: true);
Console.WriteLine("Temporary folder removed.");

class Resource : IDisposable
{
    private readonly string name;
    public Resource(string name)
    {
        this.name = name;
        Console.WriteLine($"Opened {name}");
    }
    public void Dispose() => Console.WriteLine($"Disposed {name}");
}
