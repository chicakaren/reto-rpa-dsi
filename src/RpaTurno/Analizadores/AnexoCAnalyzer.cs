namespace RpaTurno.Analizadores;

public sealed class AnexoCAnalyzer
{
    private static readonly string[] QueueTableColumns =
    [
        "cola",
        "mensajes_listos",
        "sin_confirmar",
        "consumidores"
    ];

    public IReadOnlyList<QueueStatus> ReadQueues(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var queues = new List<QueueStatus>();
        var insideQueueSection = false;
        var headerFound = false;

        foreach (var sourceLine in lines)
        {
            var line = sourceLine.Trim();
            if (line.StartsWith("==", StringComparison.Ordinal))
            {
                if (line.Contains("ESTADO DE COLAS", StringComparison.OrdinalIgnoreCase))
                {
                    insideQueueSection = true;
                    headerFound = false;
                    continue;
                }

                if (insideQueueSection)
                {
                    if (!headerFound)
                    {
                        throw new AnexoCValidationException(AnexoCValidationIssue.HeaderNotRecognized);
                    }

                    break;
                }
            }

            if (!insideQueueSection)
            {
                continue;
            }

            if (line.Length == 0)
            {
                if (headerFound && queues.Count > 0)
                {
                    break;
                }

                continue;
            }

            var fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (!headerFound)
            {
                if (fields.Length >= QueueTableColumns.Length &&
                    QueueTableColumns.Select((column, index) =>
                        string.Equals(fields[index], column, StringComparison.OrdinalIgnoreCase)).All(matches => matches))
                {
                    headerFound = true;
                }

                continue;
            }

            if (fields.Length < 4 ||
                !int.TryParse(fields[1], out var readyMessages) ||
                !int.TryParse(fields[2], out var unconfirmedMessages) ||
                !int.TryParse(fields[3], out var consumers) ||
                readyMessages < 0 || unconfirmedMessages < 0 || consumers < 0)
            {
                throw new AnexoCValidationException(AnexoCValidationIssue.InvalidRow);
            }

            queues.Add(new QueueStatus(fields[0], readyMessages, unconfirmedMessages, consumers));
        }

        if (!insideQueueSection || !headerFound)
        {
            throw new AnexoCValidationException(AnexoCValidationIssue.HeaderNotRecognized);
        }

        return queues;
    }

    public IReadOnlyList<QueueStatus> FindWorkQueuesWithPendingMessagesAndNoConsumers(
        IEnumerable<QueueStatus> queues)
    {
        ArgumentNullException.ThrowIfNull(queues);

        return queues
            .Where(queue => !IsDeadLetterQueue(queue.QueueName) &&
                            queue.ReadyMessages > 0 &&
                            queue.Consumers == 0)
            .ToArray();
    }

    public IReadOnlyList<DeadLetterQueueFinding> FindDeadLetterQueuesOver100Messages(
        IEnumerable<QueueStatus> queues)
    {
        ArgumentNullException.ThrowIfNull(queues);

        return queues
            .Where(queue => IsDeadLetterQueue(queue.QueueName) && queue.TotalMessages > 100)
            .Select(queue => new DeadLetterQueueFinding(queue, queue.TotalMessages))
            .ToArray();
    }

    private static bool IsDeadLetterQueue(string queueName) =>
        queueName.EndsWith(".dlq", StringComparison.OrdinalIgnoreCase);
}

public enum AnexoCValidationIssue
{
    HeaderNotRecognized,
    InvalidRow
}

public sealed class AnexoCValidationException : Exception
{
    public AnexoCValidationException(AnexoCValidationIssue issue)
        : base("La validación de la tabla de colas no fue satisfactoria.")
    {
        Issue = issue;
    }

    public AnexoCValidationIssue Issue { get; }
}

public sealed record QueueStatus(
    string QueueName,
    int ReadyMessages,
    int UnconfirmedMessages,
    int Consumers)
{
    public long TotalMessages => (long)ReadyMessages + UnconfirmedMessages;
}

public sealed record DeadLetterQueueFinding(QueueStatus Queue, long TotalMessages);
