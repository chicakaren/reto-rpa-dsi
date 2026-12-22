namespace RpaTurno.Analizadores;

using System.Globalization;
using System.Text;

public sealed class AnexoBAnalyzer
{
    private static readonly string[] RequiredColumns =
    [
        "bot",
        "fecha",
        "ejecuciones_esperadas",
        "tasa_exito",
        "duracion_promedio_min"
    ];

    public IReadOnlyList<AnexoBRecord> ReadRecords(string filePath)
    {
        return ReadRecords(File.ReadLines(filePath));
    }

    public IReadOnlyList<AnexoBRecord> ReadRecords(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        using var lineEnumerator = lines.GetEnumerator();
        string? headerLine = null;
        while (lineEnumerator.MoveNext())
        {
            var candidate = lineEnumerator.Current;
            if (string.IsNullOrWhiteSpace(candidate) ||
                candidate.TrimStart().StartsWith('#'))
            {
                continue;
            }

            headerLine = candidate;
            break;
        }

        if (headerLine is null)
        {
            throw new AnexoBValidationException(AnexoBValidationIssue.HeaderNotRecognized);
        }

        var headers = ParseCsvLine(headerLine);
        var columnIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < headers.Count; index++)
        {
            if (!columnIndexes.TryAdd(headers[index], index))
            {
                throw new AnexoBValidationException(AnexoBValidationIssue.DuplicateHeader);
            }
        }

        foreach (var column in RequiredColumns)
        {
            if (!columnIndexes.ContainsKey(column))
            {
                throw new AnexoBValidationException(AnexoBValidationIssue.RequiredColumnMissing);
            }
        }

        var records = new List<AnexoBRecord>();
        while (lineEnumerator.MoveNext())
        {
            var line = lineEnumerator.Current;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var fields = ParseCsvLine(line);
            if (fields.Count != headers.Count)
            {
                throw new AnexoBValidationException(AnexoBValidationIssue.InvalidRow);
            }

            var bot = fields[columnIndexes["bot"]].Trim();
            var dateText = fields[columnIndexes["fecha"]].Trim();
            var expectedText = fields[columnIndexes["ejecuciones_esperadas"]].Trim();
            var rateText = fields[columnIndexes["tasa_exito"]].Trim();
            var durationText = fields[columnIndexes["duracion_promedio_min"]].Trim();

            if (bot.Length == 0 ||
                !DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date) ||
                !int.TryParse(expectedText, NumberStyles.None, CultureInfo.InvariantCulture,
                    out var expectedExecutions) ||
                !TryParsePercentage(rateText, out var successRate) ||
                !decimal.TryParse(durationText, NumberStyles.Number, CultureInfo.InvariantCulture,
                    out var averageDuration))
            {
                throw new AnexoBValidationException(AnexoBValidationIssue.InvalidValue);
            }

            records.Add(new AnexoBRecord(
                bot,
                date,
                expectedExecutions,
                successRate,
                averageDuration));
        }

        return records;
    }

    public IReadOnlyList<DurationIncreaseFinding> FindDurationIncreasesOver50Percent(
        IEnumerable<AnexoBRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);

        var findings = new List<DurationIncreaseFinding>();
        foreach (var botGroup in records.GroupBy(record => record.Bot, StringComparer.Ordinal))
        {
            var ordered = botGroup.OrderBy(record => record.Date).ToArray();

            // Se necesitan exactamente tres días iniciales y un último día distinto.
            if (ordered.Length < 4 || ordered.Select(record => record.Date).Distinct().Count() != ordered.Length)
            {
                continue;
            }

            var initialDays = ordered.Take(3).ToArray();
            var finalDay = ordered[^1];

            // No se sustituyen fechas no programadas por otras fechas.
            if (initialDays.Any(record => record.ExpectedExecutions <= 0) ||
                finalDay.ExpectedExecutions <= 0)
            {
                continue;
            }

            var initialAverage = initialDays.Average(record => record.AverageDurationMinutes);
            if (initialAverage <= 0)
            {
                continue;
            }

            var increasePercent =
                (finalDay.AverageDurationMinutes - initialAverage) / initialAverage * 100m;

            if (increasePercent > 50m)
            {
                findings.Add(new DurationIncreaseFinding(
                    botGroup.Key,
                    initialDays[0].Date,
                    initialDays[^1].Date,
                    initialAverage,
                    finalDay.Date,
                    finalDay.AverageDurationMinutes,
                    increasePercent));
            }
        }

        return findings.OrderBy(finding => finding.Bot, StringComparer.Ordinal).ToArray();
    }

    public IReadOnlyList<LowSuccessFinding> FindSuccessRatesBelow100Percent(
        IEnumerable<AnexoBRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);

        return records
            .Where(record => record.ExpectedExecutions > 0 && record.SuccessRatePercent < 100m)
            .OrderBy(record => record.Bot, StringComparer.Ordinal)
            .ThenBy(record => record.Date)
            .Select(record => new LowSuccessFinding(
                record.Bot,
                record.Date,
                record.SuccessRatePercent))
            .ToArray();
    }

    private static bool TryParsePercentage(string value, out decimal percentage)
    {
        percentage = 0;
        if (!value.EndsWith('%'))
        {
            return false;
        }

        var numericPart = value[..^1].Trim();
        return decimal.TryParse(
            numericPart,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out percentage);
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var insideQuotes = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"')
            {
                if (insideQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else
                {
                    insideQuotes = !insideQuotes;
                }
            }
            else if (character == ',' && !insideQuotes)
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else
            {
                field.Append(character);
            }
        }

        if (insideQuotes)
        {
            throw new AnexoBValidationException(AnexoBValidationIssue.InvalidCsvSyntax);
        }

        fields.Add(field.ToString());
        return fields;
    }
}

public enum AnexoBValidationIssue
{
    HeaderNotRecognized,
    DuplicateHeader,
    RequiredColumnMissing,
    InvalidRow,
    InvalidValue,
    InvalidCsvSyntax
}

public sealed class AnexoBValidationException : Exception
{
    public AnexoBValidationException(AnexoBValidationIssue issue)
        : base("La validación del CSV no fue satisfactoria.")
    {
        Issue = issue;
    }

    public AnexoBValidationIssue Issue { get; }
}

public sealed record AnexoBRecord(
    string Bot,
    DateOnly Date,
    int ExpectedExecutions,
    decimal SuccessRatePercent,
    decimal AverageDurationMinutes);

public sealed record DurationIncreaseFinding(
    string Bot,
    DateOnly InitialStartDate,
    DateOnly InitialEndDate,
    decimal InitialAverageDurationMinutes,
    DateOnly FinalDate,
    decimal FinalDurationMinutes,
    decimal IncreasePercent);

public sealed record LowSuccessFinding(
    string Bot,
    DateOnly Date,
    decimal SuccessRatePercent);
