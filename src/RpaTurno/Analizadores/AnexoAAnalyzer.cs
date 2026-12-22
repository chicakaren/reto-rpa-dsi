using System.Globalization;
using System.Text.RegularExpressions;

namespace RpaTurno.Analizadores;

public sealed class AnexoAAnalyzer
{
    private static readonly Regex MemoryMeasurementPattern = new(
        @"^(?<date>\d{4}-\d{2}-\d{2})\s+(?<time>\d{2}:\d{2}:\d{2})\s+UTC\s+(?:DEBUG|INFO|WARN|ERROR|FATAL)\s+\[[^\]\r\n]+\]\s+Uso de memoria en (?<server>[^:]+):\s*(?<percentage>-?\d+(?:\.\d+)?)%\s+\([^\r\n]*\)\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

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

    public IReadOnlyList<MemoryUsageFinding> AnalyzeMemoryUsage(
        IEnumerable<string> lines,
        MemoryUsageThresholds? thresholds = null)
    {
        ArgumentNullException.ThrowIfNull(lines);

        thresholds ??= MemoryUsageThresholds.Default;
        thresholds.Validate();

        var measurements = new List<MemoryMeasurement>();
        foreach (var line in lines)
        {
            var match = MemoryMeasurementPattern.Match(line);
            if (!match.Success ||
                !decimal.TryParse(
                    match.Groups["percentage"].Value,
                    NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out var percentage) ||
                percentage is < 0m or > 100m)
            {
                continue;
            }

            var timestampText = $"{match.Groups["date"].Value} {match.Groups["time"].Value}";
            if (!DateTime.TryParseExact(
                    timestampText,
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var timestamp))
            {
                continue;
            }

            measurements.Add(new MemoryMeasurement(
                new DateTimeOffset(DateTime.SpecifyKind(timestamp, DateTimeKind.Utc)),
                match.Groups["server"].Value.Trim(),
                percentage));
        }

        var findings = new List<MemoryUsageFinding>();
        foreach (var serverGroup in measurements.GroupBy(
                     measurement => measurement.ServerId,
                     StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            MemoryMeasurement? previous = null;
            foreach (var measurement in serverGroup.OrderBy(item => item.TimestampUtc))
            {
                var status = measurement.Percentage < thresholds.WarningThreshold
                    ? MemoryUsageStatus.Normal
                    : measurement.Percentage < thresholds.CriticalThreshold
                        ? MemoryUsageStatus.Warning
                        : MemoryUsageStatus.Critical;

                decimal? variation = previous is null
                    ? null
                    : measurement.Percentage - previous.Percentage;

                findings.Add(new MemoryUsageFinding(measurement, status, variation));
                previous = measurement;
            }
        }

        return findings;
    }
}

public sealed record MemoryUsageThresholds(
    decimal WarningThreshold,
    decimal CriticalThreshold)
{
    public static MemoryUsageThresholds Default { get; } = new(90m, 95m);

    internal void Validate()
    {
        if (WarningThreshold is < 0m or > 100m ||
            CriticalThreshold is < 0m or > 100m ||
            CriticalThreshold <= WarningThreshold)
        {
            throw new ArgumentOutOfRangeException(nameof(MemoryUsageThresholds));
        }
    }
}

public enum MemoryUsageStatus
{
    Normal,
    Warning,
    Critical
}

public sealed record MemoryMeasurement(
    DateTimeOffset TimestampUtc,
    string ServerId,
    decimal Percentage);

public sealed record MemoryUsageFinding(
    MemoryMeasurement Measurement,
    MemoryUsageStatus Status,
    decimal? ChangeFromPreviousPercentagePoints);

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
