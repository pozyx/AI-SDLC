using TodoApp.Services;

namespace TodoApp.Tests;

// #57: the wait until the next day is real time, so it must follow the clocks changing.
public class NextDayDstTests
{
    private static readonly TimeZoneInfo Prague = TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague");
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");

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
    [InlineData("Asia/Beirut", "2026-03-28 23:30", 30)]
    [InlineData("Asia/Beirut", "2026-03-29 12:00", 12 * 60)]
    public void TimeUntilNextDay_FollowsTheClocksChanging(string zoneId, string local, int expectedMinutes)
    {
        var delay = WaitAt(TimeZoneInfo.FindSystemTimeZoneById(zoneId), local);

        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), delay);
    }

    // AC5: Beirut's clocks go back at midnight (00:00 → 23:00), so 23:30 on Saturday happens twice, and Sunday starts
    // after the second time.
    [Theory]
    [InlineData(false, 90)]
    [InlineData(true, 30)]
    public void TimeUntilNextDay_WhereTheClocksGoBackAtMidnight(bool secondPass, int expectedMinutes)
    {
        var delay = WaitAt(Beirut, "2026-10-24 23:30", secondPass);

        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), delay);
    }

    // AC8: in the Azores the clocks go back at 01:00 → 00:00 (2026-10-25), so 00:00 happens twice. The new day starts at
    // the first one; the second would be an hour late.
    [Theory]
    [InlineData("2026-10-24 12:00", 12 * 60)]
    [InlineData("2026-10-24 23:30", 30)]
    public void TimeUntilNextDay_MidnightHappensTwice_WaitsForTheFirst(string local, int expectedMinutes)
    {
        var delay = WaitAt(TimeZoneInfo.FindSystemTimeZoneById("Atlantic/Azores"), local);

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
