using TodoApp.Services;

namespace TodoApp.Tests;

// #57: the wait until the next day is real time, so it must follow the clocks changing.
public class NextDayDstTests
{
    private static readonly TimeZoneInfo Prague = TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague");
    private static readonly TimeZoneInfo Havana = TimeZoneInfo.FindSystemTimeZoneById("America/Havana");

    private sealed class ZoneClock(DateTimeOffset now, TimeZoneInfo zone) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();

        public override TimeZoneInfo LocalTimeZone => zone;
    }

    private static TimeSpan WaitAt(TimeZoneInfo zone, string local, bool secondPass = false)
    {
        var time = DateTime.Parse(local, System.Globalization.CultureInfo.InvariantCulture);
        var offsets = zone.IsAmbiguousTime(time) ? zone.GetAmbiguousTimeOffsets(time).Order().ToArray() : [zone.GetUtcOffset(time)];
        // Earlier instant = larger offset = first pass.
        var offset = secondPass ? offsets.First() : offsets.Last();
        var clock = new ZoneClock(new DateTimeOffset(time, offset), zone);
        var service = new TodoService(null!, clock, new TodoChanges());
        return service.TimeUntilNextDay();
    }

    // AC1, AC2, AC4, AC5
    [Theory]
    [InlineData("Europe/Prague", "2026-03-28 12:00", 12 * 60)]
    [InlineData("Europe/Prague", "2026-03-28 23:30", 30)]
    [InlineData("Europe/Prague", "2026-03-29 00:30", 22 * 60 + 30)]
    [InlineData("Europe/Prague", "2026-10-25 00:30", 24 * 60 + 30)]
    [InlineData("Europe/Prague", "2026-10-25 12:00", 12 * 60)]
    [InlineData("America/Havana", "2026-03-07 23:30", 30)]
    [InlineData("America/Havana", "2026-10-31 23:30", 30)]
    [InlineData("America/Havana", "2026-11-01 00:30", 24 * 60 + 30)]
    public void TimeUntilNextDay_FollowsTheClocksChanging(string zoneId, string local, int expectedMinutes)
    {
        var delay = WaitAt(TimeZoneInfo.FindSystemTimeZoneById(zoneId), local);

        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), delay);
    }

    // AC3: 02:30 happens twice on the night the clocks go back.
    [Theory]
    [InlineData(false, 22 * 60 + 30)]
    [InlineData(true, 21 * 60 + 30)]
    public void TimeUntilNextDay_InTheRepeatedHour(bool secondPass, int expectedMinutes)
    {
        var delay = WaitAt(Prague, "2026-10-25 02:30", secondPass);

        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), delay);
    }
}
