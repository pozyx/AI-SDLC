using TodoApp.Models;

namespace TodoApp.Services;

/// <summary>Text in each row's "+ tag" box, by task id (#37).</summary>
public class RowTagInputs
{
    public string this[int id]
    {
        get => throw new NotImplementedException();
        set => throw new NotImplementedException();
    }

    public void Typed(int id, string? text) => throw new NotImplementedException();

    public string Text(int id) => throw new NotImplementedException();

    public void Clear(int id) => throw new NotImplementedException();

    public void ShowTyped(int id) => throw new NotImplementedException();

    public TodoItem? FirstLost(IEnumerable<TodoItem> before, IEnumerable<TodoItem> after) =>
        throw new NotImplementedException();
}
