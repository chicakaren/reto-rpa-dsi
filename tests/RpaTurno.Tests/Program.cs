namespace RpaTurno.Tests;

using RpaTurno.Analizadores;
using RpaTurno.Seguridad;

internal static class Program
{
    private const string MaskMarker = "[DATOS SENSIBLES ENMASCARADOS]";

    private static int Main()
    {
        var repositoryRoot = FindRepositoryRoot();
        var samplePath = Path.Combine(
            repositoryRoot, "Datos-Prueba", "anexo_a.txt");
        var anexoBCsvPath = Path.Combine(
            repositoryRoot, "Datos-Prueba", "anexo_b.csv");
        var anexoCPath = Path.Combine(
            repositoryRoot, "Datos-Prueba", "anexo_c.txt");

        var failures = 0;

        var tests = new (string Name, Action Test)[]
        {
        ("Conteo de los cinco niveles", () => TestLevelCounts(samplePath)),
        ("Primer ERROR y conversión horaria", () => TestFirstErrorAndTimeConversion(samplePath)),
        ("Enmascaramiento de datos ficticios", () => TestSensitiveDataMasking(samplePath)),
        ("Protección de campos sensibles vacíos", TestEmptySensitiveFields),
        ("Protección de ERROR con datos sensibles", TestSensitiveErrorDoesNotLeak),
        ("Línea inválida protegida sin interrumpir el procesamiento", TestInvalidSensitiveLineDoesNotStopProcessing),
        ("Protección de campos sensibles con espacios", TestSensitiveFieldsWithSpaces),
        ("Consumo inferior al 90 % es normal", () => TestMemoryStatus("89", MemoryUsageStatus.Normal)),
        ("Consumo del 90 % es advertencia", () => TestMemoryStatus("90", MemoryUsageStatus.Warning)),
        ("Consumo del 94 % es advertencia", () => TestMemoryStatus("94", MemoryUsageStatus.Warning)),
        ("Consumo del 95 % es crítico", () => TestMemoryStatus("95", MemoryUsageStatus.Critical)),
        ("Aumento de memoria calculado en puntos porcentuales", TestMemoryIncrease),
        ("Disminución de memoria calculada en puntos porcentuales", TestMemoryDecrease),
        ("Porcentajes inválidos excluidos del análisis", TestInvalidMemoryPercentagesExcluded),
        ("Orden cronológico y comparación independiente por servidor", TestMemoryOrderAndServerIsolation),
        ("Nombres de servidores siempre generalizados", TestServerNamesAlwaysGeneric),
        ("Aumento de duración del 60 % identificado", () => TestSixtyPercentIncrease(anexoBCsvPath)),
        ("Aumento de duración del 50 % excluido", () => TestExactlyFiftyPercentExcluded(anexoBCsvPath)),
        ("Tasas de éxito inferiores al 100 % identificadas", () => TestLowSuccessRates(anexoBCsvPath)),
        ("Días sin ejecuciones esperadas excluidos de tasas bajas", () => TestUnscheduledDayExcluded(anexoBCsvPath)),
        ("Orden de entrada no altera el cálculo cronológico", () => TestDurationOrderIsChronological(anexoBCsvPath)),
        ("Bot sin ejecución programada al final no genera alerta", () => TestUnscheduledFinalDayHasNoDurationAlert(anexoBCsvPath)),
        ("Cola de trabajo pendiente sin consumidores identificada", () => TestWorkQueueWithoutConsumers(anexoCPath)),
        ("Colas vacías o con consumidores no generan alerta de trabajo", () => TestOtherWorkQueuesExcluded(anexoCPath)),
        ("DLQ con 101 mensajes identificada", () => TestDeadLetterQueueOver100(anexoCPath)),
        ("DLQ con exactamente 100 mensajes excluida", () => TestDeadLetterQueueAt100Excluded(anexoCPath)),
        ("DLQ excluidas del análisis de colas de trabajo", () => TestDeadLetterQueueNotWorkAlert(anexoCPath)),
        ("Secciones posteriores no se leen como tabla de colas", () => TestLaterSectionsIgnored(anexoCPath)),
        ("Mensajes sin confirmar se suman al total de la DLQ", TestUnconfirmedMessagesCountTowardDeadLetterThreshold),
        ("Nombres técnicos ocultos por defecto", TestNamesAreHiddenByDefault),
        ("Un bot conserva su alias entre análisis", () => TestBotAliasIsConsistent(anexoBCsvPath)),
        ("Mostrar nombres no desactiva el enmascaramiento", TestShowNamesKeepsPatientMasking),
        ("Tabla sin encabezado produce error", TestMissingQueueHeaderIsInvalid),
        ("Fila inválida de colas produce error", TestInvalidQueueRowIsInvalid),
        ("CSV B omite comentarios y líneas vacías antes del encabezado", () => TestCsvPreambleIgnored(anexoBCsvPath))
        };

        foreach (var test in tests)
        {
            RunTest(test.Name, test.Test, ref failures);
        }

        Console.WriteLine(
            $"Resultado: {tests.Length - failures} de {tests.Length} pruebas pasaron.");

        return failures == 0 ? 0 : 1;
    }

    private static void TestMemoryStatus(string percentage, MemoryUsageStatus expectedStatus)
    {
        var findings = new AnexoAAnalyzer().AnalyzeMemoryUsage(
            [MemoryLog("2026-10-14 01:00:00", "servidor-demo", percentage)]);

        Ensure(findings.Count == 1 && findings[0].Status == expectedStatus,
            "La medición no recibió el estado esperado.");
    }

    private static void TestMemoryIncrease()
    {
        var findings = new AnexoAAnalyzer().AnalyzeMemoryUsage(
        [
            MemoryLog("2026-10-14 01:00:00", "servidor-demo", "89"),
            MemoryLog("2026-10-14 01:05:00", "servidor-demo", "90"),
            MemoryLog("2026-10-14 01:10:00", "servidor-demo", "95")
        ]);

        Ensure(findings.Count == 3 &&
               findings[0].ChangeFromPreviousPercentagePoints is null &&
               findings[1].ChangeFromPreviousPercentagePoints == 1m &&
               findings[2].ChangeFromPreviousPercentagePoints == 5m,
            "No se calcularon correctamente los aumentos entre mediciones.");
    }

    private static void TestMemoryDecrease()
    {
        var findings = new AnexoAAnalyzer().AnalyzeMemoryUsage(
        [
            MemoryLog("2026-10-14 01:00:00", "servidor-demo", "98"),
            MemoryLog("2026-10-14 01:05:00", "servidor-demo", "85")
        ]);

        Ensure(findings.Count == 2 &&
               findings[1].ChangeFromPreviousPercentagePoints == -13m,
            "No se calculó correctamente la disminución entre mediciones.");
    }

    private static void TestInvalidMemoryPercentagesExcluded()
    {
        var findings = new AnexoAAnalyzer().AnalyzeMemoryUsage(
        [
            MemoryLog("2026-10-14 01:00:00", "servidor-demo", "90"),
            MemoryLog("2026-10-14 01:05:00", "servidor-demo", "-1"),
            MemoryLog("2026-10-14 01:10:00", "servidor-demo", "101"),
            MemoryLog("2026-10-14 01:15:00", "servidor-demo", "sin-dato"),
            MemoryLog("2026-10-14 01:20:00", "servidor-demo", "95")
        ]);

        Ensure(findings.Count == 2 &&
               findings[0].Status == MemoryUsageStatus.Warning &&
               findings[1].Status == MemoryUsageStatus.Critical &&
               findings[1].ChangeFromPreviousPercentagePoints == 5m,
            "Un porcentaje inválido generó una alerta o alteró la variación.");
    }

    private static void TestMemoryOrderAndServerIsolation()
    {
        var findings = new AnexoAAnalyzer().AnalyzeMemoryUsage(
        [
            MemoryLog("2026-10-14 01:10:00", "servidor-a", "95"),
            MemoryLog("2026-10-14 01:05:00", "servidor-b", "92"),
            MemoryLog("2026-10-14 01:00:00", "servidor-a", "90"),
            MemoryLog("2026-10-14 01:00:00", "servidor-b", "88")
        ]);

        var serverA = findings.Where(item => item.Measurement.ServerId == "servidor-a").ToArray();
        var serverB = findings.Where(item => item.Measurement.ServerId == "servidor-b").ToArray();
        Ensure(serverA.Length == 2 && serverB.Length == 2 &&
               serverA[0].Measurement.Percentage == 90m &&
               serverA[0].ChangeFromPreviousPercentagePoints is null &&
               serverA[1].Measurement.Percentage == 95m &&
               serverA[1].ChangeFromPreviousPercentagePoints == 5m &&
               serverB[0].Measurement.Percentage == 88m &&
               serverB[0].ChangeFromPreviousPercentagePoints is null &&
               serverB[1].Measurement.Percentage == 92m &&
               serverB[1].ChangeFromPreviousPercentagePoints == 4m,
            "El orden cronológico o el aislamiento entre servidores no se respetó.");
    }

    private static void TestServerNamesAlwaysGeneric()
    {
        var displayNames = new DisplayNameMapper(showOriginalNames: true);
        displayNames.RegisterServers(["servidor-demo"]);

        Ensure(displayNames.GetServerName("servidor-demo") == "Servidor 01",
            "El identificador técnico del servidor no se generalizó.");
    }

    private static string MemoryLog(string timestamp, string server, string percentage) =>
        $"{timestamp} UTC WARN [monitor-demo] Uso de memoria en {server}: {percentage}% (14.2 GB / 16 GB)";

    private static void TestSixtyPercentIncrease(string csvPath)
    {
        var analyzer = new AnexoBAnalyzer();
        var records = analyzer.ReadRecords(csvPath);
        var findings = analyzer.FindDurationIncreasesOver50Percent(records);

        Ensure(findings.Count == 1 && findings[0].Bot == "bot_demo_a",
            "No se identificó únicamente el aumento superior al 50 %.");
        Ensure(findings[0].InitialAverageDurationMinutes == 10m &&
               findings[0].FinalDurationMinutes == 16m &&
               findings[0].IncreasePercent == 60m,
            "El promedio inicial, la duración final o el porcentaje calculado no coinciden.");
    }

    private static void TestExactlyFiftyPercentExcluded(string csvPath)
    {
        var analyzer = new AnexoBAnalyzer();
        var findings = analyzer.FindDurationIncreasesOver50Percent(
            analyzer.ReadRecords(csvPath));

        Ensure(findings.All(finding => finding.Bot != "bot_demo_b"),
            "Se incluyó un aumento que es exactamente del 50 %.");
    }

    private static void TestCsvPreambleIgnored(string csvPath)
    {
        var analyzer = new AnexoBAnalyzer();
        var originalLines = File.ReadAllLines(csvPath);
        var decoratedLines = new[]
        {
            "",
            "# Datos ficticios para pruebas",
            "   ",
            "  # Encabezado del tablero"
        }.Concat(originalLines);

        var expectedRecords = analyzer.ReadRecords(csvPath);
        var actualRecords = analyzer.ReadRecords(decoratedLines);

        Ensure(actualRecords.Count == expectedRecords.Count &&
               actualRecords.Count == 12,
            "No se leyeron todas las filas después del preámbulo ficticio.");
        Ensure(actualRecords[0] == expectedRecords[0] &&
               actualRecords[^1] == expectedRecords[^1],
            "El preámbulo alteró los primeros o últimos registros del CSV ficticio.");
    }

    private static void TestLowSuccessRates(string csvPath)
    {
        var analyzer = new AnexoBAnalyzer();
        var findings = analyzer.FindSuccessRatesBelow100Percent(
            analyzer.ReadRecords(csvPath));

        Ensure(findings.Count == 2, "La cantidad de tasas inferiores al 100 % no coincide.");
        Ensure(findings.Any(finding =>
                finding.Bot == "bot_demo_a" &&
                finding.Date == new DateOnly(2026, 10, 15) &&
                finding.SuccessRatePercent == 50m),
            "No se identificó la tasa del 50 % esperada.");
        Ensure(findings.Any(finding =>
                finding.Bot == "bot_demo_b" &&
                finding.Date == new DateOnly(2026, 10, 16) &&
                finding.SuccessRatePercent == 0m),
            "No se identificó la tasa del 0 % esperada.");
    }

    private static void TestUnscheduledDayExcluded(string csvPath)
    {
        var analyzer = new AnexoBAnalyzer();
        var findings = analyzer.FindSuccessRatesBelow100Percent(
            analyzer.ReadRecords(csvPath));

        Ensure(findings.All(finding =>
                finding.Bot != "bot_demo_c" || finding.Date != new DateOnly(2026, 10, 17)),
            "Se incluyó una fecha sin ejecuciones esperadas en las tasas bajas.");
    }

    private static void TestDurationOrderIsChronological(string csvPath)
    {
        var analyzer = new AnexoBAnalyzer();
        var records = analyzer.ReadRecords(csvPath);
        var findings = analyzer.FindDurationIncreasesOver50Percent(records.Reverse());

        Ensure(findings.Count == 1 && findings[0].Bot == "bot_demo_a" &&
               findings[0].InitialAverageDurationMinutes == 10m &&
               findings[0].FinalDurationMinutes == 16m &&
               findings[0].IncreasePercent == 60m,
            "El orden de entrada alteró el periodo cronológico comparado.");
    }

    private static void TestUnscheduledFinalDayHasNoDurationAlert(string csvPath)
    {
        var analyzer = new AnexoBAnalyzer();
        var findings = analyzer.FindDurationIncreasesOver50Percent(
            analyzer.ReadRecords(csvPath));

        Ensure(findings.All(finding => finding.Bot != "bot_demo_c"),
            "Se usó la duración de cero minutos de un día no programado.");
    }

    private static void TestWorkQueueWithoutConsumers(string filePath)
    {
        var analyzer = new AnexoCAnalyzer();
        var queues = analyzer.ReadQueues(File.ReadLines(filePath));
        var findings = analyzer.FindWorkQueuesWithPendingMessagesAndNoConsumers(queues);

        Ensure(findings.Count == 1 &&
               findings[0].QueueName == "q.demo.sin_consumidor" &&
               findings[0].ReadyMessages == 12 &&
               findings[0].Consumers == 0,
            "No se identificó la cola de trabajo esperada.");
    }

    private static void TestOtherWorkQueuesExcluded(string filePath)
    {
        var analyzer = new AnexoCAnalyzer();
        var queues = analyzer.ReadQueues(File.ReadLines(filePath));
        var findings = analyzer.FindWorkQueuesWithPendingMessagesAndNoConsumers(queues);

        Ensure(findings.All(queue => queue.QueueName != "q.demo.activa" &&
                                     queue.QueueName != "q.demo.vacia"),
            "Una cola activa o vacía generó una alerta de cola de trabajo.");
    }

    private static void TestDeadLetterQueueOver100(string filePath)
    {
        var analyzer = new AnexoCAnalyzer();
        var queues = analyzer.ReadQueues(File.ReadLines(filePath));
        var findings = analyzer.FindDeadLetterQueuesOver100Messages(queues);

        Ensure(findings.Count == 1 &&
               findings[0].Queue.QueueName == "q.demo.a.dlq" &&
               findings[0].TotalMessages == 101,
            "No se identificó la DLQ que supera 100 mensajes.");
    }

    private static void TestDeadLetterQueueAt100Excluded(string filePath)
    {
        var analyzer = new AnexoCAnalyzer();
        var queues = analyzer.ReadQueues(File.ReadLines(filePath));
        var findings = analyzer.FindDeadLetterQueuesOver100Messages(queues);

        Ensure(findings.All(finding => finding.Queue.QueueName != "q.demo.b.dlq"),
            "Se incluyó una DLQ con exactamente 100 mensajes.");
    }

    private static void TestDeadLetterQueueNotWorkAlert(string filePath)
    {
        var analyzer = new AnexoCAnalyzer();
        var queues = analyzer.ReadQueues(File.ReadLines(filePath));
        var findings = analyzer.FindWorkQueuesWithPendingMessagesAndNoConsumers(queues);

        Ensure(findings.All(queue => !queue.QueueName.EndsWith(".dlq", StringComparison.OrdinalIgnoreCase)),
            "Una DLQ se clasificó también como cola de trabajo.");
    }

    private static void TestLaterSectionsIgnored(string filePath)
    {
        var analyzer = new AnexoCAnalyzer();
        var lines = File.ReadLines(filePath).Concat(
        [
            "== PARTE 2 · OTRA SECCIÓN ==",
            "q.demo.falsa 999 0 0 1 hora"
        ]);
        var queues = analyzer.ReadQueues(lines);

        Ensure(queues.Count == 5 && queues.All(queue => queue.QueueName != "q.demo.falsa"),
            "Se interpretó una sección posterior como parte de la tabla de colas.");
    }

    private static void TestUnconfirmedMessagesCountTowardDeadLetterThreshold()
    {
        var analyzer = new AnexoCAnalyzer();
        var queues = new[]
        {
            new QueueStatus("q.demo.variante.dlq", 99, 2, 0)
        };
        var findings = analyzer.FindDeadLetterQueuesOver100Messages(queues);

        Ensure(findings.Count == 1 && findings[0].TotalMessages == 101,
            "Los mensajes sin confirmar no se sumaron al total de la DLQ.");
    }

    private static void TestNamesAreHiddenByDefault()
    {
        var displayNames = new DisplayNameMapper(showOriginalNames: false);
        displayNames.RegisterBots(["bot_demo_a", "bot_demo_b"]);
        displayNames.RegisterQueues(["q.demo.sin_consumidor", "q.demo.a.dlq"]);

        var botLabel = displayNames.GetBotName("bot_demo_a");
        var queueLabel = displayNames.GetQueueName("q.demo.sin_consumidor");

        Ensure(botLabel == "Bot 01" && queueLabel == "Cola 01",
            "Los nombres no se generalizaron con los identificadores esperados.");
        Ensure(!botLabel.Contains("bot_demo_a", StringComparison.Ordinal) &&
               !queueLabel.Contains("q.demo.sin_consumidor", StringComparison.Ordinal),
            "La salida anonimizada contiene un nombre técnico.");
    }

    private static void TestBotAliasIsConsistent(string csvPath)
    {
        var analyzer = new AnexoBAnalyzer();
        var records = analyzer.ReadRecords(csvPath);
        var durationFindings = analyzer.FindDurationIncreasesOver50Percent(records);
        var lowSuccessFindings = analyzer.FindSuccessRatesBelow100Percent(records);
        var displayNames = new DisplayNameMapper(showOriginalNames: false);
        displayNames.RegisterBots(records.Select(record => record.Bot));

        var durationBot = durationFindings.Single(finding => finding.Bot == "bot_demo_a");
        var lowSuccessBot = lowSuccessFindings.Single(finding => finding.Bot == "bot_demo_a");

        Ensure(displayNames.GetBotName(durationBot.Bot) == "Bot 01" &&
               displayNames.GetBotName(durationBot.Bot) == displayNames.GetBotName(lowSuccessBot.Bot),
            "El mismo bot recibió alias distintos entre los análisis del Anexo B.");
    }

    private static void TestShowNamesKeepsPatientMasking()
    {
        var displayNames = new DisplayNameMapper(showOriginalNames: true);
        const string botName = "bot_demo_a";
        const string queueName = "q.demo.sin_consumidor";
        const string patientLine =
            "2026-10-14 01:04:00 UTC DEBUG [worker-demo] nombre=Persona Prueba Alfa";

        var masking = new SensitiveDataMasker().MaskSensitiveLines([patientLine]);

        Ensure(displayNames.GetBotName(botName) == botName &&
               displayNames.GetQueueName(queueName) == queueName,
            "La opción para mostrar nombres no devolvió los nombres técnicos.");
        Ensure(masking.MaskedLines.Count == 1 &&
               masking.MaskedLines[0] == $"2026-10-14 01:04:00 UTC DEBUG {MaskMarker}" &&
               !masking.MaskedLines[0].Contains("Persona Prueba Alfa", StringComparison.Ordinal),
            "Mostrar nombres técnicos desactivó o alteró el enmascaramiento de pacientes.");
    }

    private static void TestMissingQueueHeaderIsInvalid()
    {
        var analyzer = new AnexoCAnalyzer();
        var lines = new[]
        {
            "== PARTE 1 · ESTADO DE COLAS ==",
            "q.demo.sin_consumidor 12 0 0 2 horas"
        };

        EnsureThrowsValidation(() => analyzer.ReadQueues(lines), AnexoCValidationIssue.HeaderNotRecognized,
            "Una tabla sin encabezado se interpretó como una tabla válida vacía.");
    }

    private static void TestInvalidQueueRowIsInvalid()
    {
        var analyzer = new AnexoCAnalyzer();
        var lines = new[]
        {
            "== PARTE 1 · ESTADO DE COLAS ==",
            "cola mensajes_listos sin_confirmar consumidores edad_mensaje_mas_antiguo",
            "q.demo.valida 12 0 0 2 horas",
            "q.demo.invalida no-numero 0 0 1 hora"
        };

        EnsureThrowsValidation(() => analyzer.ReadQueues(lines), AnexoCValidationIssue.InvalidRow,
            "Una fila inválida no se reportó y pudo dejar un análisis incompleto.");
    }

    private static void EnsureThrowsValidation(
        Action action,
        AnexoCValidationIssue expectedIssue,
        string safeMessage)
    {
        try
        {
            action();
        }
        catch (AnexoCValidationException exception) when (exception.Issue == expectedIssue)
        {
            return;
        }

        throw new InvalidOperationException(safeMessage);
    }

    private static void TestLevelCounts(string samplePath)
    {
        var result = new AnexoAAnalyzer().Analyze(File.ReadLines(samplePath));
        var expected = new Dictionary<string, int>
        {
            ["DEBUG"] = 2,
            ["INFO"] = 1,
            ["WARN"] = 1,
            ["ERROR"] = 2,
            ["FATAL"] = 1
        };

        foreach (var pair in expected)
        {
            Ensure(result.LevelCounts.TryGetValue(pair.Key, out var actual) && actual == pair.Value,
                "El conteo de niveles no coincide con el esperado.");
        }
    }

    private static void TestFirstErrorAndTimeConversion(string samplePath)
    {
        var result = new AnexoAAnalyzer().Analyze(File.ReadLines(samplePath));
        var expectedUtc = new DateTimeOffset(2026, 10, 14, 1, 3, 0, TimeSpan.Zero);
        var expectedColombia = new DateTimeOffset(2026, 10, 13, 20, 3, 0, TimeSpan.FromHours(-5));

        Ensure(result.FirstErrorUtc == expectedUtc, "La fecha y hora UTC del primer ERROR no coincide.");
        Ensure(result.FirstErrorColombia is { } actualColombia &&actualColombia.EqualsExact(expectedColombia),
                 "La conversión a hora Colombia no coincide." );
    }

    private static void TestSensitiveDataMasking(string samplePath)
    {
        var lines = File.ReadLines(samplePath);
        var result = new SensitiveDataMasker().MaskSensitiveLines(lines);
        const string expected = $"2026-10-14 01:04:00 UTC DEBUG {MaskMarker}";

        Ensure(result.SensitiveLineCount == 1, "La cantidad de líneas sensibles no coincide.");
        Ensure(result.MaskedLines.Count == 1 && result.MaskedLines[0] == expected,
            "La línea sensible no se enmascaró con el formato esperado.");
        EnsureDoesNotContainSensitiveSampleValues(result.MaskedLines[0]);
    }

    private static void TestEmptySensitiveFields()
    {
        const string line = "2026-10-14 01:04:00 UTC DEBUG [worker-demo] paciente_id= nombre= dx=";
        var result = new SensitiveDataMasker().MaskSensitiveLines([line]);

        Ensure(result.SensitiveLineCount == 1, "No se detectaron campos sensibles vacíos.");
        Ensure(result.MaskedLines[0] == $"2026-10-14 01:04:00 UTC DEBUG {MaskMarker}",
            "La línea con campos vacíos no conservó únicamente los metadatos.");
    }

    private static void TestSensitiveErrorDoesNotLeak()
    {
        const string line = "2026-10-14 01:03:00 UTC ERROR [worker-demo] paciente_id=DOC-ERROR-001 nombre=Persona Error dx=DX-ERROR.1 factura=FACT-ERROR-001 valor=98765";
        var analysis = new AnexoAAnalyzer().Analyze([line]);
        var masking = new SensitiveDataMasker().MaskSensitiveLines([line]);

        Ensure(analysis.FirstErrorUtc == new DateTimeOffset(2026, 10, 14, 1, 3, 0, TimeSpan.Zero),
            "El primer ERROR no se identificó sin depender del contenido sensible.");
        Ensure(masking.MaskedLines[0] == $"2026-10-14 01:03:00 UTC ERROR {MaskMarker}",
            "El ERROR sensible no se enmascaró completamente.");
        EnsureDoesNotContainSensitiveSampleValues(masking.MaskedLines[0]);
        Ensure(!masking.MaskedLines[0].Contains("DOC-ERROR-001", StringComparison.Ordinal) &&
               !masking.MaskedLines[0].Contains("Persona Error", StringComparison.Ordinal) &&
               !masking.MaskedLines[0].Contains("DX-ERROR.1", StringComparison.Ordinal) &&
               !masking.MaskedLines[0].Contains("FACT-ERROR-001", StringComparison.Ordinal) &&
               !masking.MaskedLines[0].Contains("98765", StringComparison.Ordinal),
            "El ERROR enmascarado conserva contenido sensible.");
    }

    private static void TestInvalidSensitiveLineDoesNotStopProcessing()
    {
        const string invalid = "sin-fecha paciente_id=DOC-BAD-001 nombre=Persona Inválida dx=DX-BAD.1";
        const string valid = "2026-10-14 01:07:00 UTC ERROR [worker-demo] paciente_id=DOC-GOOD-001 nombre=Persona Válida dx=DX-GOOD.1";
        const string following = "2026-10-14 01:08:00 UTC INFO [worker-demo] Procesamiento continúa";
        var lines = new[] { invalid, valid, following };

        var masking = new SensitiveDataMasker().MaskSensitiveLines(lines);
        var analysis = new AnexoAAnalyzer().Analyze(lines);

        Ensure(masking.SensitiveLineCount == 2 && masking.MaskedLines.Count == 2,
            "Una línea inválida interrumpió el conteo de líneas sensibles.");
        Ensure(masking.MaskedLines[0] == MaskMarker,
            "La línea sensible inválida expuso contenido en lugar de usar solo la máscara.");
        Ensure(masking.MaskedLines[1] == $"2026-10-14 01:07:00 UTC ERROR {MaskMarker}",
            "No se procesó la línea sensible válida que seguía a la inválida.");
        Ensure(analysis.FirstErrorUtc == new DateTimeOffset(2026, 10, 14, 1, 7, 0, TimeSpan.Zero) &&
               analysis.LevelCounts["INFO"] == 1,
            "La línea inválida interrumpió el análisis de las demás entradas.");
    }
    private static void TestSensitiveFieldsWithSpaces()
    {
        var lines = new[]
        {
        "2026-10-14 01:04:00 UTC DEBUG [worker-demo] paciente_id = DOC-PRUEBA",
        "2026-10-14 01:04:00 UTC DEBUG [worker-demo] nombre = Persona Prueba",
        "2026-10-14 01:04:00 UTC DEBUG [worker-demo] dx = DX-FICTICIO.1"
    };

        var result = new SensitiveDataMasker().MaskSensitiveLines(lines);

        Ensure(result.SensitiveLineCount == 3,
            "No se detectaron todos los campos sensibles con espacios.");

        Ensure(result.MaskedLines.All(line =>
            line == $"2026-10-14 01:04:00 UTC DEBUG {MaskMarker}"),
            "Las líneas con espacios no se enmascararon correctamente.");
    }

    private static void EnsureDoesNotContainSensitiveSampleValues(string value)
    {
        var sensitiveValues = new[]
        {
            "Persona Prueba Alfa",
            "DOC-FICTICIO-001",
            "DX-FICTICIO.1",
            "DEMO-001",
            "12345"
        };

        Ensure(sensitiveValues.All(sensitiveValue =>
                !value.Contains(sensitiveValue, StringComparison.Ordinal)),
            "La salida enmascarada conserva un valor ficticio sensible.");
    }

    private static void RunTest(string name, Action test, ref int failures)
    {
        try
        {
            test();
            Console.WriteLine($"PASS: {name}");
        }
        catch
        {
            failures++;
            Console.WriteLine($"FAIL: {name} (falló una comprobación; no se muestran datos de entrada).");
        }
    }

    private static void Ensure(bool condition, string safeMessage)
    {
        if (!condition)
        {
            throw new InvalidOperationException(safeMessage);
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Datos-Prueba", "anexo_a.txt")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("No se encontró la carpeta de datos ficticios.");
    }
}
