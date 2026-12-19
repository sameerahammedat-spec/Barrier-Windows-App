using Barrier.Windows.Core.Models;
using System.Text.Json;

namespace Barrier.Windows.Core.Services;

public sealed class SessionCoordinator
{
    private const int CurrentSchemaVersion = 1;
    private readonly string _stateFile;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private sealed record PersistedSessionState(int SchemaVersion, FocusSession Session);

    public SessionCoordinator(string stateFile) => _stateFile = stateFile;

    public FocusSession? Load()
    {
        if (!File.Exists(_stateFile)) return null;

        try
        {
            var json = File.ReadAllText(_stateFile);
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            // Version 1 uses an envelope. Files written by the foundation release
            // contained FocusSession directly; migrate those files on first read.
            if (root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("SchemaVersion", out _))
            {
                var state = JsonSerializer.Deserialize<PersistedSessionState>(json, JsonOptions)
                    ?? throw new InvalidDataException("Barrier session state is empty.");
                if (state.SchemaVersion != CurrentSchemaVersion)
                    throw new InvalidDataException(
                        $"Barrier session data uses unsupported schema version {state.SchemaVersion}. Update or recover Barrier.");
                ValidateSession(state.Session);
                return state.Session;
            }

            var legacySession = JsonSerializer.Deserialize<FocusSession>(json, JsonOptions)
                ?? throw new InvalidDataException("Barrier session state is empty.");
            ValidateSession(legacySession);
            PersistAtomically(legacySession);
            return legacySession;
        }
        catch (JsonException)
        {
            throw new InvalidDataException(
                "Barrier session state is unreadable. Recovery is required; it was not silently discarded.");
        }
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

    private static void ValidateSession(FocusSession? session)
    {
        if (session is null ||
            session.Id == Guid.Empty ||
            session.EndsAtUtc <= session.StartedAtUtc ||
            session.AllowedApplicationPaths is null ||
            session.AllowedWebsiteDomains is null ||
            !Enum.IsDefined(session.Status))
        {
            throw new InvalidDataException(
                "Barrier session state failed validation. Recovery is required; the saved state was not discarded.");
        }
    }

    private void PersistAtomically(FocusSession session)
    {
        var directory = Path.GetDirectoryName(_stateFile);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var temp = _stateFile + ".tmp";
        var state = new PersistedSessionState(CurrentSchemaVersion, session);
        File.WriteAllText(temp, JsonSerializer.Serialize(state, JsonOptions));
        File.Move(temp, _stateFile, overwrite: true);
    }
}
