namespace Barrier.Windows.Core.Models;

public enum SessionStatus { Active, Completed }

public sealed record FocusSession(
    Guid Id,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset EndsAtUtc,
    IReadOnlyList<string> AllowedApplicationPaths,
    IReadOnlyList<string> AllowedWebsiteDomains,
    bool IsStrict,
    SessionStatus Status = SessionStatus.Active)
{
    public TimeSpan RemainingAt(DateTimeOffset now) =>
        EndsAtUtc > now ? EndsAtUtc - now : TimeSpan.Zero;

    public bool IsActiveAt(DateTimeOffset now) =>
        Status == SessionStatus.Active && now < EndsAtUtc;
}
