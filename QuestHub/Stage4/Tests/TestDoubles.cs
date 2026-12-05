using QuestHub.Models;
using QuestHub.Services;

namespace QuestHub.Tests;

// Predictable replacements for randomness, time and logging
public class FixedRandom : IRandomSource
{
    private readonly int value;
    public FixedRandom(int value) => this.value = value;
    public int Next(int minInclusive, int maxExclusive) => Math.Clamp(value, minInclusive, maxExclusive - 1);
}

public class FixedClock : IClock
{
    public DateTime Now { get; set; } = new(2026, 10, 23, 10, 0, 0);
    public DateOnly Today => DateOnly.FromDateTime(Now);
}

public class MemoryLog : IDiagnosticLog
{
    public List<(string Operation, Exception Exception)> Entries { get; } = new();
    public void Error(string operation, Exception exception) => Entries.Add((operation, exception));
}

// A temporary folder that is removed after each test
public sealed class TempFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "questhub-" + Guid.NewGuid().ToString("N"));
    public TempFolder() => Directory.CreateDirectory(Path);
    public string File(string name) => System.IO.Path.Combine(Path, name);
    public void Dispose() => Directory.Delete(Path, recursive: true);
}
