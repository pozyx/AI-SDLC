using AngleSharp.Dom;
using Bunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Components.Pages;
using TodoApp.Models;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>Page tests for task priority and sorting by priority (#7), over a real in-memory database.</summary>
public sealed class PriorityPageTests : IDisposable
{
    private readonly TestDb db = new();
    private readonly BunitContext ctx = new();
    private readonly TodoService service;

    public PriorityPageTests()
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

    // Test data goes in through the service, except the priority, which is written straight to the
    // database so that these tests depend only on what the page does with it.
    private async Task SeedAsync(string title, TodoPriority priority = TodoPriority.Normal, string? tags = null, bool done = false)
    {
        var item = await service.AddAsync(title, null, tags);
        if (priority != TodoPriority.Normal)
        {
            await using var context = db.CreateDbContext();
            await context.Todos.Where(t => t.Id == item.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.Priority, priority));
        }

        if (done)
        {
            await service.SetCompletedAsync(item.Id, true);
        }
    }

    private IRenderedComponent<Home> RenderHome()
    {
        var page = ctx.Render<Home>();
        page.WaitForState(() => page.FindAll(".todo-list, .todo-empty").Count > 0);
        return page;
    }

    private static List<string> Titles(IRenderedComponent<Home> page) =>
        page.FindAll(".todo-list .todo-title").Select(e => e.TextContent.Trim()).ToList();

    private static IElement Row(IRenderedComponent<Home> page, string title) =>
        page.FindAll(".todo-list li").Single(li => li.QuerySelector(".todo-title")!.TextContent.Trim() == title);

    private static IElement PrioritySelect(IRenderedComponent<Home> page, string title) =>
        Row(page, title).QuerySelector("select.todo-priority")!;

    private static string PriorityOf(IRenderedComponent<Home> page, string title) =>
        PrioritySelect(page, title).GetAttribute("value")!;

    private static IElement FormSelect(IRenderedComponent<Home> page) =>
        page.Find("select[aria-label='Priority']");

    private static IElement SortButton(IRenderedComponent<Home> page) => page.Find("button.todo-sort");

    private static bool SortActive(IRenderedComponent<Home> page) =>
        SortButton(page).GetAttribute("aria-pressed") == "true";

    private static Task ToggleSortAsync(IRenderedComponent<Home> page) => SortButton(page).ClickAsync(new());

    private static Task ChangePriorityAsync(IRenderedComponent<Home> page, string title, string value) =>
        PrioritySelect(page, title).ChangeAsync(value);

    private static Task TickAsync(IRenderedComponent<Home> page, string title, bool done) =>
        Row(page, title).QuerySelector("input[type=checkbox]")!.ChangeAsync(done);

    private static async Task AddAsync(IRenderedComponent<Home> page, string title, string? priority = null, string? tags = null)
    {
        await page.Find("input[aria-label='New task title']").ChangeAsync(title);
        if (tags is not null)
        {
            await page.Find("input[aria-label='Tags (optional, comma-separated)']").ChangeAsync(tags);
        }

        if (priority is not null)
        {
            await FormSelect(page).ChangeAsync(priority);
        }

        await page.Find("form.todo-add").SubmitAsync(EventArgs.Empty);
    }

    private static int Counter(IRenderedComponent<Home> page) =>
        int.Parse(page.Find(".todo-remaining").TextContent.Split(' ')[0]);

    private async Task SeedMilkRentPhotosAsync()
    {
        await SeedAsync("Milk");
        await SeedAsync("Rent", TodoPriority.High);
        await SeedAsync("Photos", TodoPriority.Low);
    }

    // AC1
    [Fact]
    public async Task AddTask_PriorityUntouched_ShowsNormalAfterReload()
    {
        var page = RenderHome();

        await AddAsync(page, "Buy milk");

        Assert.Equal("Normal", PriorityOf(page, "Buy milk"));
        Assert.Equal("Normal", PriorityOf(RenderHome(), "Buy milk"));
    }

    // AC2
    [Fact]
    public async Task AddTask_High_ShowsHighAfterReloadAndFormResets()
    {
        var page = RenderHome();

        await AddAsync(page, "Pay rent", "High");

        Assert.Equal("High", PriorityOf(page, "Pay rent"));
        Assert.Equal("Normal", FormSelect(page).GetAttribute("value"));
        Assert.Equal("High", PriorityOf(RenderHome(), "Pay rent"));
    }

    // AC3
    [Fact]
    public async Task ChangePriority_InRow_ShowsLowAfterReload()
    {
        await SeedAsync("Sort photos");
        var page = RenderHome();

        await ChangePriorityAsync(page, "Sort photos", "Low");

        Assert.Equal("Low", PriorityOf(page, "Sort photos"));
        Assert.Equal("Low", PriorityOf(RenderHome(), "Sort photos"));
    }

    // AC4
    [Fact]
    public async Task AddTask_BlankTitle_ShowsErrorAndKeepsChosenPriority()
    {
        var page = RenderHome();

        await AddAsync(page, "   ", "High");

        Assert.Equal("Title is required.", page.Find(".todo-error").TextContent.Trim());
        Assert.Empty(page.FindAll(".todo-list li"));
        Assert.Equal("High", FormSelect(page).GetAttribute("value"));
    }

    // Edge case: refused add for a too-long tag keeps the chosen priority
    [Fact]
    public async Task AddTask_TagTooLong_KeepsChosenPriority()
    {
        var page = RenderHome();

        await AddAsync(page, "Task", "High", new string('a', 31));

        Assert.False(string.IsNullOrWhiteSpace(page.Find(".todo-error").TextContent));
        Assert.Equal("High", FormSelect(page).GetAttribute("value"));
    }

    // AC5: the options are Low, Normal, High in that order; only the unfinished high one is highlighted
    [Fact]
    public async Task Rows_MixedPriorities_OnlyUnfinishedHighHighlighted()
    {
        await SeedAsync("High open", TodoPriority.High);
        await SeedAsync("Normal open");
        await SeedAsync("Low open", TodoPriority.Low);
        await SeedAsync("High done", TodoPriority.High, done: true);

        var page = RenderHome();

        Assert.Equal("High", PriorityOf(page, "High open"));
        Assert.Equal("Normal", PriorityOf(page, "Normal open"));
        Assert.Equal("Low", PriorityOf(page, "Low open"));
        Assert.Equal("High", PriorityOf(page, "High done"));
        Assert.True(PrioritySelect(page, "High open").ClassList.Contains("high"));
        Assert.False(PrioritySelect(page, "Normal open").ClassList.Contains("high"));
        Assert.False(PrioritySelect(page, "Low open").ClassList.Contains("high"));
        Assert.False(PrioritySelect(page, "High done").ClassList.Contains("high"));
        Assert.Equal(["Low", "Normal", "High"],
            PrioritySelect(page, "High open").QuerySelectorAll("option").Select(o => o.TextContent.Trim()).ToList());
    }

    // AC6
    [Fact]
    public async Task Open_MixedPriorities_ShowsTodaysOrder()
    {
        await SeedAsync("Photos", TodoPriority.Low);
        await SeedAsync("Milk");
        await SeedAsync("Rent", TodoPriority.High);

        var page = RenderHome();

        Assert.Equal(["Photos", "Milk", "Rent"], Titles(page));
        Assert.False(SortActive(page));
    }

    // AC7
    [Fact]
    public async Task SortButton_Clicked_ShowsPriorityOrderAndIsActive()
    {
        await SeedAsync("Photos", TodoPriority.Low);
        await SeedAsync("Milk");
        await SeedAsync("Rent", TodoPriority.High);
        var page = RenderHome();

        await ToggleSortAsync(page);

        Assert.Equal(["Rent", "Milk", "Photos"], Titles(page));
        Assert.True(SortActive(page));
        Assert.Equal("Sort by priority", SortButton(page).TextContent.Trim());
    }

    // AC8
    [Fact]
    public async Task SortButton_ClickedTwice_ShowsTodaysOrderAndIsInactive()
    {
        await SeedAsync("Photos", TodoPriority.Low);
        await SeedAsync("Milk");
        await SeedAsync("Rent", TodoPriority.High);
        var page = RenderHome();

        await ToggleSortAsync(page);
        await ToggleSortAsync(page);

        Assert.Equal(["Photos", "Milk", "Rent"], Titles(page));
        Assert.False(SortActive(page));
    }

    // AC11
    [Fact]
    public async Task Reload_WhileSorted_ShowsTodaysOrder()
    {
        await SeedAsync("Photos", TodoPriority.Low);
        await SeedAsync("Rent", TodoPriority.High);
        var page = RenderHome();
        await ToggleSortAsync(page);

        var reloaded = RenderHome();

        Assert.Equal(["Photos", "Rent"], Titles(reloaded));
        Assert.False(SortActive(reloaded));
    }

    // AC12
    [Fact]
    public async Task AddTask_WhileSorted_AppearsInItsPlace()
    {
        await SeedMilkRentPhotosAsync();
        var page = RenderHome();
        await ToggleSortAsync(page);

        await AddAsync(page, "Tax", "High");

        Assert.Equal(["Rent", "Tax", "Milk", "Photos"], Titles(page));
    }

    // AC13
    [Fact]
    public async Task Tick_WhileSorted_MovesBelowUnfinished()
    {
        await SeedMilkRentPhotosAsync();
        var page = RenderHome();
        await ToggleSortAsync(page);

        await TickAsync(page, "Rent", true);

        Assert.Equal(["Milk", "Photos", "Rent"], Titles(page));
    }

    // AC14
    [Fact]
    public async Task Untick_WhileSorted_MovesBackUp()
    {
        await SeedMilkRentPhotosAsync();
        var page = RenderHome();
        await ToggleSortAsync(page);
        await TickAsync(page, "Rent", true);

        await TickAsync(page, "Rent", false);

        Assert.Equal(["Rent", "Milk", "Photos"], Titles(page));
    }

    // AC15
    [Fact]
    public async Task ChangePriority_WhileSorted_MovesRow()
    {
        await SeedMilkRentPhotosAsync();
        var page = RenderHome();
        await ToggleSortAsync(page);

        await ChangePriorityAsync(page, "Photos", "High");

        Assert.Equal(["Rent", "Photos", "Milk"], Titles(page));
        Assert.Equal("High", PriorityOf(page, "Photos"));
        Assert.Equal("Normal", PriorityOf(page, "Milk"));
    }

    // Edge case: a finished task's priority change moves it only among the finished tasks
    [Fact]
    public async Task ChangePriority_FinishedWhileSorted_MovesOnlyAmongFinished()
    {
        await SeedAsync("Milk");
        await SeedAsync("Old low", TodoPriority.Low, done: true);
        await SeedAsync("Old high", TodoPriority.High, done: true);
        var page = RenderHome();
        await ToggleSortAsync(page);
        Assert.Equal(["Milk", "Old high", "Old low"], Titles(page));

        await ChangePriorityAsync(page, "Old low", "High");

        Assert.Equal(["Milk", "Old low", "Old high"], Titles(page));
    }

    // AC16
    [Fact]
    public async Task TagAndDueDate_WhileSorted_KeepOrderAndShowOverdue()
    {
        await SeedMilkRentPhotosAsync();
        var page = RenderHome();
        await ToggleSortAsync(page);

        await Row(page, "Photos").QuerySelector("input.todo-tag-add")!.ChangeAsync("home");
        await Row(page, "Photos").QuerySelector("form.todo-tag-form")!.SubmitAsync(EventArgs.Empty);
        await Row(page, "Photos").QuerySelector("input.todo-due")!.ChangeAsync("2026-06-14");

        Assert.Equal(["Rent", "Milk", "Photos"], Titles(page));
        Assert.NotNull(Row(page, "Photos").QuerySelector(".todo-overdue"));
    }

    // Edge case: removing a tag while sorted keeps the order
    [Fact]
    public async Task RemoveTag_WhileSorted_KeepsOrder()
    {
        await SeedAsync("Milk", TodoPriority.Normal, "home");
        await SeedAsync("Rent", TodoPriority.High);
        await SeedAsync("Photos", TodoPriority.Low, "home");
        var page = RenderHome();
        await ToggleSortAsync(page);

        await page.Find("button[aria-label='Remove tag home from Photos']").ClickAsync(new());

        Assert.Equal(["Rent", "Milk", "Photos"], Titles(page));
    }

    // AC17
    [Fact]
    public async Task Sort_WithSearch_OrdersMatchesAndKeepsSearch()
    {
        await SeedAsync("Buy milk", TodoPriority.Low);
        await SeedAsync("Call mum", TodoPriority.High);
        await SeedAsync("Buy bread", TodoPriority.High);
        var page = RenderHome();

        await page.Find("input[aria-label='Search tasks']").InputAsync("buy");
        await ToggleSortAsync(page);
        Assert.Equal(["Buy bread", "Buy milk"], Titles(page));

        await ToggleSortAsync(page);
        Assert.Equal(["Buy milk", "Buy bread"], Titles(page));
        Assert.Equal("buy", page.Find("input[aria-label='Search tasks']").GetAttribute("value"));
    }

    // AC18
    [Fact]
    public async Task Sort_WithTagFilter_OrdersMatchesAndStaysOnAfterShowAll()
    {
        await SeedAsync("Paint", TodoPriority.Low, "home");
        await SeedAsync("Report", TodoPriority.High, "work");
        await SeedAsync("Roof", TodoPriority.High, "home");
        var page = RenderHome();

        await page.FindAll(".todo-filter button").Single(b => b.TextContent.Trim() == "home").ClickAsync(new());
        await ToggleSortAsync(page);
        Assert.Equal(["Roof", "Paint"], Titles(page));

        await page.Find(".todo-filter-all").ClickAsync(new());
        Assert.Equal(["Report", "Roof", "Paint"], Titles(page));
        Assert.True(SortActive(page));
    }

    // Edge case: an add that clears the tag filter leaves the order as it is
    [Fact]
    public async Task AddTask_ClearsTagFilter_KeepsPriorityOrder()
    {
        await SeedAsync("Milk", TodoPriority.Normal, "home");
        await SeedAsync("Rent", TodoPriority.High, "home");
        await SeedAsync("Photos", TodoPriority.Low, "work");
        var page = RenderHome();
        await page.FindAll(".todo-filter button").Single(b => b.TextContent.Trim() == "home").ClickAsync(new());
        await ToggleSortAsync(page);

        await AddAsync(page, "Tax");

        Assert.True(SortActive(page));
        Assert.Equal(["Rent", "Milk", "Tax", "Photos"], Titles(page));
    }

    // AC19
    [Fact]
    public async Task SortAndChangePriority_CounterUnchanged()
    {
        await SeedAsync("A");
        await SeedAsync("B", TodoPriority.Low);
        await SeedAsync("C", TodoPriority.High);
        await SeedAsync("D", TodoPriority.Normal, done: true);
        var page = RenderHome();
        Assert.Equal(3, Counter(page));

        await ToggleSortAsync(page);
        Assert.Equal(3, Counter(page));

        await ChangePriorityAsync(page, "B", "High");
        Assert.Equal(3, Counter(page));
    }

    // Edge case: no tasks, or no match: same messages, the button shows and works
    [Fact]
    public async Task SortButton_EmptyOrNoMatch_ShowsSameMessageAndWorks()
    {
        var empty = RenderHome();
        var emptyMessage = empty.Find(".todo-empty").TextContent;
        await ToggleSortAsync(empty);
        Assert.True(SortActive(empty));
        Assert.Equal(emptyMessage, empty.Find(".todo-empty").TextContent);

        await SeedAsync("Milk");
        var page = RenderHome();
        await page.Find("input[aria-label='Search tasks']").InputAsync("zzz");
        var noMatchMessage = page.Find(".todo-no-match").TextContent;
        await ToggleSortAsync(page);
        Assert.True(SortActive(page));
        Assert.Equal(noMatchMessage, page.Find(".todo-no-match").TextContent);
    }

    // AC20
    [Fact]
    public async Task ChangeAndTick_InTodaysOrder_NoRowMoves()
    {
        await SeedAsync("Milk");
        await SeedAsync("Rent");
        await SeedAsync("Photos");
        var page = RenderHome();

        await ChangePriorityAsync(page, "Photos", "High");
        await TickAsync(page, "Milk", true);

        Assert.Equal(["Milk", "Rent", "Photos"], Titles(page));
    }

    // #18: a row keeps its element when the row above it is deleted (needs @key on the rows)
    [Fact]
    public async Task DeleteTask_RowAbove_KeepsRowElement()
    {
        await SeedAsync("A");
        await SeedAsync("B");
        await SeedAsync("C");
        var page = RenderHome();
        var rowB = Row(page, "B");

        await page.Find("button[aria-label='Delete A']").ClickAsync(new());

        Assert.Same(rowB, Row(page, "B"));
    }
}
