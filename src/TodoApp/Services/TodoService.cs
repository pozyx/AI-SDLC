using Microsoft.EntityFrameworkCore;
using TodoApp.Data;
using TodoApp.Models;

namespace TodoApp.Services;

public class TodoService(IDbContextFactory<TodoDbContext> dbFactory, TimeProvider clock) : ITodoService
{
    public const int MaxTitleLength = 200;
    public const int MaxTagLength = 30;

    public static IReadOnlyList<string> ParseTags(string? input) => throw new NotImplementedException();

    public Task AddTagsAsync(int id, string tags) => throw new NotImplementedException();

    public Task RemoveTagAsync(int id, string tag) => throw new NotImplementedException();

    public async Task<IReadOnlyList<TodoItem>> GetAllAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Todos
            .AsNoTracking()
            .OrderBy(t => t.CreatedAt)
            .ThenBy(t => t.Id)
            .ToListAsync();
    }

    public async Task<TodoItem> AddAsync(string title, DateTime? dueDate = null, string? tags = null)
    {
        if (string.IsNullOrEmpty(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        if (title.Length > MaxTitleLength)
        {
            throw new ArgumentException($"Title must be at most {MaxTitleLength} characters.", nameof(title));
        }

        var item = new TodoItem
        {
            Title = title,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
            DueDate = dueDate?.Date,
        };

        await using var db = await dbFactory.CreateDbContextAsync();
        db.Todos.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    public async Task SetCompletedAsync(int id, bool isCompleted)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var item = await db.Todos.FindAsync(id)
            ?? throw new KeyNotFoundException($"Todo {id} not found.");
        item.IsCompleted = isCompleted;
        await db.SaveChangesAsync();
    }

    public async Task SetDueDateAsync(int id, DateTime? dueDate)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var item = await db.Todos.FindAsync(id)
            ?? throw new KeyNotFoundException($"Todo {id} not found.");
        item.DueDate = dueDate?.Date;
        await db.SaveChangesAsync();
    }

    // Compare calendar dates, not moments: a task due today isn't overdue until tomorrow starts.
    public bool IsOverdue(TodoItem item) =>
        !item.IsCompleted && item.DueDate?.Date < clock.GetLocalNow().Date;

    public TimeSpan TimeUntilNextDay()
    {
        var now = clock.GetLocalNow();
        return now.Date.AddDays(1) - now.DateTime;
    }

    public async Task DeleteAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.Todos.Where(t => t.Id == id).ExecuteDeleteAsync();
    }

    public async Task<int> CountRemainingAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Todos.CountAsync(t => !t.IsCompleted);
    }
}
