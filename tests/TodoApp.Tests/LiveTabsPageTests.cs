using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Components.Pages;
using TodoApp.Models;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>
/// Page tests for open tabs following changes made in another one (#37), over a real in-memory database.
/// "Tab 2" (<see cref="tab2"/>) is a rendered Home with its own service; "tab 1" is a second service on the same
/// database and the same <see cref="TodoChanges"/>, or a second rendered page where the test looks at it.
/// </summary>
public sealed class LiveTabsPageTests : IDisposable
{
    private const string Suffix = " no longer exists (it was deleted in another tab or window). The list has been updated.";

    private readonly TestDb db = new();
    private readonly TodoChanges changes = new();
    private readonly FixedClock clock = new(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));
    private readonly List<BunitContext> tabs = [];
    private readonly TodoService tab1;

    public LiveTabsPageTests() => tab1 = NewService();

    public void Dispose()
    {
        tabs.ForEach(t => t.Dispose());
        db.Dispose();
    }

    private TodoService NewService() => new(db, clock, changes);

    private static string Msg(string title) => $"“{title}”{Suffix}";

    private IRenderedComponent<Home> OpenTab() => OpenTab(out _);

    private IRenderedComponent<Home> OpenTab(out BunitContext ctx)
    {
        ctx = new BunitContext();
        tabs.Add(ctx);
        ctx.Services.AddSingleton<ITodoService>(NewService());
        ctx.Services.AddSingleton<TimeProvider>(clock);
        var page = ctx.Render<Home>();
        page.WaitForState(() => page.FindAll(".todo-list, .todo-empty").Count > 0);
        return page;
    }

    // Common setup: "Buy milk" (tag home) and "Call mum", saved before any tab opens.
    private async Task<(TodoItem Milk, TodoItem Mum)> SeedAsync()
    {
        var milk = await tab1.AddAsync("Buy milk", null, "home");
        var mum = await tab1.AddAsync("Call mum");
        return (milk, mum);
    }

    private static List<string> Titles(IRenderedComponent<Home> page) =>
        page.FindAll(".todo-list .todo-title").Select(e => e.TextContent.Trim()).ToList();

    private static IElement Row(IRenderedComponent<Home> page, string title) =>
        page.FindAll(".todo-list li").Single(li => li.QuerySelector(".todo-title")!.TextContent.Trim() == title);

    private static IElement TagBox(IRenderedComponent<Home> page, string title) =>
        Row(page, title).QuerySelector("input.todo-tag-add")!;

    private static Task SubmitTagAsync(IRenderedComponent<Home> page, string title) =>
        Row(page, title).QuerySelector("form.todo-tag-form")!.SubmitAsync(EventArgs.Empty);

    private static bool IsDone(IRenderedComponent<Home> page, string title) =>
        Row(page, title).QuerySelector("input[type=checkbox]")!.HasAttribute("checked");

    private static IElement Priority(IRenderedComponent<Home> page, string title) =>
        Row(page, title).QuerySelector("select.todo-priority")!;

    private static string DueDate(IRenderedComponent<Home> page, string title) =>
        Row(page, title).QuerySelector("input.todo-due")!.GetAttribute("value") ?? string.Empty;

    private static List<string> Chips(IRenderedComponent<Home> page, string title) =>
        Row(page, title).QuerySelectorAll(".todo-tag").Select(c => c.TextContent.Replace("✕", "").Trim()).ToList();

    private static List<string> FilterButtons(IRenderedComponent<Home> page) =>
        page.FindAll(".todo-filter button").Select(b => b.TextContent.Trim()).Where(t => t != "Show all").ToList();

    private static IElement FilterButton(IRenderedComponent<Home> page, string text) =>
        page.FindAll(".todo-filter button").Single(b => b.TextContent.Trim() == text);

    private static string? Error(IRenderedComponent<Home> page) =>
        page.FindAll("p.todo-error").SingleOrDefault()?.TextContent.Trim();

    private static string Counter(IRenderedComponent<Home> page) => page.Find(".todo-remaining").TextContent.Trim();

    private static IElement Search(IRenderedComponent<Home> page) => page.Find("input[aria-label='Search tasks']");

    private static IElement NewTitle(IRenderedComponent<Home> page) => page.Find("input[aria-label='New task title']");

    private static IElement NewDue(IRenderedComponent<Home> page) => page.Find("input[aria-label='Due date (optional)']");

    private static IElement NewTags(IRenderedComponent<Home> page) =>
        page.Find("input[aria-label='Tags (optional, comma-separated)']");

    private static IElement NewPriority(IRenderedComponent<Home> page) => page.Find("select[aria-label='Priority']");

    private static Task SubmitAddAsync(IRenderedComponent<Home> page) =>
        page.Find("form.todo-add").SubmitAsync(EventArgs.Empty);

    // AC1: a task added elsewhere shows last and is counted
    [Fact]
    public async Task AddElsewhere_ShowsTaskLastAndCounts()
    {
        await SeedAsync();
        var tab2 = OpenTab();

        await tab1.AddAsync("Pay rent");

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(["Buy milk", "Call mum", "Pay rent"], Titles(tab2));
            Assert.Equal("3 remaining", Counter(tab2));
        });
    }

    // AC2: a task deleted elsewhere goes, with its filter button, without a message
    [Fact]
    public async Task DeleteElsewhere_RemovesRowWithoutMessage()
    {
        var (milk, _) = await SeedAsync();
        var tab2 = OpenTab();

        await tab1.DeleteAsync(milk.Id);

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(["Call mum"], Titles(tab2));
            Assert.Equal("1 remaining", Counter(tab2));
            Assert.DoesNotContain("home", FilterButtons(tab2));
        });
        Assert.Null(Error(tab2));
    }

    // AC3: ticking and unticking elsewhere
    [Fact]
    public async Task TickAndUntickElsewhere_UpdatesRowAndCounter()
    {
        var (milk, _) = await SeedAsync();
        var tab2 = OpenTab();

        await tab1.SetCompletedAsync(milk.Id, true);

        tab2.WaitForAssertion(() =>
        {
            Assert.True(IsDone(tab2, "Buy milk"));
            Assert.Equal("1 remaining", Counter(tab2));
        });

        await tab1.SetCompletedAsync(milk.Id, false);

        tab2.WaitForAssertion(() =>
        {
            Assert.False(IsDone(tab2, "Buy milk"));
            Assert.Equal("2 remaining", Counter(tab2));
        });
    }

    // AC4: due date set and cleared elsewhere, with the "Overdue" marking
    [Fact]
    public async Task DueDateSetAndClearedElsewhere_UpdatesDateAndOverdue()
    {
        var (milk, _) = await SeedAsync();
        var tab2 = OpenTab();

        await tab1.SetDueDateAsync(milk.Id, new DateTime(2026, 12, 21));

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal("2026-12-21", DueDate(tab2, "Buy milk"));
            Assert.Equal("Overdue", Row(tab2, "Buy milk").QuerySelector(".todo-overdue")?.TextContent.Trim());
        });

        await tab1.SetDueDateAsync(milk.Id, null);

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(string.Empty, DueDate(tab2, "Buy milk"));
            Assert.Null(Row(tab2, "Buy milk").QuerySelector(".todo-overdue"));
        });
    }

    // AC5: High set elsewhere shows highlighted
    [Fact]
    public async Task PriorityHighElsewhere_ShowsHighlighted()
    {
        var (_, mum) = await SeedAsync();
        var tab2 = OpenTab();

        await tab1.SetPriorityAsync(mum.Id, TodoPriority.High);

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal("High", Priority(tab2, "Call mum").GetAttribute("value"));
            Assert.Contains("high", Priority(tab2, "Call mum").ClassList);
        });
    }

    // AC6: tag added and removed elsewhere
    [Fact]
    public async Task TagAddedAndRemovedElsewhere_UpdatesRowAndFilterBar()
    {
        var (_, mum) = await SeedAsync();
        var tab2 = OpenTab();

        await tab1.AddTagsAsync(mum.Id, "family");

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(["family"], Chips(tab2, "Call mum"));
            Assert.Equal(["family", "home"], FilterButtons(tab2));
        });

        await tab1.RemoveTagAsync(mum.Id, "family");

        tab2.WaitForAssertion(() =>
        {
            Assert.Empty(Chips(tab2, "Call mum"));
            Assert.Equal(["home"], FilterButtons(tab2));
        });
    }

    // AC7: every other tab updates
    [Fact]
    public async Task AddElsewhere_UpdatesEveryOtherTab()
    {
        await SeedAsync();
        var tab2 = OpenTab();
        var tab3 = OpenTab();

        await tab1.AddAsync("Pay rent");

        tab2.WaitForAssertion(() => Assert.Contains("Pay rent", Titles(tab2)));
        tab3.WaitForAssertion(() => Assert.Contains("Pay rent", Titles(tab3)));
    }

    // AC8: the add form is kept
    [Fact]
    public async Task ChangeElsewhere_KeepsAddForm()
    {
        await SeedAsync();
        var tab2 = OpenTab();
        await NewTitle(tab2).ChangeAsync("Water plants");
        await NewDue(tab2).ChangeAsync("2026-12-24");
        await NewTags(tab2).ChangeAsync("garden");
        await NewPriority(tab2).ChangeAsync("High");

        await tab1.AddAsync("Pay rent");

        tab2.WaitForAssertion(() => Assert.Contains("Pay rent", Titles(tab2)));
        Assert.Equal("Water plants", NewTitle(tab2).GetAttribute("value"));
        Assert.Equal("2026-12-24", NewDue(tab2).GetAttribute("value"));
        Assert.Equal("garden", NewTags(tab2).GetAttribute("value"));
        Assert.Equal("High", NewPriority(tab2).GetAttribute("value"));
    }

    // AC9: text being typed in another row stays, and can be finished and submitted
    [Fact]
    public async Task DeleteElsewhere_KeepsTextTypedInOtherRow()
    {
        var (milk, _) = await SeedAsync();
        var tab2 = OpenTab();
        await TagBox(tab2, "Call mum").InputAsync("wor");

        await tab1.DeleteAsync(milk.Id);

        tab2.WaitForAssertion(() => Assert.Equal(["Call mum"], Titles(tab2)));
        Assert.Null(Error(tab2));
        // Never rendered back while typing: that would overwrite letters typed in the meantime (#4).
        Assert.Equal(string.Empty, TagBox(tab2, "Call mum").GetAttribute("value") ?? string.Empty);

        // Type "k" and press Enter: the browser sends input, then change, then submit.
        await TagBox(tab2, "Call mum").InputAsync("work");
        await TagBox(tab2, "Call mum").ChangeAsync("work");
        await SubmitTagAsync(tab2, "Call mum");

        Assert.Equal(["work"], Chips(tab2, "Call mum"));
        Assert.Null(Error(tab2));
    }

    // AC10: the deleted task had typed, unsubmitted tag text
    [Fact]
    public async Task DeleteElsewhere_TaskWithTypedTag_ShowsMessage()
    {
        var (milk, _) = await SeedAsync();
        var tab2 = OpenTab();
        await TagBox(tab2, "Buy milk").InputAsync("urgent");

        await tab1.DeleteAsync(milk.Id);

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(["Call mum"], Titles(tab2));
            Assert.Equal(Msg("Buy milk"), Error(tab2));
        });
    }

    // AC11: only spaces typed counts as no text
    [Fact]
    public async Task DeleteElsewhere_OnlySpacesTyped_NoMessage()
    {
        var (milk, _) = await SeedAsync();
        var tab2 = OpenTab();
        await TagBox(tab2, "Buy milk").InputAsync("   ");

        await tab1.DeleteAsync(milk.Id);

        tab2.WaitForAssertion(() => Assert.Equal(["Call mum"], Titles(tab2)));
        Assert.Null(Error(tab2));
    }

    // AC12: the search stays and applies to the new list
    [Fact]
    public async Task AddElsewhere_KeepsSearch()
    {
        await SeedAsync();
        var tab2 = OpenTab();
        await Search(tab2).InputAsync("milk");

        await tab1.AddAsync("Pay rent");
        await tab1.AddAsync("Milk the cow");

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(["Buy milk", "Milk the cow"], Titles(tab2));
            Assert.Equal("4 remaining", Counter(tab2));
        });
        Assert.Equal("milk", Search(tab2).GetAttribute("value"));
    }

    // AC13: a task without the chosen tag doesn't clear the filter
    [Fact]
    public async Task AddElsewhere_WithoutFilterTag_KeepsFilter()
    {
        await SeedAsync();
        var tab2 = OpenTab();
        await FilterButton(tab2, "home").ClickAsync(new());

        await tab1.AddAsync("Pay rent");

        tab2.WaitForAssertion(() => Assert.Equal("3 remaining", Counter(tab2)));
        Assert.Equal("true", FilterButton(tab2, "home").GetAttribute("aria-pressed"));
        Assert.Equal(["Buy milk"], Titles(tab2));
    }

    // AC14: the chosen tag's last use is removed elsewhere
    [Fact]
    public async Task LastFilterTagRemovedElsewhere_ClearsFilter()
    {
        var (milk, _) = await SeedAsync();
        var tab2 = OpenTab();
        await FilterButton(tab2, "home").ClickAsync(new());

        await tab1.RemoveTagAsync(milk.Id, "home");

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(["Buy milk", "Call mum"], Titles(tab2));
            Assert.Empty(tab2.FindAll(".todo-filter"));
        });
    }

    // AC15: the sorted tab reorders, the unsorted one doesn't
    [Fact]
    public async Task PriorityElsewhere_MovesRowOnlyInSortedTab()
    {
        await SeedAsync();
        var page1 = OpenTab();
        var tab2 = OpenTab();
        await tab2.Find("button.todo-sort").ClickAsync(new());

        await Priority(page1, "Call mum").ChangeAsync("High");

        tab2.WaitForAssertion(() => Assert.Equal(["Call mum", "Buy milk"], Titles(tab2)));
        Assert.Equal("true", tab2.Find("button.todo-sort").GetAttribute("aria-pressed"));
        Assert.Equal(["Buy milk", "Call mum"], Titles(page1));
    }

    // AC16: a message already there stays
    [Fact]
    public async Task ChangeElsewhere_KeepsMessage()
    {
        await SeedAsync();
        var tab2 = OpenTab();
        await SubmitAddAsync(tab2);
        Assert.Equal("Title is required.", Error(tab2));

        await tab1.AddAsync("Pay rent");

        tab2.WaitForAssertion(() => Assert.Contains("Pay rent", Titles(tab2)));
        Assert.Equal("Title is required.", Error(tab2));
    }

    // AC17: the list empties and fills again
    [Fact]
    public async Task OnlyTaskDeletedThenOneAddedElsewhere_SwitchesEmptyList()
    {
        var milk = await tab1.AddAsync("Buy milk", null, "home");
        var tab2 = OpenTab();

        await tab1.DeleteAsync(milk.Id);

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal("Nothing to do. Add a task above.", tab2.Find(".todo-empty").TextContent.Trim());
            Assert.Equal("0 remaining", Counter(tab2));
        });

        await tab1.AddAsync("Pay rent");

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(["Pay rent"], Titles(tab2));
            Assert.Equal("1 remaining", Counter(tab2));
        });
    }

    // AC18: ten adds in a row all arrive, in order
    [Fact]
    public async Task TenAddsElsewhere_AllShowInOrder()
    {
        await SeedAsync();
        var tab2 = OpenTab();
        var added = Enumerable.Range(1, 10).Select(n => $"Task {n}").ToList();

        foreach (var title in added)
        {
            await tab1.AddAsync(title);
        }

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(["Buy milk", "Call mum", .. added], Titles(tab2));
            Assert.Equal("12 remaining", Counter(tab2));
        });
    }

    // AC20: after the other tab is closed, the remaining one keeps working
    [Fact]
    public async Task OtherTabClosed_ChangesKeepWorking()
    {
        await SeedAsync();
        var page1 = OpenTab();
        OpenTab(out var closing);
        await closing.DisposeComponentsAsync();

        await NewTitle(page1).ChangeAsync("Pay rent");
        await SubmitAddAsync(page1);

        page1.WaitForAssertion(() =>
        {
            Assert.Equal(["Buy milk", "Call mum", "Pay rent"], Titles(page1));
            Assert.Equal("3 remaining", Counter(page1));
        });
        Assert.Null(Error(page1));
        await Row(page1, "Call mum").QuerySelector("input[type=checkbox]")!.ChangeAsync(true);
        Assert.Equal("2 remaining", Counter(page1));
    }

    // AC20: a closed tab isn't kept in memory and called on every later change
    [Fact]
    public async Task ClosedTab_EndsItsSubscription()
    {
        var service = new SubscriptionCountingService(db, clock, changes);
        var ctx = new BunitContext();
        tabs.Add(ctx);
        ctx.Services.AddSingleton<ITodoService>(service);
        ctx.Services.AddSingleton<TimeProvider>(clock);
        ctx.Render<Home>();
        Assert.Equal(1, service.Open);

        await ctx.DisposeComponentsAsync();

        Assert.Equal(0, service.Open);
    }

    /// <summary>The real service, counting the subscriptions that haven't been disposed.</summary>
    private sealed class SubscriptionCountingService(TestDb db, FixedClock clock, TodoChanges changes)
        : TodoService(db, clock, changes), ITodoService
    {
        public int Open { get; private set; }

        IDisposable ITodoService.OnChangedElsewhere(Action handler)
        {
            var inner = OnChangedElsewhere(handler);
            Open++;
            return new Counted(() =>
            {
                inner.Dispose();
                Open--;
            });
        }

        private sealed class Counted(Action onDispose) : IDisposable
        {
            public void Dispose() => onDispose();
        }
    }

    // AC21: ticking a task deleted elsewhere before this tab heard of it behaves as before
    [Fact]
    public async Task Tick_DeletedElsewhereNotYetUpdated_ShowsMessage()
    {
        var (milk, _) = await SeedAsync();
        var tab2 = OpenTab();
        // A separate TodoChanges, so the page isn't told.
        await new TodoService(db, clock, new TodoChanges()).DeleteAsync(milk.Id);

        await Row(tab2, "Buy milk").QuerySelector("input[type=checkbox]")!.ChangeAsync(true);

        tab2.WaitForAssertion(() =>
        {
            Assert.Equal(Msg("Buy milk"), Error(tab2));
            Assert.Equal(["Call mum"], Titles(tab2));
        });
        await Row(tab2, "Call mum").QuerySelector("input[type=checkbox]")!.ChangeAsync(true);
        Assert.True(IsDone(tab2, "Call mum"));
        Assert.Equal("0 remaining", Counter(tab2));
    }

    // AC22: a refused add changes nothing elsewhere
    [Fact]
    public async Task RefusedAddElsewhere_ChangesNothing()
    {
        await SeedAsync();
        var page1 = OpenTab();
        var tab2 = OpenTab();

        await SubmitAddAsync(page1);

        Assert.Equal("Title is required.", Error(page1));
        Assert.Null(Error(tab2));
        Assert.Equal(["Buy milk", "Call mum"], Titles(tab2));
        Assert.Equal("2 remaining", Counter(tab2));
    }

    // Edge case: the first matching task replaces "No tasks match"
    [Fact]
    public async Task MatchingAddElsewhere_ReplacesNoMatchText()
    {
        await SeedAsync();
        var tab2 = OpenTab();
        await Search(tab2).InputAsync("cow");
        Assert.Single(tab2.FindAll(".todo-no-match"));

        await tab1.AddAsync("Milk the cow");

        tab2.WaitForAssertion(() => Assert.Equal(["Milk the cow"], Titles(tab2)));
        Assert.Empty(tab2.FindAll(".todo-no-match"));
    }

    // Edge case: the chosen tag is removed from one of several tasks; the hidden row's text comes back
    [Fact]
    public async Task FilteredRowHiddenElsewhere_KeepsItsText()
    {
        var (milk, mum) = await SeedAsync();
        await tab1.AddTagsAsync(mum.Id, "home");
        var tab2 = OpenTab();
        await FilterButton(tab2, "home").ClickAsync(new());
        await TagBox(tab2, "Buy milk").InputAsync("wor");

        await tab1.RemoveTagAsync(milk.Id, "home");

        tab2.WaitForAssertion(() => Assert.Equal(["Call mum"], Titles(tab2)));
        Assert.Equal("true", FilterButton(tab2, "home").GetAttribute("aria-pressed"));
        Assert.Null(Error(tab2));
        await FilterButton(tab2, "Show all").ClickAsync(new());
        Assert.Equal("wor", TagBox(tab2, "Buy milk").GetAttribute("value"));
    }

    // Edge case: the message for a deleted task replaces one already there
    [Fact]
    public async Task DeleteElsewhere_WithTypedTag_ReplacesMessage()
    {
        var (milk, _) = await SeedAsync();
        var tab2 = OpenTab();
        await SubmitAddAsync(tab2);
        Assert.Equal("Title is required.", Error(tab2));
        await TagBox(tab2, "Buy milk").InputAsync("urgent");

        await tab1.DeleteAsync(milk.Id);

        tab2.WaitForAssertion(() => Assert.Equal(Msg("Buy milk"), Error(tab2)));
    }

    // A tab's own delete of a row with typed text shows no message
    [Fact]
    public async Task OwnDelete_WithTypedTag_NoMessage()
    {
        await SeedAsync();
        var tab2 = OpenTab();
        await TagBox(tab2, "Buy milk").InputAsync("urgent");

        await tab2.Find("button[aria-label='Delete Buy milk']").ClickAsync(new());

        tab2.WaitForAssertion(() => Assert.Equal(["Call mum"], Titles(tab2)));
        Assert.Null(Error(tab2));
    }

    // Edge case: changes in both tabs, on the same and on different tasks; both end up the same
    [Fact]
    public async Task ChangesInBothTabs_ShowTheSame()
    {
        await SeedAsync();
        var page1 = OpenTab();
        var tab2 = OpenTab();

        await Row(page1, "Buy milk").QuerySelector("input[type=checkbox]")!.ChangeAsync(true);
        await Priority(tab2, "Call mum").ChangeAsync("High");
        await Row(page1, "Call mum").QuerySelector("input.todo-due")!.ChangeAsync("2026-12-24");
        // The same task changed in both: the last one wins, silently.
        page1.WaitForAssertion(() => Assert.Equal("High", Priority(page1, "Call mum").GetAttribute("value")));
        tab2.WaitForAssertion(() => Assert.Equal("2026-12-24", DueDate(tab2, "Call mum")));
        await Row(tab2, "Call mum").QuerySelector("input.todo-due")!.ChangeAsync("2026-12-31");

        foreach (var page in new[] { page1, tab2 })
        {
            page.WaitForAssertion(() =>
            {
                Assert.Equal(["Buy milk", "Call mum"], Titles(page));
                Assert.True(IsDone(page, "Buy milk"));
                Assert.Equal("High", Priority(page, "Call mum").GetAttribute("value"));
                Assert.Equal("2026-12-31", DueDate(page, "Call mum"));
                Assert.Equal("1 remaining", Counter(page));
            });
            Assert.Null(Error(page));
        }
    }

    // AC9: Enter without a change event (a moved row) still saves the typed tag and empties the box
    [Fact]
    public async Task SubmitTag_OnlyInputEvent_SavesAndClears()
    {
        await SeedAsync();
        var tab2 = OpenTab();
        await TagBox(tab2, "Call mum").InputAsync("work");

        await SubmitTagAsync(tab2, "Call mum");

        tab2.WaitForAssertion(() => Assert.Equal(["work"], Chips(tab2, "Call mum")));
        Assert.Equal(string.Empty, TagBox(tab2, "Call mum").GetAttribute("value") ?? string.Empty);
        Assert.Equal(["work"], (await tab1.GetAllAsync()).Single(i => i.Title == "Call mum").Tags.Select(t => t.Name));
    }

    // Edge case: a title with special characters shows as is, in the row and in the message
    [Fact]
    public async Task DeleteElsewhere_SpecialTitle_ShownAsIs()
    {
        const string title = "Buy \"Čaj\" & <milk>";
        var tab2 = OpenTab();
        var item = await tab1.AddAsync(title);
        tab2.WaitForAssertion(() => Assert.Equal([title], Titles(tab2)));
        await TagBox(tab2, title).InputAsync("urgent");

        await tab1.DeleteAsync(item.Id);

        tab2.WaitForAssertion(() => Assert.Equal(Msg(title), Error(tab2)));
    }
}
