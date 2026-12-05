using TodoApp.Models;

namespace TodoApp.Services;

public interface ITodoService
{
    Task<IReadOnlyList<TodoItem>> GetAllAsync();

    Task<TodoItem> AddAsync(string title, DateTime? dueDate = null);

    Task SetCompletedAsync(int id, bool isCompleted);

    /// <summary>Sets the due date (date only), or clears it when <paramref name="dueDate"/> is null.</summary>
    Task SetDueDateAsync(int id, DateTime? dueDate);

    /// <summary>True when the task isn't done and its due date has passed.</summary>
    bool IsOverdue(TodoItem item);

    Task DeleteAsync(int id);

    Task<int> CountRemainingAsync();
}
