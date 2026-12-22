using TodoApp.Models;

namespace TodoApp.Services;

public interface ITodoService
{
    Task<IReadOnlyList<TodoItem>> GetAllAsync();

    Task<TodoItem> AddAsync(
        string title, DateTime? dueDate = null, string? tags = null, TodoPriority priority = TodoPriority.Normal);

    Task AddTagsAsync(int id, string tags);

    Task RemoveTagAsync(int id, string tag);

    Task SetCompletedAsync(int id, bool isCompleted);

    /// <summary>Sets the due date (date only), or clears it when <paramref name="dueDate"/> is null.</summary>
    Task SetDueDateAsync(int id, DateTime? dueDate);

    Task SetPriorityAsync(int id, TodoPriority priority);

    /// <summary>Unfinished tasks first, then finished; within each, high, normal, low. Ties keep the incoming order.</summary>
    IEnumerable<TodoItem> SortByPriority(IEnumerable<TodoItem> items);

    /// <summary>True for a high task that isn't finished.</summary>
    bool IsHighlighted(TodoItem item);

    /// <summary>True when the task isn't done and its due date has passed.</summary>
    bool IsOverdue(TodoItem item);

    /// <summary>Time left until the next local midnight, when overdue status can change.</summary>
    TimeSpan TimeUntilNextDay();

    Task DeleteAsync(int id);

    /// <summary>Calls <paramref name="handler"/> after a change saved by another instance, until disposed (#37).</summary>
    IDisposable OnChangedElsewhere(Action handler);

    Task<int> CountRemainingAsync();

    /// <summary>Every saved task as a CSV file, in the default order (#6).</summary>
    Task<CsvExport> ExportCsvAsync();

    /// <summary>True when the title contains the trimmed search text (case ignored, matched literally); empty search matches all.</summary>
    bool MatchesSearch(TodoItem item, string? search);
}
