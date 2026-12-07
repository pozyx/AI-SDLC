using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Components.Pages;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>
/// Page tests for what the Home page shows: the "N remaining" counter (#1; the bug lived in Home.razor,
/// not the service) and refusal of blank titles (#2). They render the real page over a real in-memory
/// database and click through it.
/// </summary>
public sealed class HomePageTests : IDisposable
{
    private readonly TestDb db = new();
    private readonly BunitContext ctx = new();
    private readonly TodoService service;

    public HomePageTests()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
        service = new TodoService(db, clock);
        ctx.Services.AddSingleton<ITodoService>(service);
        ctx.Services.AddSingleton<TimeProvider>(clock);
    }

    public void Dispose()
    {
        ctx.Dispose();
        db.Dispose();
    }

    private async Task<IRenderedComponent<Home>> RenderHomeAsync(params string[] titles)
    {
        foreach (var title in titles)
        {
            await service.AddAsync(title);
        }

        var page = ctx.Render<Home>();
        page.WaitForState(() => page.FindAll(".todo-list, .todo-empty").Count > 0);
        return page;
    }

    private static int Counter(IRenderedComponent<Home> page) =>
        int.Parse(page.Find(".todo-remaining").TextContent.Split(' ')[0]);

    private static Task TickAsync(IRenderedComponent<Home> page, int row, bool done) =>
        page.FindAll(".todo-list input[type=checkbox]")[row].ChangeAsync(done);

    private static Task DeleteAsync(IRenderedComponent<Home> page, int row) =>
        page.FindAll(".todo-delete")[row].ClickAsync(new());

    private static async Task AddAsync(IRenderedComponent<Home> page, string title)
    {
        await page.Find("input[aria-label='New task title']").ChangeAsync(title);
        await page.Find("form.todo-add").SubmitAsync(EventArgs.Empty);
    }

    // AC1: the reported bug.
    [Fact]
    public async Task Delete_TaskTickedThenDeleted_CounterShowsTwo()
    {
        var page = await RenderHomeAsync("A", "B", "C");

        await TickAsync(page, 0, true);
        await DeleteAsync(page, 0);

        Assert.Equal(2, Counter(page));
    }

    // AC2
    [Fact]
    public async Task Delete_OpenTask_CounterDropsByOne()
    {
        var page = await RenderHomeAsync("A", "B", "C");

        await DeleteAsync(page, 1);

        Assert.Equal(2, Counter(page));
    }

    // AC3, and never negative.
    [Fact]
    public async Task Delete_AllDoneTasksOneByOne_CounterStaysZero()
    {
        var page = await RenderHomeAsync("A", "B", "C");
        for (var row = 0; row < 3; row++)
        {
            await TickAsync(page, row, true);
        }

        for (var left = 3; left > 0; left--)
        {
            await DeleteAsync(page, 0);
            Assert.Equal(0, Counter(page));
        }
    }

    // AC4: after a mixed sequence, the counter equals the open tasks and what a reload shows.
    [Fact]
    public async Task Counter_AfterMixedSequence_MatchesOpenTasksAndReload()
    {
        var page = await RenderHomeAsync("A", "B");

        await AddAsync(page, "C");      // A B C, 3 open
        await TickAsync(page, 0, true); // A done
        await TickAsync(page, 1, true); // B done
        await TickAsync(page, 1, false); // B open again
        await DeleteAsync(page, 0);     // delete done A
        await AddAsync(page, "D");      // B C D open
        await TickAsync(page, 2, true); // D done
        await DeleteAsync(page, 2);     // delete done D

        var open = await service.CountRemainingAsync();
        var reloaded = await RenderHomeAsync();
        Assert.Equal(2, open);
        Assert.Equal(open, Counter(page));
        Assert.Equal(Counter(reloaded), Counter(page));
    }

    // Edge case: a failed change leaves the counter unchanged.
    [Fact]
    public async Task Add_InvalidTitle_CounterUnchanged()
    {
        var page = await RenderHomeAsync("A", "B");

        await AddAsync(page, "");

        Assert.NotNull(page.Find(".todo-error"));
        Assert.Equal(2, Counter(page));
    }

    private static Task SetDueDateAsync(IRenderedComponent<Home> page, string isoDate) =>
        page.Find("input[aria-label='Due date (optional)']").ChangeAsync(isoDate);

    // #2 AC1: a spaces-only title is refused with the error, no new row, counter unchanged.
    [Fact]
    public async Task Add_SpacesOnlyTitle_RefusedWithErrorAndCounterUnchanged()
    {
        var page = await RenderHomeAsync("A", "B");

        await AddAsync(page, "   ");

        Assert.Equal("Title is required.", page.Find(".todo-error").TextContent.Trim());
        Assert.Equal(2, page.FindAll(".todo-list li").Count);
        Assert.Equal(2, Counter(page));
        Assert.Equal(2, (await service.GetAllAsync()).Count);
    }

    // #2 AC3: a due date doesn't make a blank title acceptable.
    [Fact]
    public async Task Add_SpacesOnlyTitleWithDueDate_Refused()
    {
        var page = await RenderHomeAsync("A", "B");

        await SetDueDateAsync(page, "2026-07-01");
        await AddAsync(page, "   ");

        Assert.Equal("Title is required.", page.Find(".todo-error").TextContent.Trim());
        Assert.Equal(2, page.FindAll(".todo-list li").Count);
        Assert.Equal(2, Counter(page));
        Assert.Equal(2, (await service.GetAllAsync()).Count);
    }

    // #2 AC5: a valid title right after a refused blank one is added and the error disappears.
    [Fact]
    public async Task Add_ValidTitleAfterBlankRefused_AddedAndErrorCleared()
    {
        var page = await RenderHomeAsync("A");

        await AddAsync(page, "   ");
        Assert.Equal("Title is required.", page.Find(".todo-error").TextContent);

        await AddAsync(page, "B");

        Assert.Empty(page.FindAll(".todo-error"));
        Assert.Equal(["A", "B"], page.FindAll(".todo-list .todo-title").Select(t => t.TextContent));
        Assert.Equal(2, Counter(page));
    }
}
