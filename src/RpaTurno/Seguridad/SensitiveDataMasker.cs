namespace RpaTurno.Seguridad;

using System.Text.RegularExpressions;
using RpaTurno.Analizadores;

public class SensitiveDataMasker
{
    private const string MaskedValue = "[DATOS SENSIBLES ENMASCARADOS]";

    private static readonly Regex SensitiveFieldPattern = new(
       @"(?i)(?<![A-Za-z0-9_])(?:paciente_id|nombre|dx)\s*=",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public SensitiveDataMaskingResult MaskSensitiveLines(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var maskedLines = new List<string>();

        foreach (var line in lines)
        {
            if (!SensitiveFieldPattern.IsMatch(line))
            {
                continue;
            }

            if (LogLineParser.TryParse(line, out var metadata))
            {
                maskedLines.Add(
                    $"{metadata.Date} {metadata.Time} {metadata.TimeZone} {metadata.Level} {MaskedValue}");
            }
            else
            {
                maskedLines.Add(MaskedValue);
            }
        }

        return new SensitiveDataMaskingResult(maskedLines);
    }
}

public sealed class SensitiveDataMaskingResult
{
    internal SensitiveDataMaskingResult(IReadOnlyList<string> maskedLines)
    {
        MaskedLines = maskedLines;
    }

    public int SensitiveLineCount => MaskedLines.Count;

    public IReadOnlyList<string> MaskedLines { get; }
}
