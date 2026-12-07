using TodoApp.Models;

namespace TodoApp.Services;

/// <summary>
/// The list's tag filter (#4): which tag is chosen and the rules for when it clears itself.
/// Kept out of Home.razor so the rules are unit-tested.
/// </summary>
public class TagFilter
{
    /// <summary>The chosen tag, or null when all tasks show.</summary>
    public string? Active { get; private set; }

    public void Choose(string tag) => Active = tag;

    public void Clear() => Active = null;

    /// <summary>Every tag used by at least one task, distinct and sorted.</summary>
    public IReadOnlyList<string> TagsInUse(IEnumerable<TodoItem> items) =>
        items.SelectMany(i => i.Tags).Select(g => g.Name).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

    /// <summary>The tasks to show, in their original order.</summary>
    public IEnumerable<TodoItem> Apply(IEnumerable<TodoItem> items) =>
        Active is null ? items : items.Where(i => HasActiveTag(i));

    /// <summary>Call after a tag is removed or a task deleted: clears the filter when no task has its tag anymore.</summary>
    public void Reconcile(IEnumerable<TodoItem> items)
    {
        if (Active is not null && !items.Any(HasActiveTag))
        {
            Clear();
        }
    }

    /// <summary>Call after a task is added: clears the filter when the new task wouldn't show.</summary>
    public void OnAdded(TodoItem item)
    {
        if (Active is not null && !HasActiveTag(item))
        {
            Clear();
        }
    }

    private bool HasActiveTag(TodoItem item) => item.Tags.Any(g => g.Name == Active);
}
