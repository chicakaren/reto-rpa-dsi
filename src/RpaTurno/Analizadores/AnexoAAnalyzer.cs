using System.Globalization;
using System.Text.RegularExpressions;

namespace RpaTurno.Analizadores;

public sealed class AnexoAAnalyzer
{
    private static readonly string[] SupportedLevels =
    [
        "DEBUG",
        "INFO",
        "WARN",
        "ERROR",
        "FATAL"
    ];

    public AnexoAAnalysisResult Analyze(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var counts = SupportedLevels.ToDictionary(level => level, _ => 0);
        DateTimeOffset? firstErrorUtc = null;

        foreach (var line in lines)
        {
            if (!LogLineParser.TryParse(line, out var metadata))
            {
                continue;
            }

            counts[metadata.Level]++;

            if (metadata.Level == "ERROR" && firstErrorUtc is null)
            {
                firstErrorUtc = metadata.TimestampUtc;
            }
        }

        return new AnexoAAnalysisResult(counts, firstErrorUtc);
    }
}

public sealed class AnexoAAnalysisResult
{
    internal AnexoAAnalysisResult(
        IReadOnlyDictionary<string, int> levelCounts,
        DateTimeOffset? firstErrorUtc)
    {
        LevelCounts = levelCounts;
        FirstErrorUtc = firstErrorUtc;
    }

    public IReadOnlyDictionary<string, int> LevelCounts { get; }

    public DateTimeOffset? FirstErrorUtc { get; }

    public DateTimeOffset? FirstErrorColombia =>
        FirstErrorUtc?.ToOffset(TimeSpan.FromHours(-5));
}

internal readonly record struct LogLineMetadata(
    string Date,
    string Time,
    string TimeZone,
    string Level,
    DateTimeOffset TimestampUtc);

internal static class LogLineParser
{
    private static readonly Regex LogPattern = new(
        @"^(?<date>\d{4}-\d{2}-\d{2})\s+(?<time>\d{2}:\d{2}:\d{2})\s+(?<timezone>UTC)\s+(?<level>DEBUG|INFO|WARN|ERROR|FATAL)\s+\[[^\]\r\n]+\](?:\s+.*)?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool TryParse(string? line, out LogLineMetadata metadata)
    {
        metadata = default;
        if (line is null)
        {
            return false;
        }

        var match = LogPattern.Match(line);
        if (!match.Success)
        {
            return false;
        }

        var date = match.Groups["date"].Value;
        var time = match.Groups["time"].Value;
        var parsed = DateTime.TryParseExact(
            $"{date} {time}",
            "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var timestamp);

        if (!parsed)
        {
            return false;
        }

        metadata = new LogLineMetadata(
            date,
            time,
            match.Groups["timezone"].Value,
            match.Groups["level"].Value,
            new DateTimeOffset(DateTime.SpecifyKind(timestamp, DateTimeKind.Utc)));

        return true;
    }
}
