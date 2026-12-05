using System.Globalization;
using System.Text;
using QuestHub.Models;

namespace QuestHub.Services;

public record ExportResult(bool Success, string Path, string Message);
public record LoadResult(bool Success, IReadOnlyList<AdventureRecord> Records, int SkippedLines, string Message);

public interface IDiagnosticLog
{
    void Error(string operation, Exception exception);
}

// Full details go to a file; the player only sees a short message
public class FileDiagnosticLog : IDiagnosticLog
{
    private readonly string path;
    public FileDiagnosticLog(string path) => this.path = path;

    public void Error(string operation, Exception exception)
    {
        try
        {
            string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
            if (folder != null) Directory.CreateDirectory(folder);
            using var writer = new StreamWriter(path, append: true);
            writer.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {operation}");
            writer.WriteLine(exception.ToString());   // type, message and stack trace
            writer.WriteLine();
        }
        catch (Exception logFailure) when (logFailure is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Warning: could not write the diagnostic log ({logFailure.Message}).");
        }
    }
}

// Builds report text. No file access here.
public static class ReportFormatter
{
    public const string HistoryHeader = "Id,Timestamp,Type,Location,Enemy,QuestId,Coins,Damage,Battle,Description";
    private const string TimeFormat = "yyyy-MM-dd HH:mm:ss";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static IEnumerable<string> History(IEnumerable<AdventureRecord> records)
    {
        yield return HistoryHeader;
        foreach (AdventureRecord r in records)
        {
            yield return string.Join(",",
                r.Id.ToString(Invariant), r.Timestamp.ToString(TimeFormat, Invariant), r.Type, r.Location,
                Escape(r.EnemyName), Escape(r.QuestId), r.CoinsChange.ToString(Invariant),
                r.DamageReceived.ToString(Invariant), r.Battle?.ToString() ?? "", Escape(r.Description));
        }
    }

    public static IEnumerable<string> Summary(AnalyticsService analytics, QuestJournal journal)
    {
        GroupStats all = analytics.Overall();
        var rewards = analytics.TotalQuestRewards(journal);
        yield return "Section,Name,Value";
        yield return $"Totals,Events,{all.Events}";
        yield return $"Totals,Coins earned,{all.Earned.ToString(Invariant)}";
        yield return $"Totals,Coins spent,{all.Spent.ToString(Invariant)}";
        yield return $"Totals,Coins lost,{all.Lost.ToString(Invariant)}";
        yield return $"Totals,Damage received,{all.Damage}";
        yield return $"Combat,Battles won,{all.Wins}";
        yield return $"Combat,Battles lost,{all.Losses}";
        yield return $"Combat,Average damage per battle,{all.AverageDamagePerBattle.ToString("0.00", Invariant)}";
        foreach (EnemyStats e in analytics.EnemiesByVictories())
            yield return $"Enemy,{Escape(e.Enemy)},{e.Wins} won / {e.Losses} lost / {e.Escapes} escaped";
        yield return $"Quests,Completed,{analytics.CompletedQuests(journal).Count}";
        yield return $"Rewards,Quest coins,{rewards.Coins}";
        yield return $"Rewards,Quest XP,{rewards.Xp}";
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        value = value.Replace("\r", " ").Replace("\n", " ");
        return value.Contains(',') || value.Contains('"') ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }

    public static bool TryParse(string line, out AdventureRecord? record)
    {
        record = null;
        List<string> f = Split(line);
        if (f.Count != 10) return false;
        if (!int.TryParse(f[0], NumberStyles.Integer, Invariant, out int id)) return false;
        if (!DateTime.TryParseExact(f[1], TimeFormat, Invariant, DateTimeStyles.None, out DateTime time)) return false;
        if (!Enum.TryParse(f[2], out EventType type) || !Enum.IsDefined(type)) return false;
        if (!Enum.TryParse(f[3], out Location location) || !Enum.IsDefined(location)) return false;
        if (!decimal.TryParse(f[6], NumberStyles.Number, Invariant, out decimal coins)) return false;
        if (!int.TryParse(f[7], NumberStyles.Integer, Invariant, out int damage)) return false;

        BattleResult? battle = null;
        if (f[8].Length > 0)
        {
            if (!Enum.TryParse(f[8], out BattleResult result) || !Enum.IsDefined(result)) return false;
            battle = result;
        }

        record = new AdventureRecord(id, time, type, location, NullIfEmpty(f[4]), NullIfEmpty(f[5]),
                                     coins, damage, battle, f[9]);
        return true;
    }

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    // Splits one CSV line, honouring quotes
    private static List<string> Split(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (quoted && c == '"' && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
            else if (c == '"') quoted = !quoted;
            else if (c == ',' && !quoted) { fields.Add(current.ToString()); current.Clear(); }
            else current.Append(c);
        }
        fields.Add(current.ToString());
        return fields;
    }
}

// File access only, with no gameplay rules
public class FileService
{
    private readonly IDiagnosticLog log;
    public FileService(IDiagnosticLog log) => this.log = log;

    public async Task<ExportResult> ExportAsync(string path, IEnumerable<string> lines)
    {
        try
        {
            string fullPath = Path.GetFullPath(path);
            string? folder = Path.GetDirectoryName(fullPath);
            if (folder != null) Directory.CreateDirectory(folder);

            // "await using" closes the file even when writing throws
            await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write,
                                                    FileShare.None, 4096, useAsync: true);
            await using var writer = new StreamWriter(stream);
            foreach (string line in lines) await writer.WriteLineAsync(line);
            return new ExportResult(true, fullPath, "Report exported successfully.");
        }
        catch (Exception ex) when (IsFileProblem(ex))
        {
            log.Error($"Export to '{path}'", ex);
            return new ExportResult(false, path, "Export failed. Check the path and your permissions.");
        }
    }

    public async Task<(bool Success, string[] Lines, string Message)> ReadAsync(string path)
    {
        try
        {
            return (true, await File.ReadAllLinesAsync(path), "File read.");
        }
        catch (FileNotFoundException ex)
        {
            log.Error($"Read '{path}'", ex);
            return (false, Array.Empty<string>(), "That file does not exist.");
        }
        catch (Exception ex) when (IsFileProblem(ex))
        {
            log.Error($"Read '{path}'", ex);
            return (false, Array.Empty<string>(), "The file could not be read. Check the path.");
        }
    }

    public async Task<LoadResult> LoadHistoryAsync(string path)
    {
        var records = new List<AdventureRecord>();
        var (success, lines, message) = await ReadAsync(path);
        if (!success) return new LoadResult(false, records, 0, message);
        if (lines.Length == 0 || lines[0] != ReportFormatter.HistoryHeader)
            return new LoadResult(false, records, 0, "That is not an adventure history file.");

        int skipped = 0;
        for (int i = 1; i < lines.Length; i++)
        {
            if (ReportFormatter.TryParse(lines[i], out AdventureRecord? record)) records.Add(record!);
            else
            {
                skipped++;
                log.Error($"Load '{path}' line {i + 1}", new FormatException($"Malformed history line: {lines[i]}"));
            }
        }
        return new LoadResult(true, records, skipped, $"Loaded {records.Count} records, skipped {skipped}.");
    }

    private static bool IsFileProblem(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException;
}
