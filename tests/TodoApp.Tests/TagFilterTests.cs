using TodoApp.Models;
using TodoApp.Services;

namespace TodoApp.Tests;

public class TagFilterTests
{
    private static TodoItem Item(string title, params string[] tags) =>
        new() { Title = title, Tags = [.. tags.Select(t => new TodoTag { Name = t })] };

    // AC9
    [Fact]
    public void TagsInUse_SeveralTasks_ReturnsDistinctSorted()
    {
        var items = new[] { Item("a", "work"), Item("b", "home", "work"), Item("c") };

        Assert.Equal(["home", "work"], new TagFilter().TagsInUse(items));
    }

    // AC17
    [Fact]
    public void TagsInUse_NoTags_ReturnsEmpty()
    {
        Assert.Empty(new TagFilter().TagsInUse([Item("a"), Item("b")]));
    }

    // AC10: only tasks with the tag, order kept
    [Fact]
    public void Apply_ActiveTag_ReturnsOnlyTasksWithTagInOrder()
    {
        var a = Item("a", "home");
        var b = Item("b", "work");
        var c = Item("c", "home");
        var filter = new TagFilter();
        filter.Choose("home");

        Assert.Equal([a, c], filter.Apply([a, b, c]));
    }

    // AC11
    [Fact]
    public void Apply_AfterClear_ReturnsAll()
    {
        var items = new[] { Item("a", "home"), Item("b") };
        var filter = new TagFilter();
        filter.Choose("home");

        filter.Clear();

        Assert.Null(filter.Active);
        Assert.Equal(items, filter.Apply(items));
    }

    // AC12/AC13: active tag no longer used
    [Fact]
    public void Reconcile_ActiveTagNoLongerInUse_ClearsFilter()
    {
        var filter = new TagFilter();
        filter.Choose("home");

        filter.Reconcile([Item("a", "work"), Item("b")]);

        Assert.Null(filter.Active);
    }

    [Fact]
    public void Reconcile_ActiveTagStillInUse_KeepsFilter()
    {
        var filter = new TagFilter();
        filter.Choose("home");

        filter.Reconcile([Item("a", "home")]);

        Assert.Equal("home", filter.Active);
    }

    // AC14
    [Fact]
    public void OnAdded_WithoutActiveTag_ClearsFilter()
    {
        var filter = new TagFilter();
        filter.Choose("home");

        filter.OnAdded(Item("new", "work"));

        Assert.Null(filter.Active);
    }

    // AC15
    [Fact]
    public void OnAdded_WithActiveTag_KeepsFilter()
    {
        var filter = new TagFilter();
        filter.Choose("home");

        filter.OnAdded(Item("new", "home", "work"));

        Assert.Equal("home", filter.Active);
    }
}
