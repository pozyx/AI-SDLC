using TodoApp.Models;

namespace TodoApp.Services;

public class TagFilter
{
    public string? Active { get; private set; }

    public void Choose(string tag) => throw new NotImplementedException();

    public void Clear() => throw new NotImplementedException();

    public IReadOnlyList<string> TagsInUse(IEnumerable<TodoItem> items) => throw new NotImplementedException();

    public IEnumerable<TodoItem> Apply(IEnumerable<TodoItem> items) => throw new NotImplementedException();

    public void Reconcile(IEnumerable<TodoItem> items) => throw new NotImplementedException();

    public void OnAdded(TodoItem item) => throw new NotImplementedException();
}
