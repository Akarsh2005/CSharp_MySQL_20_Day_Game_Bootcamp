using QuestHub.Models;
using QuestHub.Services;

namespace QuestHub.Tests;

public sealed class FileTests : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly MemoryLog log = new();
    private readonly AdventureHistory history = new(new FixedClock());
    private readonly FileService files;

    public FileTests() => files = new FileService(log);

    public void Dispose() => temp.Dispose();

    [Fact]
    public async Task Export_CreatesFolderAndExpectedContent()
    {
        // Arrange
        history.Add(EventType.Exploration, Location.Forest, "Rolled 37", 5m);
        string path = temp.File(Path.Combine("reports", "history.csv"));
        // Act
        ExportResult result = await files.ExportAsync(path, ReportFormatter.History(history.Records));
        // Assert
        Assert.True(result.Success);
        string[] lines = await File.ReadAllLinesAsync(path);
        Assert.Equal(ReportFormatter.HistoryHeader, lines[0]);
        Assert.Equal("1,2026-10-23 10:00:00,Exploration,Forest,,,5,0,,Rolled 37", lines[1]);
    }

    [Fact]
    public async Task ExportThenLoad_KeepsCommasAndQuotes()
    {
        history.Add(EventType.Combat, Location.Cave, "He said \"run\", twice", 3m, 7,
                    "Temple Guardian", battle: BattleResult.Escaped);
        string path = temp.File("history.csv");
        await files.ExportAsync(path, ReportFormatter.History(history.Records));

        LoadResult loaded = await files.LoadHistoryAsync(path);

        Assert.True(loaded.Success);
        Assert.Equal(history.Records[0], Assert.Single(loaded.Records));
    }

    [Fact]
    public async Task Load_SkipsMalformedLinesAndLogsThem()
    {
        string path = temp.File("bad.csv");
        await File.WriteAllLinesAsync(path, new[]
        {
            ReportFormatter.HistoryHeader,
            "not,a,record",
            "1,2026-10-23 10:00:00,Exploration,Forest,,,5,0,,ok",
            "2,yesterday,Exploration,Forest,,,5,0,,bad date"
        });

        LoadResult loaded = await files.LoadHistoryAsync(path);

        Assert.True(loaded.Success);
        Assert.Single(loaded.Records);
        Assert.Equal(2, loaded.SkippedLines);
        Assert.Equal(2, log.Entries.Count);
    }

    [Fact]
    public async Task Load_MissingFile_ReportsFailure()
    {
        LoadResult loaded = await files.LoadHistoryAsync(temp.File("nothing.csv"));

        Assert.False(loaded.Success);
        Assert.Equal("That file does not exist.", loaded.Message);
        Assert.IsType<FileNotFoundException>(Assert.Single(log.Entries).Exception);
    }

    [Theory]
    [InlineData("")]
    [InlineData("bad\0name.csv")]
    public async Task Export_InvalidPath_FailsWithoutThrowing(string path)
    {
        ExportResult result = await files.ExportAsync(path, new[] { "line" });

        Assert.False(result.Success);
        Assert.Single(log.Entries);
    }

    [Fact]
    public async Task Export_ToAFolder_IsReportedAsFailure()
    {
        // A folder cannot be opened as a file
        ExportResult result = await files.ExportAsync(temp.Path, new[] { "line" });

        Assert.False(result.Success);
        Assert.NotEmpty(log.Entries);
    }

    [Fact]
    public async Task Export_ReleasesFile_WhenWritingFails()
    {
        string path = temp.File("partial.csv");

        static IEnumerable<string> FailingLines()
        {
            yield return "first";
            throw new IOException("Disk problem (simulated)");
        }

        ExportResult result = await files.ExportAsync(path, FailingLines());

        Assert.False(result.Success);
        // Opening with no sharing only works if the export disposed its stream
        using var check = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Assert.True(check.CanRead);
    }

    [Fact]
    public void FileLog_RecordsOperationMessageAndStackTrace()
    {
        string path = temp.File("log.txt");
        var fileLog = new FileDiagnosticLog(path);
        try { throw new InvalidOperationException("boom"); }
        catch (InvalidOperationException ex) { fileLog.Error("Testing the log", ex); }

        string text = File.ReadAllText(path);

        Assert.Contains("Testing the log", text);
        Assert.Contains("boom", text);
        Assert.Contains(nameof(FileLog_RecordsOperationMessageAndStackTrace), text);
    }

    [Fact]
    public void Summary_ContainsQuestCombatAndRewardStatistics()
    {
        history.Add(EventType.Combat, Location.Forest, "Won", 3m, 4, "Frog", battle: BattleResult.Won);

        var lines = ReportFormatter.Summary(new AnalyticsService(history), new QuestJournal()).ToList();

        Assert.Contains("Combat,Battles won,1", lines);
        Assert.Contains("Quests,Completed,0", lines);
        Assert.Contains("Rewards,Quest coins,0", lines);
    }
}
