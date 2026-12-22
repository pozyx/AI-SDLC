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
        service = new TodoService(db, clock, new TodoChanges());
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

    private static Task SearchAsync(IRenderedComponent<Home> page, string text) =>
        page.Find("input[aria-label='Search tasks']").InputAsync(text);

    private static string[] Titles(IRenderedComponent<Home> page) =>
        page.FindAll(".todo-list li .todo-title").Select(e => e.TextContent.Trim()).ToArray();

    // AC1
    [Fact]
    public async Task Home_Search_ShowsOnlyMatchingRows()
    {
        var page = await RenderHomeAsync("Buy milk", "Call mum", "Pay bills");

        await SearchAsync(page, "il");

        Assert.Equal(new[] { "Buy milk", "Pay bills" }, Titles(page));
    }

    // AC6
    [Fact]
    public async Task Home_ClearSearch_ShowsAllRows()
    {
        var page = await RenderHomeAsync("Buy milk", "Call mum", "Pay bills");
        await SearchAsync(page, "il");

        await SearchAsync(page, "");

        Assert.Equal(3, Titles(page).Length);
    }

    // AC8
    [Fact]
    public async Task Home_SearchWithNoMatch_ShowsNoMatchMessage()
    {
        var page = await RenderHomeAsync("Buy milk", "Call mum");

        await SearchAsync(page, "xyz");

        Assert.Equal("No tasks match \"xyz\".", page.Find(".todo-no-match").TextContent.Trim());
        Assert.Empty(page.FindAll(".todo-list li"));
    }

    // AC9
    [Fact]
    public async Task Home_NoTasksWithSearch_ShowsNothingToDo()
    {
        var page = await RenderHomeAsync();

        await SearchAsync(page, "anything");

        Assert.Equal("Nothing to do. Add a task above.", page.Find(".todo-empty").TextContent.Trim());
        Assert.Empty(page.FindAll(".todo-no-match"));
    }

    // AC10
    [Fact]
    public async Task Home_Search_ShowsDoneAndOpenTasks()
    {
        var page = await RenderHomeAsync("Buy milk", "Buy bread");
        await TickAsync(page, 0, true);

        await SearchAsync(page, "buy");

        Assert.Equal(new[] { "Buy milk", "Buy bread" }, Titles(page));
    }

    // AC11
    [Fact]
    public async Task Home_Search_CounterCountsAllOpenTasks()
    {
        var page = await RenderHomeAsync("Buy milk", "Call mum", "Pay bills");

        await SearchAsync(page, "milk");

        Assert.Single(Titles(page));
        Assert.Equal(3, Counter(page));
    }

    // AC12
    [Fact]
    public async Task Home_AddWhileSearching_ShowsOnlyIfMatches()
    {
        var page = await RenderHomeAsync("Buy milk");
        await SearchAsync(page, "milk");

        await AddAsync(page, "Oat milk");
        Assert.Equal(new[] { "Buy milk", "Oat milk" }, Titles(page));

        await AddAsync(page, "Call mum");
        Assert.Equal(new[] { "Buy milk", "Oat milk" }, Titles(page));
        Assert.Equal(3, (await service.GetAllAsync()).Count);

        await SearchAsync(page, "");
        Assert.Equal(new[] { "Buy milk", "Oat milk", "Call mum" }, Titles(page));
    }

    // AC13
    [Fact]
    public async Task Home_TickRedateDeleteWhileSearching_KeepsSearch()
    {
        var page = await RenderHomeAsync("Buy milk", "Call mum", "Oat milk");
        await SearchAsync(page, "milk");

        await TickAsync(page, 0, true);
        Assert.Equal(new[] { "Buy milk", "Oat milk" }, Titles(page));
        Assert.Equal("milk", page.Find("input[aria-label='Search tasks']").GetAttribute("value"));
        Assert.True((await service.GetAllAsync()).Single(t => t.Title == "Buy milk").IsCompleted);

        await page.FindAll("input.todo-due")[1].ChangeAsync("2026-07-01");
        Assert.Equal(new[] { "Buy milk", "Oat milk" }, Titles(page));
        Assert.Equal(new DateTime(2026, 7, 1), (await service.GetAllAsync()).Single(t => t.Title == "Oat milk").DueDate);

        await DeleteAsync(page, 0);
        Assert.Equal(new[] { "Oat milk" }, Titles(page));
        Assert.Equal("milk", page.Find("input[aria-label='Search tasks']").GetAttribute("value"));
        Assert.DoesNotContain(await service.GetAllAsync(), t => t.Title == "Buy milk");
        Assert.Equal(2, (await service.GetAllAsync()).Count);
    }

    // AC14: searching changes nothing
    [Fact]
    public async Task Home_Search_DoesNotChangeTasks()
    {
        var page = await RenderHomeAsync("Buy milk", "Call mum");
        var before = (await service.GetAllAsync()).Select(t => (t.Id, t.Title, t.IsCompleted, t.DueDate)).ToList();

        await SearchAsync(page, "milk");
        await SearchAsync(page, "xyz");

        var after = (await service.GetAllAsync()).Select(t => (t.Id, t.Title, t.IsCompleted, t.DueDate)).ToList();
        Assert.Equal(before, after);
    }

    // AC14: a fresh render (reload) starts with an empty search
    [Fact]
    public async Task Home_FreshRender_SearchIsEmpty()
    {
        var page = await RenderHomeAsync("Buy milk", "Call mum");
        await SearchAsync(page, "milk");

        var reloaded = ctx.Render<Home>();
        reloaded.WaitForState(() => reloaded.FindAll(".todo-list, .todo-empty").Count > 0);

        Assert.Equal("", reloaded.Find("input[aria-label='Search tasks']").GetAttribute("value") ?? "");
        Assert.Equal(2, Titles(reloaded).Length);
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
