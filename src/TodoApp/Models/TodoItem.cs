namespace TodoApp.Models;

public class TodoItem
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsCompleted { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Optional due date. A calendar date only; the time part is always 00:00.</summary>
    public DateTime? DueDate { get; set; }

    public TodoPriority Priority { get; set; }

    /// <summary>The task's tags, in normal form (see <c>TodoService.ParseTags</c>). Empty when it has none.</summary>
    public List<TodoTag> Tags { get; set; } = [];
}
