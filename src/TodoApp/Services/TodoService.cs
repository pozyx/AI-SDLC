using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TodoApp.Data;
using TodoApp.Models;

namespace TodoApp.Services;

public class TodoService(IDbContextFactory<TodoDbContext> dbFactory, TimeProvider clock, TodoChanges changes) : ITodoService
{
    public const int MaxTitleLength = 200;
    public const int MaxTagLength = 30;

    /// <summary>Shown when a row action finds that its task was deleted elsewhere, e.g. in another tab (#31).</summary>
    public static string NoLongerExistsMessage(string title) =>
        $"“{title}” no longer exists (it was deleted in another tab or window). The list has been updated.";

    /// <summary>
    /// Splits comma-separated input into tags in normal form: trimmed, inner whitespace collapsed to one space,
    /// lower-cased. Empty entries are dropped, duplicates removed, the result sorted. Throws when a tag is too long.
    /// </summary>
    public static IReadOnlyList<string> ParseTags(string? input)
    {
        var tags = (input ?? string.Empty)
            .Split(',')
            .Select(NormalizeTag)
            .Where(t => t.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        var tooLong = tags.FirstOrDefault(t => t.Length > MaxTagLength);
        if (tooLong is not null)
        {
            throw new ArgumentException($"A tag must be at most {MaxTagLength} characters: \"{tooLong}\".", nameof(input));
        }

        return tags;
    }

    private static string NormalizeTag(string raw) =>
        string.Join(' ', raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();

    public async Task AddTagsAsync(int id, string tags)
    {
        var names = ParseTags(tags);

        // Two submits at once (double Enter, two tabs) can both see a tag as missing; the second save then hits
        // the unique index. Retry once in a fresh context: the re-read sees the other save's tag and skips it.
        for (var attempt = 1; ; attempt++)
        {
            await using var db = await dbFactory.CreateDbContextAsync();
            var item = await db.Todos.Include(t => t.Tags).SingleOrDefaultAsync(t => t.Id == id)
                ?? throw new KeyNotFoundException($"Todo {id} not found.");
            foreach (var name in names.Where(n => !item.Tags.Any(g => g.Name == n)))
            {
                item.Tags.Add(new TodoTag { Name = name });
            }

            try
            {
                AnnounceIfSaved(await db.SaveChangesAsync());
                return;
            }
            catch (DbUpdateException) when (attempt == 1)
            {
            }
        }
    }

    public async Task RemoveTagAsync(int id, string tag)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        AnnounceIfSaved(await db.Set<TodoTag>().Where(g => g.TodoItemId == id && g.Name == tag).ExecuteDeleteAsync());
    }

    public async Task<IReadOnlyList<TodoItem>> GetAllAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Todos
            .AsNoTracking()
            .Include(t => t.Tags.OrderBy(g => g.Name))
            .OrderBy(t => t.CreatedAt)
            .ThenBy(t => t.Id)
            .ToListAsync();
    }

    public async Task<TodoItem> AddAsync(
        string title, DateTime? dueDate = null, string? tags = null, TodoPriority priority = TodoPriority.Normal)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        if (title.Length > MaxTitleLength)
        {
            throw new ArgumentException($"Title must be at most {MaxTitleLength} characters.", nameof(title));
        }

        // Validated before anything is saved, so a bad tag adds no task at all.
        var tagNames = ParseTags(tags);

        var item = new TodoItem
        {
            Title = title,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
            DueDate = dueDate?.Date,
            Priority = priority,
            Tags = [.. tagNames.Select(n => new TodoTag { Name = n })],
        };

        await using var db = await dbFactory.CreateDbContextAsync();
        db.Todos.Add(item);
        AnnounceIfSaved(await db.SaveChangesAsync());
        return item;
    }

    public async Task SetCompletedAsync(int id, bool isCompleted)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var item = await db.Todos.FindAsync(id)
            ?? throw new KeyNotFoundException($"Todo {id} not found.");
        item.IsCompleted = isCompleted;
        AnnounceIfSaved(await db.SaveChangesAsync());
    }

    public async Task SetDueDateAsync(int id, DateTime? dueDate)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var item = await db.Todos.FindAsync(id)
            ?? throw new KeyNotFoundException($"Todo {id} not found.");
        item.DueDate = dueDate?.Date;
        AnnounceIfSaved(await db.SaveChangesAsync());
    }

    public async Task SetPriorityAsync(int id, TodoPriority priority)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var item = await db.Todos.FindAsync(id)
            ?? throw new KeyNotFoundException($"Todo {id} not found.");
        item.Priority = priority;
        AnnounceIfSaved(await db.SaveChangesAsync());
    }

    // OrderBy is stable, so tasks that tie keep the order they came in.
    public IEnumerable<TodoItem> SortByPriority(IEnumerable<TodoItem> items) =>
        items.OrderBy(i => i.IsCompleted).ThenByDescending(i => i.Priority);

    public bool IsHighlighted(TodoItem item) => !item.IsCompleted && item.Priority == TodoPriority.High;

    // Compare calendar dates, not moments: a task due today isn't overdue until tomorrow starts.
    public bool IsOverdue(TodoItem item) =>
        !item.IsCompleted && item.DueDate?.Date < clock.GetLocalNow().Date;

    // Real time, not a difference of clock times: the page's timer counts real time, and a day has 23 or 25 hours when
    // the clocks change (#57).
    public TimeSpan TimeUntilNextDay()
    {
        var zone = clock.LocalTimeZone;
        var now = clock.GetUtcNow();
        var midnight = clock.GetLocalNow().Date.AddDays(1);
        // The largest offset is the earliest instant: the first 00:00 if 00:00 itself happens twice. A 00:00 that doesn't exist
        // gets the offset from before the jump, which lands on the jump itself, the first moment of the new day.
        var offset = zone.IsAmbiguousTime(midnight) ? zone.GetAmbiguousTimeOffsets(midnight).Max() : zone.GetUtcOffset(midnight);
        return new DateTimeOffset(midnight, offset) - now;
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        AnnounceIfSaved(await db.Todos.Where(t => t.Id == id).ExecuteDeleteAsync());
    }

    // Each tab has its own service instance (scoped), so "not this instance" means "another tab" (#37).
    public IDisposable OnChangedElsewhere(Action handler) => changes.Subscribe(source =>
    {
        if (source != this)
        {
            handler();
        }
    });

    private void AnnounceIfSaved(int changedRows)
    {
        if (changedRows > 0)
        {
            changes.Publish(this);
        }
    }

    public async Task<int> CountRemainingAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Todos.CountAsync(t => !t.IsCompleted);
    }

    // In memory, not SQL: SQLite's LIKE/lower() only fold ASCII case (Č/č) and treat % and _ as wildcards (#5 AC3, AC7).
    public bool MatchesSearch(TodoItem item, string? search)
    {
        var text = search?.Trim();
        return string.IsNullOrEmpty(text) || item.Title.Contains(text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Every saved task as CSV (#6): a header, then one row per task in the default order. UTF-8 with a byte-order
    /// mark, so Excel reads non-English letters correctly; rows end in CRLF.
    /// </summary>
    public async Task<CsvExport> ExportCsvAsync()
    {
        var csv = new StringBuilder();
        AppendRow(csv, "Title", "Done", "Due date", "Tags", "Priority");
        foreach (var item in await GetAllAsync())
        {
            AppendRow(csv,
                item.Title,
                item.IsCompleted ? "Yes" : "No",
                item.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
                string.Join(", ", item.Tags.Select(t => t.Name)),
                item.Priority.ToString());
        }

        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        byte[] content = [.. encoding.GetPreamble(), .. encoding.GetBytes(csv.ToString())];
        var fileName = $"tasks-{clock.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.csv";
        return new CsvExport(fileName, content);
    }

    private static void AppendRow(StringBuilder csv, params string[] cells) =>
        csv.Append(string.Join(',', cells.Select(CsvCell))).Append("\r\n");

    // A value a spreadsheet would read as a formula gets a ' in front, so it shows as text. Then a value with a
    // comma, quote or line break is quoted, with inner quotes doubled.
    private static string CsvCell(string value)
    {
        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@')
        {
            value = "'" + value;
        }

        return value.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}
