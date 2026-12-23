namespace TodoApp.Tests;

/// <summary>
/// A clock in a real time zone that only moves when a test calls <see cref="Advance"/>. Its timers fire then, in
/// order, each at the moment it is due, so a page's timer can be tested without waiting. One-shot timers only.
/// </summary>
public sealed class ManualClock(DateTimeOffset start, TimeZoneInfo zone) : TimeProvider
{
    private readonly object gate = new();
    private readonly List<ManualTimer> pending = [];
    private DateTimeOffset now = start.ToUniversalTime();

    public override DateTimeOffset GetUtcNow()
    {
        lock (gate) return now;
    }

    public override TimeZoneInfo LocalTimeZone => zone;

    public int PendingTimers
    {
        get { lock (gate) return pending.Count; }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>Moves real time on by <paramref name="by"/>, firing every timer that falls due on the way.</summary>
    public void Advance(TimeSpan by)
    {
        DateTimeOffset end;
        lock (gate) end = now + by;
        while (true)
        {
            ManualTimer? next;
            lock (gate)
            {
                next = pending.Where(t => t.Due <= end).MinBy(t => t.Due);
                if (next is null)
                {
                    now = end;
                    return;
                }

                now = next.Due;
                pending.Remove(next);
            }

            // Outside the lock: the callback may read the clock or create the next timer.
            next.Fire();
        }
    }

    private sealed class ManualTimer(ManualClock clock, TimerCallback callback, object? state) : ITimer
    {
        public DateTimeOffset Due { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            if (period != Timeout.InfiniteTimeSpan && period != TimeSpan.Zero)
            {
                throw new NotSupportedException("ManualClock only has one-shot timers.");
            }

            lock (clock.gate)
            {
                clock.pending.Remove(this);
                if (dueTime != Timeout.InfiniteTimeSpan)
                {
                    Due = clock.now + dueTime;
                    clock.pending.Add(this);
                }
            }

            return true;
        }

        public void Fire() => callback(state);

        public void Dispose()
        {
            lock (clock.gate) clock.pending.Remove(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
