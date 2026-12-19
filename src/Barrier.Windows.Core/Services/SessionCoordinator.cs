using Barrier.Windows.Core.Models;
using System.Text.Json;

namespace Barrier.Windows.Core.Services;

public sealed class SessionCoordinator
{
    private readonly string _stateFile;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public SessionCoordinator(string stateFile) => _stateFile = stateFile;

    public FocusSession? Load()
    {
        if (!File.Exists(_stateFile)) return null;
        try { return JsonSerializer.Deserialize<FocusSession>(File.ReadAllText(_stateFile), JsonOptions); }
        catch (JsonException) { throw new InvalidDataException("Barrier session state is unreadable. Recovery is required; it was not silently discarded."); }
    }

    public FocusSession StartStrictSession(
        TimeSpan duration,
        IEnumerable<string> appPaths,
        IEnumerable<string> websiteDomains,
        DateTimeOffset? now = null)
    {
        if (duration < TimeSpan.FromMinutes(5) || duration > TimeSpan.FromDays(7))
            throw new ArgumentOutOfRangeException(nameof(duration), "Session duration must be between 5 minutes and 7 days.");

        var existing = Load();
        var start = now ?? DateTimeOffset.UtcNow;
        if (existing is { Status: SessionStatus.Active } && existing.EndsAtUtc > start)
            throw new InvalidOperationException("An active strict session already exists.");

        var apps = appPaths.Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var domains = websiteDomains.Select(Policies.WebsiteDomainMatcher.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (apps.Length == 0) throw new ArgumentException("Select at least one allowed application.", nameof(appPaths));
        if (domains.Length == 0) throw new ArgumentException("Add at least one allowed website.", nameof(websiteDomains));

        var session = new FocusSession(Guid.NewGuid(), start, start + duration,
            apps, domains, IsStrict: true);
        PersistAtomically(session);
        return session;
    }

    public FocusSession? RefreshCompletion(DateTimeOffset? now = null)
    {
        var session = Load();
        if (session is null || session.Status != SessionStatus.Active ||
            session.EndsAtUtc > (now ?? DateTimeOffset.UtcNow)) return session;
        var completed = session with { Status = SessionStatus.Completed };
        PersistAtomically(completed);
        return completed;
    }

    private void PersistAtomically(FocusSession session)
    {
        var directory = Path.GetDirectoryName(_stateFile);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var temp = _stateFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(session, JsonOptions));
        File.Move(temp, _stateFile, overwrite: true);
    }
}
