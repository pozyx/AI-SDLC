using TodoApp.Models;

namespace TodoApp.Services;

public interface ITodoService
{
    Task<IReadOnlyList<TodoItem>> GetAllAsync();

    Task<TodoItem> AddAsync(string title);

    Task SetCompletedAsync(int id, bool isCompleted);

    Task DeleteAsync(int id);

    Task<int> CountRemainingAsync();
}
