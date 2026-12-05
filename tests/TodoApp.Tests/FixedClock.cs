namespace TodoApp.Tests;

/// <summary>
/// A clock that always returns the same moment, in UTC both as "UTC" and "local",
/// so date tests don't depend on when or where they run.
/// </summary>
public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
