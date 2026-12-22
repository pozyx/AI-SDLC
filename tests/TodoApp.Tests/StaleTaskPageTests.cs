using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Components.Pages;
using TodoApp.Models;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>
/// Page tests for acting on a task that was deleted in another tab (#31), over a real in-memory database.
/// "Deleted in another tab" = the test calls the service after the page has rendered, so the page still shows the task.
/// </summary>
public sealed class StaleTaskPageTests : IDisposable
{
    private const string Suffix = " no longer exists (it was deleted in another tab or window). The list has been updated.";

    private readonly TestDb db = new();
    private readonly BunitContext ctx = new();
    private readonly TodoService service;

    public StaleTaskPageTests()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        service = new TodoService(db, clock, new TodoChanges());
        ctx.Services.AddSingleton<ITodoService>(service);
        ctx.Services.AddSingleton<TimeProvider>(clock);
    }

    public void Dispose()
    {
        ctx.Dispose();
        db.Dispose();
    }

    private static string Msg(string title) => $"“{title}”{Suffix}";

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

    private static bool IsDone(IRenderedComponent<Home> page, string title) =>
        Row(page, title).QuerySelector("input[type=checkbox]")!.HasAttribute("checked");

    private static Task TickAsync(IRenderedComponent<Home> page, string title, bool done) =>
        Row(page, title).QuerySelector("input[type=checkbox]")!.ChangeAsync(done);

    private static string? Error(IRenderedComponent<Home> page) =>
        page.FindAll("p.todo-error").SingleOrDefault()?.TextContent.Trim();

    private static int Counter(IRenderedComponent<Home> page) =>
        int.Parse(page.Find(".todo-remaining").TextContent.Split(' ')[0]);

    private static List<string> FilterButtons(IRenderedComponent<Home> page) =>
        page.FindAll(".todo-filter button").Select(b => b.TextContent.Trim()).Where(t => t != "Show all").ToList();

    private static async Task AddTagAsync(IRenderedComponent<Home> page, string title, string tag)
    {
        await Row(page, title).QuerySelector("input.todo-tag-add")!.ChangeAsync(tag);
        await Row(page, title).QuerySelector("form.todo-tag-form")!.SubmitAsync(EventArgs.Empty);
    }

    // Common setup: "Buy milk" (tag home) and "Call mum" exist; the page shows both; "Buy milk" is then deleted.
    private async Task<(IRenderedComponent<Home> Page, TodoItem Milk, TodoItem Mum)> SetupAsync(
        bool milkDone = false, DateTime? milkDue = null, bool deleteMilk = true)
    {
        var milk = await service.AddAsync("Buy milk", milkDue, "home");
        var mum = await service.AddAsync("Call mum");
        if (milkDone)
        {
            await service.SetCompletedAsync(milk.Id, true);
        }

        var page = RenderHome();
        if (deleteMilk)
        {
            await service.DeleteAsync(milk.Id);
        }

        return (page, milk, mum);
    }

    // AC1: tick a deleted task
    [Fact]
    public async Task Tick_DeletedElsewhere_ShowsMessageAndRemovesRow()
    {
        var (page, _, _) = await SetupAsync();

        await TickAsync(page, "Buy milk", true);

        Assert.Equal(Msg("Buy milk"), Error(page));
        Assert.Equal(["Call mum"], Titles(page));
        Assert.Equal(1, Counter(page));
    }

    // AC2: untick a deleted task
    [Fact]
    public async Task Untick_DeletedElsewhere_ShowsMessageAndRemovesRow()
    {
        var (page, _, _) = await SetupAsync(milkDone: true);

        await TickAsync(page, "Buy milk", false);

        Assert.Equal(Msg("Buy milk"), Error(page));
        Assert.Equal(["Call mum"], Titles(page));
    }

    // AC3: set a due date on a deleted task; nothing saved
    [Fact]
    public async Task SetDueDate_DeletedElsewhere_ShowsMessageAndNothingSaved()
    {
        var (page, _, _) = await SetupAsync();

        await Row(page, "Buy milk").QuerySelector("input.todo-due")!.ChangeAsync("2026-12-24");

        Assert.Equal(Msg("Buy milk"), Error(page));
        Assert.Equal(["Call mum"], Titles(page));
        Assert.Equal(["Call mum"], Titles(RenderHome()));
        Assert.DoesNotContain(await service.GetAllAsync(), t => t.Title == "Buy milk");
    }

    // AC4: clear a due date on a deleted task
    [Fact]
    public async Task ClearDueDate_DeletedElsewhere_ShowsMessageAndRemovesRow()
    {
        var (page, _, _) = await SetupAsync(milkDue: new DateTime(2026, 12, 24));

        await Row(page, "Buy milk").QuerySelector("input.todo-due")!.ChangeAsync("");

        Assert.Equal(Msg("Buy milk"), Error(page));
        Assert.Equal(["Call mum"], Titles(page));
    }

    // AC5: change priority of a deleted task
    [Fact]
    public async Task ChangePriority_DeletedElsewhere_ShowsMessageAndRemovesRow()
    {
        var (page, _, _) = await SetupAsync();

        await Row(page, "Buy milk").QuerySelector("select.todo-priority")!.ChangeAsync("High");

        Assert.Equal(Msg("Buy milk"), Error(page));
        Assert.Equal(["Call mum"], Titles(page));
    }

    // AC6: add a tag to a deleted task
    [Fact]
    public async Task AddTag_DeletedElsewhere_ShowsMessageAndRemovesRow()
    {
        var (page, _, _) = await SetupAsync();

        await AddTagAsync(page, "Buy milk", "urgent");

        Assert.Equal(Msg("Buy milk"), Error(page));
        Assert.Equal(["Call mum"], Titles(page));
    }

    // AC7: the page keeps working after the message
    [Fact]
    public async Task AfterMessage_TickOtherTask_SavesAndCounts()
    {
        var (page, _, _) = await SetupAsync();
        await TickAsync(page, "Buy milk", true);

        await TickAsync(page, "Call mum", true);

        Assert.True(IsDone(page, "Call mum"));
        Assert.Equal(0, Counter(page));
        Assert.True(IsDone(RenderHome(), "Call mum"));
    }

    // AC8: changes made in the other tab show after the re-read
    [Fact]
    public async Task DeletedElsewhere_OtherTabChanges_ShowAfterReread()
    {
        var (page, _, mum) = await SetupAsync(deleteMilk: false);
        var milk = (await service.GetAllAsync()).Single(t => t.Title == "Buy milk");
        await service.AddAsync("Pay rent");
        await service.SetCompletedAsync(mum.Id, true);
        await service.DeleteAsync(milk.Id);

        await TickAsync(page, "Buy milk", true);

        Assert.Equal(["Call mum", "Pay rent"], Titles(page));
        Assert.True(IsDone(page, "Call mum"));
        Assert.False(IsDone(page, "Pay rent"));
        Assert.Equal(1, Counter(page));
    }

    // AC9: the filter tag has no task left, so the filter is cleared
    [Fact]
    public async Task DeletedElsewhere_OnlyTaskWithFilterTag_ClearsFilter()
    {
        var (page, _, _) = await SetupAsync();
        await page.FindAll(".todo-filter button").Single(b => b.TextContent.Trim() == "home").ClickAsync(new());

        await TickAsync(page, "Buy milk", true);

        Assert.Empty(page.FindAll(".todo-filter"));
        Assert.DoesNotContain("home", FilterButtons(page));
        Assert.Equal(["Call mum"], Titles(page));
    }

    // AC10: search and sort stay
    [Fact]
    public async Task DeletedElsewhere_KeepsSearchAndSort()
    {
        var milk = await service.AddAsync("Buy milk", null, "home");
        await service.AddAsync("Call mum");
        var bread = await service.AddAsync("Bake bread");
        await service.SetPriorityAsync(bread.Id, TodoPriority.High);
        var page = RenderHome();
        await page.Find("input[aria-label='Search tasks']").InputAsync("b");
        await page.Find("button.todo-sort").ClickAsync(new());
        await service.DeleteAsync(milk.Id);

        await TickAsync(page, "Buy milk", true);

        Assert.Equal("b", page.Find("input[aria-label='Search tasks']").GetAttribute("value"));
        Assert.Equal("true", page.Find("button.todo-sort").GetAttribute("aria-pressed"));
        Assert.Equal(["Bake bread"], Titles(page));
    }

    // AC11: half-typed tag text in another row stays
    [Fact]
    public async Task DeletedElsewhere_KeepsOtherRowsTagText()
    {
        var (page, _, _) = await SetupAsync();
        await Row(page, "Call mum").QuerySelector("input.todo-tag-add")!.ChangeAsync("work");

        await TickAsync(page, "Buy milk", true);

        Assert.Equal("work", Row(page, "Call mum").QuerySelector("input.todo-tag-add")!.GetAttribute("value"));
    }

    // AC12: the only task was deleted
    [Fact]
    public async Task DeletedElsewhere_LastTask_ShowsEmptyListAndZero()
    {
        var milk = await service.AddAsync("Buy milk");
        var page = RenderHome();
        await service.DeleteAsync(milk.Id);

        await TickAsync(page, "Buy milk", true);

        Assert.Equal(Msg("Buy milk"), Error(page));
        Assert.Equal("Nothing to do. Add a task above.", page.Find(".todo-empty").TextContent.Trim());
        Assert.Equal(0, Counter(page));
    }

    // AC13: the next Add clears the message
    [Fact]
    public async Task AfterMessage_AddTask_ClearsMessage()
    {
        var (page, _, _) = await SetupAsync();
        await TickAsync(page, "Buy milk", true);

        await page.Find("input[aria-label='New task title']").ChangeAsync("Pay rent");
        await page.Find("form.todo-add").SubmitAsync(EventArgs.Empty);

        Assert.Null(Error(page));
        Assert.Contains("Pay rent", Titles(page));
    }

    // AC14: delete of an already-deleted task: row gone, no message
    [Fact]
    public async Task Delete_DeletedElsewhere_RemovesRowWithoutMessage()
    {
        var (page, _, _) = await SetupAsync();

        await page.Find("button[aria-label='Delete Buy milk']").ClickAsync(new());

        Assert.Null(Error(page));
        Assert.Equal(["Call mum"], Titles(page));
        await TickAsync(page, "Call mum", true);
        Assert.True(IsDone(page, "Call mum"));
    }

    // AC15: remove a tag from an already-deleted task: tag gone, no message
    [Fact]
    public async Task RemoveTag_DeletedElsewhere_RemovesTagWithoutMessage()
    {
        var (page, _, _) = await SetupAsync();

        await page.Find("button[aria-label='Remove tag home from Buy milk']").ClickAsync(new());

        Assert.Null(Error(page));
        Assert.Empty(Row(page, "Buy milk").QuerySelectorAll(".todo-tag"));
        await TickAsync(page, "Call mum", true);
        Assert.True(IsDone(page, "Call mum"));
    }

    // AC16: an over-long tag shows the invalid-tag message, not the "no longer exists" one
    [Fact]
    public async Task AddTooLongTag_DeletedElsewhere_ShowsInvalidTagMessage()
    {
        var (page, _, _) = await SetupAsync();

        await AddTagAsync(page, "Buy milk", new string('a', 31));

        var error = Error(page);
        Assert.False(string.IsNullOrWhiteSpace(error));
        Assert.DoesNotContain("no longer exists", error);
        Assert.Contains("at most 30", error);
        Assert.Equal(["Buy milk", "Call mum"], Titles(page));
    }

    // AC17: actions on an existing task save, no message
    [Fact]
    public async Task ActionsOnExistingTask_SaveWithoutMessage()
    {
        await service.AddAsync("Call mum");
        var page = RenderHome();

        await TickAsync(page, "Call mum", true);
        await Row(page, "Call mum").QuerySelector("input.todo-due")!.ChangeAsync("2026-12-24");
        await Row(page, "Call mum").QuerySelector("select.todo-priority")!.ChangeAsync("High");
        await AddTagAsync(page, "Call mum", "family");

        Assert.Null(Error(page));
        var saved = (await service.GetAllAsync()).Single();
        Assert.True(saved.IsCompleted);
        Assert.Equal(new DateTime(2026, 12, 24), saved.DueDate);
        Assert.Equal(TodoPriority.High, saved.Priority);
        Assert.Contains(saved.Tags, t => t.Name == "family");
    }

    // Edge case: Enter in an empty "+ tag" box counts as adding a tag
    [Fact]
    public async Task AddEmptyTag_DeletedElsewhere_ShowsMessage()
    {
        var (page, _, _) = await SetupAsync();

        await Row(page, "Buy milk").QuerySelector("form.todo-tag-form")!.SubmitAsync(EventArgs.Empty);

        Assert.Equal(Msg("Buy milk"), Error(page));
        Assert.Equal(["Call mum"], Titles(page));
    }

    // Edge case: a second gone task replaces the message
    [Fact]
    public async Task SecondDeletedElsewhere_ReplacesMessage()
    {
        var (page, _, mum) = await SetupAsync();
        await TickAsync(page, "Buy milk", true);
        await service.DeleteAsync(mum.Id);

        await TickAsync(page, "Call mum", true);

        Assert.Equal(Msg("Call mum"), Error(page));
        Assert.Empty(Titles(page));
    }

    // Edge case: a reload after the message shows the same list, no message
    [Fact]
    public async Task Reload_AfterMessage_SameListNoMessage()
    {
        var (page, _, _) = await SetupAsync();
        await TickAsync(page, "Buy milk", true);

        var reloaded = RenderHome();

        Assert.Equal(Titles(page), Titles(reloaded));
        Assert.Null(Error(reloaded));
    }
}
