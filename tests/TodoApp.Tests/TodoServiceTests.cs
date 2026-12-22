using TodoApp.Services;

namespace TodoApp.Tests;

public sealed class TodoServiceTests : IDisposable
{
    private readonly TestDb db = new();
    private readonly TodoService service;

    public TodoServiceTests()
    {
        service = new TodoService(db, TimeProvider.System, new TodoChanges());
    }

    public void Dispose() => db.Dispose();

    [Fact]
    public async Task Add_StoresTaskAsIncomplete()
    {
        var added = await service.AddAsync("Buy milk");

        var all = await service.GetAllAsync();
        var item = Assert.Single(all);
        Assert.Equal(added.Id, item.Id);
        Assert.Equal("Buy milk", item.Title);
        Assert.False(item.IsCompleted);
    }

    [Fact]
    public async Task Add_RejectsEmptyTitle()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => service.AddAsync(""));
    }

    public static TheoryData<string> WhitespaceOnlyTitles() => new()
    {
        " ",
        "   ",
        "\t",
        "\n",
        " \t\r\n ",
        new string(' ', TodoService.MaxTitleLength + 1),
    };

    // AC2: whitespace-only titles are refused as blank (even when also too long) and nothing is stored.
    [Theory]
    [MemberData(nameof(WhitespaceOnlyTitles))]
    public async Task Add_RejectsWhitespaceOnlyTitle(string title)
    {
        var ex = await Assert.ThrowsAsync<ArgumentException>(() => service.AddAsync(title));

        Assert.StartsWith("Title is required.", ex.Message);
        Assert.Empty(await service.GetAllAsync());
    }

    // AC4: a real title with surrounding spaces is stored exactly as typed.
    [Fact]
    public async Task Add_TitleWithSurroundingSpaces_StoredAsTyped()
    {
        await service.AddAsync("  milk  ");

        Assert.Equal("  milk  ", Assert.Single(await service.GetAllAsync()).Title);
    }

    [Fact]
    public async Task Add_RejectsTitleOverMaxLength()
    {
        var tooLong = new string('x', TodoService.MaxTitleLength + 1);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AddAsync(tooLong));
    }

    [Fact]
    public async Task GetAll_ReturnsTasksInOrderAdded()
    {
        await service.AddAsync("First");
        await service.AddAsync("Second");
        await service.AddAsync("Third");

        var titles = (await service.GetAllAsync()).Select(t => t.Title);

        Assert.Equal(["First", "Second", "Third"], titles);
    }

    [Fact]
    public async Task SetCompleted_MarksAndUnmarksTask()
    {
        var item = await service.AddAsync("Walk the dog");

        await service.SetCompletedAsync(item.Id, true);
        Assert.True((await service.GetAllAsync()).Single().IsCompleted);

        await service.SetCompletedAsync(item.Id, false);
        Assert.False((await service.GetAllAsync()).Single().IsCompleted);
    }

    [Fact]
    public async Task SetCompleted_UnknownId_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SetCompletedAsync(999, true));
    }

    [Fact]
    public async Task Delete_RemovesTask()
    {
        var keep = await service.AddAsync("Keep");
        var remove = await service.AddAsync("Remove");

        await service.DeleteAsync(remove.Id);

        var item = Assert.Single(await service.GetAllAsync());
        Assert.Equal(keep.Id, item.Id);
    }

    [Fact]
    public async Task CountRemaining_CountsOnlyIncompleteTasks()
    {
        var a = await service.AddAsync("A");
        await service.AddAsync("B");
        await service.AddAsync("C");

        await service.SetCompletedAsync(a.Id, true);

        Assert.Equal(2, await service.CountRemainingAsync());
    }

    // Due dates (#3). "Now" is fixed at 2026-06-15 12:00 so the tests don't depend on the real date.
    private static readonly DateTime Today = new(2026, 6, 15);

    private TodoService ServiceAt(DateTime now) =>
        new(db, new FixedClock(new DateTimeOffset(now, TimeSpan.Zero)), new TodoChanges());

    [Fact]
    public async Task Add_WithoutDueDate_StoresNoDueDateAndIsNotOverdue()
    {
        var clocked = ServiceAt(Today.AddHours(12));
        await clocked.AddAsync("No deadline");

        var item = Assert.Single(await clocked.GetAllAsync());
        Assert.Null(item.DueDate);
        Assert.False(clocked.IsOverdue(item));
    }

    [Fact]
    public async Task Add_WithDueDate_StoresDateOnly()
    {
        await service.AddAsync("Pay rent", new DateTime(2026, 7, 1, 18, 30, 0));

        var item = Assert.Single(await service.GetAllAsync());
        Assert.Equal(new DateTime(2026, 7, 1), item.DueDate);
    }

    [Fact]
    public async Task SetDueDate_ChangesDate_PersistsAfterReload()
    {
        var added = await service.AddAsync("Book dentist", new DateTime(2026, 7, 1));

        await service.SetDueDateAsync(added.Id, new DateTime(2026, 7, 10));

        Assert.Equal(new DateTime(2026, 7, 10), (await service.GetAllAsync()).Single().DueDate);
    }

    [Fact]
    public async Task SetDueDate_Null_ClearsDate()
    {
        var added = await service.AddAsync("Book dentist", new DateTime(2026, 7, 1));

        await service.SetDueDateAsync(added.Id, null);

        Assert.Null((await service.GetAllAsync()).Single().DueDate);
    }

    [Fact]
    public async Task SetDueDate_UnknownId_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SetDueDateAsync(999, Today));
    }

    [Fact]
    public void IsOverdue_OpenTaskDueYesterday_ReturnsTrue()
    {
        var item = new Models.TodoItem { Title = "Late", DueDate = Today.AddDays(-1) };

        Assert.True(ServiceAt(Today.AddHours(12)).IsOverdue(item));
    }

    // AC10: due today is never overdue, from the first to the last minute of the day.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(12, 0)]
    [InlineData(23, 59)]
    public void IsOverdue_OpenTaskDueToday_ReturnsFalse(int hour, int minute)
    {
        var item = new Models.TodoItem { Title = "Today", DueDate = Today };

        Assert.False(ServiceAt(Today.AddHours(hour).AddMinutes(minute)).IsOverdue(item));
    }

    // AC11: the moment the next day starts, yesterday's task is overdue.
    [Fact]
    public void IsOverdue_OpenTaskDueYesterday_AtMidnight_ReturnsTrue()
    {
        var item = new Models.TodoItem { Title = "Late", DueDate = Today.AddDays(-1) };

        Assert.True(ServiceAt(Today).IsOverdue(item));
    }

    // AC12: the page re-checks at the next local midnight.
    [Theory]
    [InlineData(0, 0, 24 * 60)]
    [InlineData(12, 0, 12 * 60)]
    [InlineData(23, 59, 1)]
    public void TimeUntilNextDay_ReturnsTimeToNextMidnight(int hour, int minute, int expectedMinutes)
    {
        var delay = ServiceAt(Today.AddHours(hour).AddMinutes(minute)).TimeUntilNextDay();

        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), delay);
    }

    [Fact]
    public void IsOverdue_OpenTaskDueTomorrow_ReturnsFalse()
    {
        var item = new Models.TodoItem { Title = "Soon", DueDate = Today.AddDays(1) };

        Assert.False(ServiceAt(Today.AddHours(12)).IsOverdue(item));
    }

    [Fact]
    public void IsOverdue_CompletedTaskDueYesterday_ReturnsFalse()
    {
        var item = new Models.TodoItem { Title = "Done late", DueDate = Today.AddDays(-1), IsCompleted = true };

        Assert.False(ServiceAt(Today.AddHours(12)).IsOverdue(item));
    }

    [Fact]
    public void IsOverdue_NoDueDate_ReturnsFalse()
    {
        var item = new Models.TodoItem { Title = "Whenever" };

        Assert.False(ServiceAt(Today.AddHours(12)).IsOverdue(item));
    }

    private static bool Matches(string title, string? search) =>
        new TodoService(null!, TimeProvider.System, new TodoChanges()).MatchesSearch(new Models.TodoItem { Title = title }, search);

    // AC1: substring at start, middle, end
    [Theory]
    [InlineData("Buy milk", "Buy")]
    [InlineData("Buy milk", "y mi")]
    [InlineData("Buy milk", "milk")]
    public void MatchesSearch_SubstringAnywhere_ReturnsTrue(string title, string search)
    {
        Assert.True(Matches(title, search));
    }

    // AC2: case ignored
    [Theory]
    [InlineData("Buy milk", "MILK")]
    [InlineData("Buy milk", "bUy")]
    public void MatchesSearch_DifferentCase_ReturnsTrue(string title, string search)
    {
        Assert.True(Matches(title, search));
    }

    // AC3: Czech upper/lower case
    [Fact]
    public void MatchesSearch_CzechUpperLower_ReturnsTrue()
    {
        Assert.True(Matches("Čistit okna", "čist"));
        Assert.True(Matches("čistit okna", "ČIST"));
    }

    // AC3: accents are not ignored
    [Fact]
    public void MatchesSearch_DifferentAccent_ReturnsFalse()
    {
        Assert.False(Matches("česta", "cesta"));
        Assert.False(Matches("cesta", "česta"));
    }

    // AC4: outer spaces ignored
    [Fact]
    public void MatchesSearch_OuterSpaces_AreIgnored()
    {
        Assert.True(Matches("Buy milk", "  milk  "));
        Assert.False(Matches("Pay bills", "  milk  "));
    }

    // AC4: inner spaces count
    [Fact]
    public void MatchesSearch_InnerSpace_Counts()
    {
        Assert.True(Matches("Buy milk", "buy m"));
        Assert.False(Matches("Buymilk", "buy m"));
    }

    // AC5: empty, spaces, null match everything
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MatchesSearch_EmptyOrWhitespaceOrNull_ReturnsTrue(string? search)
    {
        Assert.True(Matches("Buy milk", search));
    }

    // AC7: % and _ are literal
    [Fact]
    public void MatchesSearch_PercentAndUnderscore_AreLiteral()
    {
        Assert.True(Matches("100% done", "%"));
        Assert.False(Matches("Buy milk", "%"));
        Assert.False(Matches("100% done", "_"));
        Assert.False(Matches("Buy milk", "_"));
        Assert.True(Matches("snake_case", "_"));
    }

    // Message wording: the title is used exactly as given
    [Fact]
    public void NoLongerExistsMessage_UsesTitleAsGiven()
    {
        var message = TodoService.NoLongerExistsMessage("Buy \"milk\" Č");

        Assert.Equal("\u201CBuy \"milk\" Č\u201D no longer exists (it was deleted in another tab or window). The list has been updated.", message);
    }
}
