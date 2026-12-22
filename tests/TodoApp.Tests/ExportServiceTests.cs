using System.Text;
using TodoApp.Models;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>Service tests for the CSV export (#6), over a real in-memory database.</summary>
public sealed class ExportServiceTests : IDisposable
{
    private const string Header = "Title,Done,Due date,Tags,Priority";

    private readonly TestDb db = new();
    private readonly FixedClock clock = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
    private readonly TodoService service;

    public ExportServiceTests() => service = new TodoService(db, clock, new TodoChanges());

    public void Dispose() => db.Dispose();

    /// <summary>The file text without the byte-order mark.</summary>
    private static string Text(CsvExport export)
    {
        Assert.True(export.Content.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }), "Content should start with a UTF-8 BOM.");
        return new UTF8Encoding(false).GetString(export.Content, 3, export.Content.Length - 3);
    }

    /// <summary>The lines of the file, each of which must end with CRLF.</summary>
    private static string[] Lines(CsvExport export)
    {
        var text = Text(export);
        Assert.EndsWith("\r\n", text);
        return text[..^2].Split("\r\n");
    }

    private async Task<string[]> ExportLinesAsync() => Lines(await service.ExportCsvAsync());

    // A task written straight to the database, so the title is stored exactly as given and
    // nothing else (due date, tags) is set.
    private async Task InsertRawAsync(string title, bool done = false)
    {
        await using var context = db.CreateDbContext();
        context.Todos.Add(new TodoItem { Title = title, IsCompleted = done, CreatedAt = clock.GetUtcNow().UtcDateTime });
        await context.SaveChangesAsync();
    }

    // AC1
    [Fact]
    public async Task Export_TwoTasks_FileNameAndExactContent()
    {
        await service.AddAsync("Buy milk", new DateTime(2026, 12, 24), "shop, home", TodoPriority.High);
        var mum = await service.AddAsync("Call mum");
        await service.SetCompletedAsync(mum.Id, true);

        var export = await service.ExportCsvAsync();

        Assert.Equal("tasks-2026-12-20.csv", export.FileName);
        Assert.Equal(
            Header + "\r\n" +
            "Buy milk,No,2026-12-24,\"home, shop\",High\r\n" +
            "Call mum,Yes,,,Normal\r\n",
            Text(export));
    }

    // AC2
    [Fact]
    public async Task Export_NoTasks_OnlyHeader()
    {
        var export = await service.ExportCsvAsync();

        Assert.Equal(Header + "\r\n", Text(export));
    }

    // AC3
    [Fact]
    public async Task Export_TasksWithTags_AllRowsInAddedOrder()
    {
        await service.AddAsync("Walk dog", null, "home");
        await service.AddAsync("Buy milk", null, "shop");
        await service.AddAsync("Pay rent", null, "home");

        var lines = await ExportLinesAsync();

        Assert.Equal(
            [Header, "Walk dog,No,,home,Normal", "Buy milk,No,,shop,Normal", "Pay rent,No,,home,Normal"],
            lines);
    }

    // AC4
    [Fact]
    public async Task Export_MixedPriorities_RowsInAddedOrder()
    {
        await service.AddAsync("Read book", priority: TodoPriority.Low);
        await service.AddAsync("Fix sink", priority: TodoPriority.High);
        var rent = await service.AddAsync("Pay rent");
        await service.SetCompletedAsync(rent.Id, true);

        var lines = await ExportLinesAsync();

        Assert.Equal(
            [Header, "Read book,No,,,Low", "Fix sink,No,,,High", "Pay rent,Yes,,,Normal"],
            lines);
    }

    // AC5
    [Fact]
    public async Task Export_TitlesWithCommaAndQuotes_AreQuotedAndDoubled()
    {
        await service.AddAsync("Eggs, milk");
        await service.AddAsync("Say \"hi\"");
        await service.AddAsync("\"Quoted\", too");

        var lines = await ExportLinesAsync();

        Assert.Equal("\"Eggs, milk\",No,,,Normal", lines[1]);
        Assert.Equal("\"Say \"\"hi\"\"\",No,,,Normal", lines[2]);
        Assert.Equal("\"\"\"Quoted\"\", too\",No,,,Normal", lines[3]);
    }

    // AC6
    [Fact]
    public async Task Export_NonAsciiTitles_Utf8WithBomAndShownAsTyped()
    {
        await service.AddAsync("Koupit čaj");
        await service.AddAsync("Grüße 🎄");

        var export = await service.ExportCsvAsync();

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, export.Content[..3]);
        var lines = Lines(export);
        Assert.Equal("Koupit čaj,No,,,Normal", lines[1]);
        Assert.Equal("Grüße 🎄,No,,,Normal", lines[2]);
    }

    // AC7
    [Fact]
    public async Task Export_TitlesLikeFormulas_GetApostropheOnlyWhenFirstCharacter()
    {
        await service.AddAsync("=1+1");
        await service.AddAsync("+420 123");
        await service.AddAsync("-5 kg");
        await service.AddAsync("@home");
        await service.AddAsync("a=b");

        var lines = await ExportLinesAsync();

        Assert.StartsWith("'=1+1,", lines[1]);
        Assert.StartsWith("'+420 123,", lines[2]);
        Assert.StartsWith("'-5 kg,", lines[3]);
        Assert.StartsWith("'@home,", lines[4]);
        Assert.StartsWith("a=b,", lines[5]);
    }

    // AC8
    [Fact]
    public async Task Export_TagStartingWithMinus_PrefixedThenQuoted()
    {
        await service.AddAsync("Garden", null, "home, -urgent");

        var lines = await ExportLinesAsync();

        Assert.Equal("Garden,No,,\"'-urgent, home\",Normal", lines[1]);
    }

    // AC9
    [Fact]
    public async Task Export_TitleWithSurroundingSpaces_KeptAsStored()
    {
        await InsertRawAsync("  milk  ");

        var lines = await ExportLinesAsync();

        Assert.StartsWith("  milk  ,", lines[1]);
    }

    // AC10
    [Fact]
    public async Task Export_AfterChangesInAnotherTab_ReflectsDatabaseNow()
    {
        var tabA = service;
        var tabB = new TodoService(db, clock, new TodoChanges());
        var old = await tabB.AddAsync("Old task");
        await tabA.GetAllAsync(); // tab A has loaded its list and shows "Old task"

        await tabB.DeleteAsync(old.Id);
        await tabB.AddAsync("New task");
        var lines = Lines(await tabA.ExportCsvAsync());

        Assert.Equal([Header, "New task,No,,,Normal"], lines);
    }

    // AC12
    [Theory]
    [InlineData(false, "Old task,No,,,Normal")]
    [InlineData(true, "Old task,Yes,,,Normal")]
    public async Task Export_TaskFromBeforeNewFields_EmptyDueTagsAndNormal(bool done, string expected)
    {
        await InsertRawAsync("Old task", done);

        var lines = await ExportLinesAsync();

        Assert.Equal(expected, lines[1]);
    }

    // Spec edge case: a done task that is overdue
    [Fact]
    public async Task Export_DoneOverdueTask_YesAndItsDateWithNoOverdueColumn()
    {
        var item = await service.AddAsync("Late", new DateTime(2026, 12, 1));
        await service.SetCompletedAsync(item.Id, true);

        var lines = await ExportLinesAsync();

        Assert.Equal("Late,Yes,2026-12-01,,Normal", lines[1]);
    }

    // Spec edge case: maximum title length
    [Fact]
    public async Task Export_TitleOf200Characters_WrittenInFull()
    {
        var title = new string('x', TodoService.MaxTitleLength);
        await service.AddAsync(title);

        var lines = await ExportLinesAsync();

        Assert.Equal(title + ",No,,,Normal", lines[1]);
    }

    // Spec edge case: file name uses the local date, not UTC
    [Fact]
    public async Task Export_JustAfterLocalMidnight_FileNameUsesLocalDate()
    {
        var local = new TodoService(db, new LocalOffsetClock(
            new DateTimeOffset(2026, 12, 20, 23, 30, 0, TimeSpan.Zero), TimeSpan.FromHours(2)), new TodoChanges());

        var export = await local.ExportCsvAsync();

        Assert.Equal("tasks-2026-12-21.csv", export.FileName);
    }

    /// <summary>A clock whose local time zone is a fixed offset from UTC.</summary>
    private sealed class LocalOffsetClock(DateTimeOffset now, TimeSpan offset) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();

        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("test", offset, "test", "test");
    }
}
