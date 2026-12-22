using System.Globalization;

namespace RpaTurno.Seguridad;

public sealed class DisplayNameMapper
{
    private readonly bool _showOriginalNames;
    private readonly Dictionary<string, string> _botNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _queueNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _serverNames = new(StringComparer.Ordinal);

    public DisplayNameMapper(bool showOriginalNames)
    {
        _showOriginalNames = showOriginalNames;
    }

    public void RegisterBots(IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);

        foreach (var name in names)
        {
            GetBotName(name);
        }
    }

    public void RegisterQueues(IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);

        foreach (var name in names)
        {
            GetQueueName(name);
        }
    }

    public void RegisterServers(IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);

        foreach (var name in names)
        {
            GetServerName(name);
        }
    }

    public string GetBotName(string originalName) =>
        _showOriginalNames ? originalName : GetOrAdd(_botNames, originalName, "Bot");

    public string GetQueueName(string originalName) =>
        _showOriginalNames ? originalName : GetOrAdd(_queueNames, originalName, "Cola");

    public string GetServerName(string originalName) =>
        GetOrAdd(_serverNames, originalName, "Servidor");

    private static string GetOrAdd(
        Dictionary<string, string> names,
        string originalName,
        string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalName);

        if (!names.TryGetValue(originalName, out var displayName))
        {
            displayName = $"{label} {(names.Count + 1).ToString("D2", CultureInfo.InvariantCulture)}";
            names.Add(originalName, displayName);
        }

        return displayName;
    }
}
