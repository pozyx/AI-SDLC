using TodoApp.Models;

namespace TodoApp.Services;

/// <summary>
/// Text in each row's "+ tag" box, by task id, until Enter is pressed (#37). Two values per box: what the user has
/// typed, and what the page renders. A keystroke changes only the first: rendering it back would overwrite letters
/// typed during the Blazor Server round trip (#4). Kept out of Home.razor so the rules are unit-tested.
/// </summary>
public class RowTagInputs
{
    private readonly Dictionary<int, string> rendered = [];
    private readonly Dictionary<int, string> typed = [];

    /// <summary>What the box renders. Setting it (the browser's change event) sets the typed text too.</summary>
    public string this[int id]
    {
        get => rendered.GetValueOrDefault(id) ?? string.Empty;
        set => rendered[id] = typed[id] = value;
    }

    /// <summary>Records a keystroke; the rendered value stays.</summary>
    public void Typed(int id, string? text) => typed[id] = text ?? string.Empty;

    /// <summary>What the user has typed so far.</summary>
    public string Text(int id) => typed.GetValueOrDefault(id) ?? string.Empty;

    public void Clear(int id)
    {
        rendered.Remove(id);
        typed.Remove(id);
    }

    /// <summary>Makes the box render the typed text. Only when the user isn't typing in it.</summary>
    public void ShowTyped(int id) => rendered[id] = Text(id);

    /// <summary>The first task that is gone from the list while it had typed text; only whitespace counts as none.</summary>
    public TodoItem? FirstLost(IEnumerable<TodoItem> before, IEnumerable<TodoItem> after)
    {
        var remaining = after.Select(i => i.Id).ToHashSet();
        return before.FirstOrDefault(i => !remaining.Contains(i.Id) && !string.IsNullOrWhiteSpace(Text(i.Id)));
    }
}
