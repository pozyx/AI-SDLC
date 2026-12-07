namespace TodoApp.Models;

public class TodoTag
{
    public int Id { get; set; }

    public int TodoItemId { get; set; }

    public string Name { get; set; } = string.Empty;
}
