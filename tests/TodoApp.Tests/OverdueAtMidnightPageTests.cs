using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Components.Pages;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>
/// #57 AC7: a page left open marks a task overdue by itself when the new day starts, also on a night the clocks change.
/// The clock only moves when the test moves it, and the page's timer fires when its time is reached.
/// </summary>
public sealed class OverdueAtMidnightPageTests : IDisposable
{
    private static readonly TimeZoneInfo Prague = TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague");

    private readonly TestDb db = new();
    private readonly BunitContext ctx = new();
    private readonly ManualClock clock;
    private readonly TodoService service;

    public OverdueAtMidnightPageTests()
    {
        // Sunday 2026-03-29 00:30 in Prague (+01:00). The clocks go forward at 02:00, so this day has 23 hours and
        // Monday starts 22 h 30 min of real time later.
        clock = new ManualClock(new DateTimeOffset(2026, 3, 29, 0, 30, 0, TimeSpan.FromHours(1)), Prague);
        service = new TodoService(db, clock, new TodoChanges());
        ctx.Services.AddSingleton<ITodoService>(service);
        ctx.Services.AddSingleton<TimeProvider>(clock);
    }

    public void Dispose()
    {
        ctx.Dispose();
        db.Dispose();
    }

    [Fact]
    public async Task OpenPage_NewDayStartsOnTheNightTheClocksGoForward_MarksTaskOverdue()
    {
        await service.AddAsync("Pay rent", new DateTime(2026, 3, 29));
        var page = ctx.Render<Home>();
        page.WaitForState(() => page.FindAll(".todo-list").Count > 0 && clock.PendingTimers > 0);
        Assert.Empty(page.FindAll(".todo-overdue"));

        clock.Advance(TimeSpan.FromHours(22) + TimeSpan.FromMinutes(30));

        Assert.Equal(new DateTime(2026, 3, 30), clock.GetLocalNow().DateTime);
        page.WaitForAssertion(() => Assert.Single(page.FindAll(".todo-overdue")));
    }
}
