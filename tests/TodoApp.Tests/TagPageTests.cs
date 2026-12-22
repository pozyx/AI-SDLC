using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Components.Pages;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>Page tests for tags and the tag filter (#4), over a real in-memory database.</summary>
public sealed class TagPageTests : IDisposable
{
    private readonly TestDb db = new();
    private readonly BunitContext ctx = new();
    private readonly TodoService service;

    public TagPageTests()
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

    private IRenderedComponent<Home> RenderHome()
    {
        var page = ctx.Render<Home>();
        page.WaitForState(() => page.FindAll(".todo-list, .todo-empty").Count > 0);
        return page;
    }

    private static List<string> Titles(IRenderedComponent<Home> page) =>
        page.FindAll(".todo-list .todo-title").Select(e => e.TextContent.Trim()).ToList();

    private static List<string> FilterButtons(IRenderedComponent<Home> page) =>
        page.FindAll(".todo-filter button").Select(b => b.TextContent.Trim()).Where(t => t != "Show all").ToList();

    private static IElement FilterButton(IRenderedComponent<Home> page, string text) =>
        page.FindAll(".todo-filter button").Single(b => b.TextContent.Trim() == text);

    private static IElement Row(IRenderedComponent<Home> page, string title) =>
        page.FindAll(".todo-list li").Single(li => li.QuerySelector(".todo-title")!.TextContent.Trim() == title);

    private static Task ChooseAsync(IRenderedComponent<Home> page, string tag) =>
        FilterButton(page, tag).ClickAsync(new());

    private static Task RemoveTagAsync(IRenderedComponent<Home> page, string title, string tag) =>
        page.Find($"button[aria-label='Remove tag {tag} from {title}']").ClickAsync(new());

    private static async Task AddAsync(IRenderedComponent<Home> page, string title, string? tags = null)
    {
        await page.Find("input[aria-label='New task title']").ChangeAsync(title);
        if (tags is not null)
        {
            await page.Find("input[aria-label='Tags (optional, comma-separated)']").ChangeAsync(tags);
        }

        await page.Find("form.todo-add").SubmitAsync(EventArgs.Empty);
    }

    private static int Counter(IRenderedComponent<Home> page) =>
        int.Parse(page.Find(".todo-remaining").TextContent.Split(' ')[0]);

    // AC2: chips on the row, sorted
    [Fact]
    public async Task AddTask_WithTags_ShowsChipsSorted()
    {
        var page = RenderHome();

        await AddAsync(page, "Task", "home, garden");

        var chips = Row(page, "Task").QuerySelectorAll(".todo-tag")
            .Select(c => c.TextContent.Replace("✕", "").Trim()).ToList();
        Assert.Equal(["garden", "home"], chips);
    }

    // AC5
    [Fact]
    public async Task AddTask_TagTooLong_ShowsError()
    {
        await service.AddAsync("Existing");
        var page = RenderHome();

        await AddAsync(page, "Task", new string('a', 31));

        Assert.False(string.IsNullOrWhiteSpace(page.Find(".todo-error").TextContent));
        Assert.Equal(["Existing"], Titles(page));
    }

    // AC6: tag added in a row shows on the row and after a reload
    [Fact]
    public async Task AddTagInRow_OnEnter_ShowsChipAndPersists()
    {
        await service.AddAsync("Task");
        var page = RenderHome();

        await Row(page, "Task").QuerySelector("input.todo-tag-add")!.ChangeAsync("Home");
        // Enter in the box submits its own form. Find it again: the change re-rendered the page.
        await Row(page, "Task").QuerySelector("form.todo-tag-form")!.SubmitAsync(EventArgs.Empty);

        Assert.Single(Row(page, "Task").QuerySelectorAll(".todo-tag"));
        var reloaded = RenderHome();
        Assert.Equal("home", Row(reloaded, "Task").QuerySelector(".todo-tag")!.TextContent.Replace("✕", "").Trim());
    }

    // AC8: removing one tag keeps the others, after a reload too, and the filter bar keeps tags still in use
    [Fact]
    public async Task RemoveTag_OneOfTwo_KeepsOtherAndFilterEntry()
    {
        await service.AddAsync("First", null, "garden, home");
        await service.AddAsync("Second", null, "home");
        var page = RenderHome();

        await RemoveTagAsync(page, "First", "home");

        Assert.Equal(["garden"], ChipsOf(page, "First"));
        var reloaded = RenderHome();
        Assert.Equal(["garden"], ChipsOf(reloaded, "First"));
        Assert.Contains("home", FilterButtons(reloaded));
    }

    // AC7: same tag in another case is not added twice
    [Fact]
    public async Task AddTagInRow_SameTagOtherCase_KeepsOneChip()
    {
        await service.AddAsync("Task", null, "home");
        var page = RenderHome();

        await Row(page, "Task").QuerySelector("input.todo-tag-add")!.ChangeAsync("Home");
        await Row(page, "Task").QuerySelector("form.todo-tag-form")!.SubmitAsync(EventArgs.Empty);

        Assert.Equal(["home"], ChipsOf(page, "Task"));
    }

    // Edge case: tag longer than 30 characters in a row shows an error and changes nothing
    [Fact]
    public async Task AddTagInRow_TagTooLong_ShowsErrorAndKeepsTags()
    {
        await service.AddAsync("Task", null, "home");
        var page = RenderHome();

        await Row(page, "Task").QuerySelector("input.todo-tag-add")!.ChangeAsync(new string('a', 31));
        await Row(page, "Task").QuerySelector("form.todo-tag-form")!.SubmitAsync(EventArgs.Empty);

        Assert.False(string.IsNullOrWhiteSpace(page.Find(".todo-error").TextContent));
        Assert.Equal(["home"], ChipsOf(page, "Task"));
        Assert.Equal(["home"], ChipsOf(RenderHome(), "Task"));
    }

    private static List<string> ChipsOf(IRenderedComponent<Home> page, string title) =>
        Row(page, title).QuerySelectorAll(".todo-tag").Select(c => c.TextContent.Replace("✕", "").Trim()).ToList();

    // AC9
    [Fact]
    public async Task FilterBar_TasksWithTags_ShowsDistinctTagsSorted()
    {
        await service.AddAsync("A", null, "work");
        await service.AddAsync("B", null, "home");
        await service.AddAsync("C");
        var page = RenderHome();

        Assert.Equal(["home", "work"], FilterButtons(page));
    }

    // AC10
    [Fact]
    public async Task ChooseTag_ShowsOnlyTasksWithTag_DoneAndOpen()
    {
        var done = await service.AddAsync("Done home", null, "home");
        await service.SetCompletedAsync(done.Id, true);
        await service.AddAsync("Open home", null, "home");
        await service.AddAsync("Work", null, "work");
        var page = RenderHome();

        await ChooseAsync(page, "home");

        Assert.Equal(["Done home", "Open home"], Titles(page));
        Assert.Equal("true", FilterButton(page, "home").GetAttribute("aria-pressed"));
    }

    // AC11
    [Fact]
    public async Task ShowAll_AfterFilter_ShowsAllTasks()
    {
        await service.AddAsync("A", null, "home");
        await service.AddAsync("B", null, "work");
        await service.AddAsync("C");
        var page = RenderHome();
        await ChooseAsync(page, "home");

        await FilterButton(page, "Show all").ClickAsync(new());

        Assert.Equal(["A", "B", "C"], Titles(page));
    }

    // AC12
    [Fact]
    public async Task RemoveTag_LastTaskWithActiveTag_ClearsFilter()
    {
        await service.AddAsync("A", null, "home");
        await service.AddAsync("B");
        var page = RenderHome();
        await ChooseAsync(page, "home");

        await RemoveTagAsync(page, "A", "home");

        Assert.Equal(["A", "B"], Titles(page));
        Assert.Empty(page.FindAll(".todo-filter"));
    }

    // AC13
    [Fact]
    public async Task DeleteTask_LastTaskWithActiveTag_ClearsFilter()
    {
        await service.AddAsync("A", null, "home");
        await service.AddAsync("B");
        var page = RenderHome();
        await ChooseAsync(page, "home");

        await page.Find("button[aria-label='Delete A']").ClickAsync(new());

        Assert.Equal(["B"], Titles(page));
        Assert.Empty(page.FindAll(".todo-filter"));
    }

    // AC14
    [Fact]
    public async Task AddTask_WithoutActiveTag_ClearsFilter()
    {
        await service.AddAsync("A", null, "home");
        await service.AddAsync("B", null, "work");
        var page = RenderHome();
        await ChooseAsync(page, "home");

        await AddAsync(page, "New");

        Assert.Equal(["A", "B", "New"], Titles(page));
    }

    // AC15
    [Fact]
    public async Task AddTask_WithActiveTag_KeepsFilter()
    {
        await service.AddAsync("A", null, "home");
        await service.AddAsync("B", null, "work");
        var page = RenderHome();
        await ChooseAsync(page, "home");

        await AddAsync(page, "New", "home");

        Assert.Equal(["A", "New"], Titles(page));
        Assert.Equal("true", FilterButton(page, "home").GetAttribute("aria-pressed"));
    }

    // AC16
    [Fact]
    public async Task Filter_Active_CounterCountsAllOpenTasks()
    {
        await service.AddAsync("A", null, "home");
        await service.AddAsync("B", null, "work");
        var done = await service.AddAsync("C", null, "work");
        await service.SetCompletedAsync(done.Id, true);
        var page = RenderHome();

        await ChooseAsync(page, "home");

        Assert.Equal(2, Counter(page));
    }

    // AC17
    [Fact]
    public async Task NoTags_NoFilterBar()
    {
        await service.AddAsync("A");
        var page = RenderHome();

        Assert.Empty(page.FindAll(".todo-filter"));
    }

    // F2 + F3 merged: tag filter and search both apply (AND), and the filter bar stays when nothing matches.
    [Fact]
    public async Task ChooseTagAndSearch_ShowsOnlyTasksMatchingBoth_BarStaysWhenNoneMatch()
    {
        await service.AddAsync("Buy milk", null, "home");
        await service.AddAsync("Water plants", null, "home");
        await service.AddAsync("Buy printer paper", null, "work");
        var page = RenderHome();
        await ChooseAsync(page, "home");

        await page.Find("input[aria-label='Search tasks']").InputAsync("buy");
        Assert.Equal(["Buy milk"], Titles(page));

        await page.Find("input[aria-label='Search tasks']").InputAsync("printer");
        Assert.Empty(Titles(page));
        Assert.Equal("true", FilterButton(page, "home").GetAttribute("aria-pressed"));
    }
}
