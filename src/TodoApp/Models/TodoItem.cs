namespace TodoApp.Models;

public class TodoItem
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsCompleted { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Optional due date. A calendar date only; the time part is always 00:00.</summary>
    public DateTime? DueDate { get; set; }

    // TEMPORARY stub attribute: keeps the model unchanged until the AddTags migration exists. Remove in Step 2.
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public List<TodoTag> Tags { get; set; } = [];
}
