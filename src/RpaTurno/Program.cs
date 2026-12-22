namespace RpaTurno;

using System.Globalization;
using RpaTurno.Analizadores;
using RpaTurno.Seguridad;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length is < 1 or > 2 ||
            (args.Length == 2 && args[1] != "--mostrar-nombres"))
        {
            Console.WriteLine("Uso: RpaTurno <carpeta-de-anexos> [--mostrar-nombres]");
            return 1;
        }

        var showOriginalNames = args.Length == 2;
        var currentAnnex = "A";
        var currentStage = "lectura";

        try
        {
            var lines = File.ReadAllLines(Path.Combine(args[0], "anexo_a.txt"));
            currentStage = "análisis (conteo y enmascaramiento)";
            var analysis = new AnexoAAnalyzer().Analyze(lines);
            var memoryFindings = new AnexoAAnalyzer().AnalyzeMemoryUsage(lines);
            var masking = new SensitiveDataMasker().MaskSensitiveLines(lines);

            currentAnnex = "B";
            currentStage = "lectura y validación del CSV";
            var anexoBAnalyzer = new AnexoBAnalyzer();
            var anexoBRecords = anexoBAnalyzer.ReadRecords(
                Path.Combine(args[0], "anexo_b.csv"));

            currentStage = "análisis de aumentos de duración";
            var durationFindings =
                anexoBAnalyzer.FindDurationIncreasesOver50Percent(anexoBRecords);

            currentStage = "análisis de tasas de éxito";
            var lowSuccessFindings =
                anexoBAnalyzer.FindSuccessRatesBelow100Percent(anexoBRecords);

            currentAnnex = "C";
            currentStage = "lectura del archivo";
            var anexoCLines = File.ReadAllLines(
                Path.Combine(args[0], "anexo_c.txt"));

            currentStage = "validación de la tabla de estado de colas";
            var anexoCAnalyzer = new AnexoCAnalyzer();
            var queues = anexoCAnalyzer.ReadQueues(anexoCLines);

            currentStage = "análisis de colas de trabajo";
            var workQueueFindings =
                anexoCAnalyzer.FindWorkQueuesWithPendingMessagesAndNoConsumers(queues);

            currentStage = "análisis de colas DLQ";
            var deadLetterFindings =
                anexoCAnalyzer.FindDeadLetterQueuesOver100Messages(queues);

            var displayNames = new DisplayNameMapper(showOriginalNames);
            displayNames.RegisterBots(anexoBRecords.Select(record => record.Bot));
            displayNames.RegisterQueues(queues.Select(queue => queue.QueueName));
            displayNames.RegisterServers(memoryFindings.Select(finding => finding.Measurement.ServerId));

            Console.WriteLine("Conteo por nivel:");
            foreach (var level in new[] { "DEBUG", "INFO", "WARN", "ERROR", "FATAL" })
            {
                Console.WriteLine($"{level}: {analysis.LevelCounts[level]}");
            }

            if (analysis.FirstErrorUtc is { } firstErrorUtc &&
                analysis.FirstErrorColombia is { } firstErrorColombia)
            {
                Console.WriteLine("Primer ERROR:");
                Console.WriteLine($"UTC: {firstErrorUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");
                Console.WriteLine($"Colombia (UTC-5): {firstErrorColombia.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");
            }
            else
            {
                Console.WriteLine("No se encontraron entradas con nivel ERROR.");
            }

            Console.WriteLine($"Líneas con datos sensibles detectadas: {masking.SensitiveLineCount}");
            Console.WriteLine("Líneas enmascaradas:");
            foreach (var maskedLine in masking.MaskedLines)
            {
                Console.WriteLine(maskedLine);
            }

            Console.WriteLine("Monitoreo del consumo de memoria:");
            if (memoryFindings.Count == 0)
            {
                Console.WriteLine("No hay datos disponibles para realizar el chequeo; esto no confirma que la memoria esté en condiciones normales.");
            }

            foreach (var finding in memoryFindings)
            {
                var measurement = finding.Measurement;
                var timestamp = measurement.TimestampUtc.ToString(
                    "yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
                var status = finding.Status switch
                {
                    MemoryUsageStatus.Normal => "NORMAL",
                    MemoryUsageStatus.Warning => "ADVERTENCIA",
                    MemoryUsageStatus.Critical => "CRÍTICO",
                    _ => "DESCONOCIDO"
                };

                Console.WriteLine(
                    $"{timestamp}: {displayNames.GetServerName(measurement.ServerId)}, " +
                    $"{measurement.Percentage.ToString("0.##", CultureInfo.InvariantCulture)} %, " +
                    $"{status}, variación {FormatMemoryVariation(finding.ChangeFromPreviousPercentagePoints)}.");
            }

            Console.WriteLine("Bots con aumentos de duración superiores al 50 %:");
            if (durationFindings.Count == 0)
            {
                Console.WriteLine("Ninguno.");
            }

            foreach (var finding in durationFindings)
            {
                Console.WriteLine(
                    $"{displayNames.GetBotName(finding.Bot)}: promedio inicial {finding.InitialAverageDurationMinutes.ToString("0.##", CultureInfo.InvariantCulture)} min " +
                    $"({finding.InitialStartDate:yyyy-MM-dd} a {finding.InitialEndDate:yyyy-MM-dd}), " +
                    $"último día {finding.FinalDurationMinutes.ToString("0.##", CultureInfo.InvariantCulture)} min " +
                    $"({finding.FinalDate:yyyy-MM-dd}), aumento {finding.IncreasePercent.ToString("0.##", CultureInfo.InvariantCulture)} %.");
            }

            Console.WriteLine("Días con tasa de éxito inferior al 100 %:");
            if (lowSuccessFindings.Count == 0)
            {
                Console.WriteLine("Ninguno.");
            }

            foreach (var finding in lowSuccessFindings)
            {
                Console.WriteLine(
                    $"{displayNames.GetBotName(finding.Bot)}: {finding.Date:yyyy-MM-dd}, " +
                    $"tasa de éxito {finding.SuccessRatePercent.ToString("0.##", CultureInfo.InvariantCulture)} %.");
            }

            Console.WriteLine("Colas de trabajo con mensajes pendientes y sin consumidores:");
            if (workQueueFindings.Count == 0)
            {
                Console.WriteLine("Ninguna.");
            }

            foreach (var queue in workQueueFindings)
            {
                Console.WriteLine(
                    $"{displayNames.GetQueueName(queue.QueueName)}: {queue.ReadyMessages} mensajes listos, {queue.Consumers} consumidores.");
            }

            Console.WriteLine("Colas DLQ con más de 100 mensajes:");
            if (deadLetterFindings.Count == 0)
            {
                Console.WriteLine("Ninguna.");
            }

            foreach (var finding in deadLetterFindings)
            {
                Console.WriteLine(
                    $"{displayNames.GetQueueName(finding.Queue.QueueName)}: {finding.TotalMessages} mensajes en total " +
                    $"({finding.Queue.ReadyMessages} listos, {finding.Queue.UnconfirmedMessages} sin confirmar).");
            }

            return 0;
        }
        catch (AnexoBValidationException exception)
        {
            var safeReason = exception.Issue switch
            {
                AnexoBValidationIssue.HeaderNotRecognized => "encabezado del CSV no reconocido",
                AnexoBValidationIssue.DuplicateHeader => "encabezado con columnas duplicadas",
                AnexoBValidationIssue.RequiredColumnMissing => "falta una columna requerida",
                AnexoBValidationIssue.InvalidRow => "fila del CSV con estructura inválida",
                AnexoBValidationIssue.InvalidValue => "valor de fila no válido",
                AnexoBValidationIssue.InvalidCsvSyntax => "estructura CSV no válida",
                _ => "validación del CSV no satisfactoria"
            };

            Console.WriteLine(
                $"Error durante {currentStage} del Anexo B ({exception.GetType().Name}): {safeReason}.");
            return 1;
        }
        catch (AnexoCValidationException exception)
        {
            var safeReason = exception.Issue switch
            {
                AnexoCValidationIssue.HeaderNotRecognized => "encabezado de tabla no reconocido",
                AnexoCValidationIssue.InvalidRow => "fila inválida en la tabla de colas",
                _ => "validación de la tabla no satisfactoria"
            };

            Console.WriteLine(
                $"Error durante {currentStage} del Anexo C ({exception.GetType().Name}): {safeReason}.");
            return 1;
        }
        catch (Exception exception)
        {
            Console.WriteLine(
                $"Error durante la {currentStage} del Anexo {currentAnnex} ({exception.GetType().Name}).");
            return 1;
        }
    }

    private static string FormatMemoryVariation(decimal? change) => change switch
    {
        null => "sin medición anterior",
        > 0m => $"+{change.Value.ToString("0.##", CultureInfo.InvariantCulture)} puntos porcentuales",
        _ => $"{change.Value.ToString("0.##", CultureInfo.InvariantCulture)} puntos porcentuales"
    };
}
