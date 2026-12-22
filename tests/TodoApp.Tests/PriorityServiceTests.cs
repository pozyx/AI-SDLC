using TodoApp.Models;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>Service tests for task priority (#7), over a real in-memory database.</summary>
public sealed class PriorityServiceTests : IDisposable
{
    private readonly TestDb db = new();
    private readonly TodoService service;

    public PriorityServiceTests()
    {
        service = new TodoService(db, TimeProvider.System, new TodoChanges());
    }

    public void Dispose() => db.Dispose();

    private async Task<TodoPriority> StoredAsync(int id) =>
        (await service.GetAllAsync()).Single(t => t.Id == id).Priority;

    private static TodoItem Item(int id, string title, TodoPriority priority, bool done = false) =>
        new() { Id = id, Title = title, Priority = priority, IsCompleted = done };

    private List<string> Sorted(params TodoItem[] items) =>
        service.SortByPriority(items).Select(i => i.Title).ToList();

    // AC1
    [Fact]
    public async Task Add_WithoutPriority_StoresNormal()
    {
        var added = await service.AddAsync("Buy milk");

        Assert.Equal(TodoPriority.Normal, await StoredAsync(added.Id));
    }

    // AC2
    [Fact]
    public async Task Add_WithHigh_StoresHigh()
    {
        var added = await service.AddAsync("Pay rent", null, null, TodoPriority.High);

        Assert.Equal(TodoPriority.High, await StoredAsync(added.Id));
    }

    // AC3
    [Fact]
    public async Task SetPriority_ToLow_Persists()
    {
        var added = await service.AddAsync("Sort photos");

        await service.SetPriorityAsync(added.Id, TodoPriority.Low);

        Assert.Equal(TodoPriority.Low, await StoredAsync(added.Id));
    }

    // Edge case: unknown id
    [Fact]
    public async Task SetPriority_UnknownId_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SetPriorityAsync(999, TodoPriority.High));
    }

    // AC5
    [Fact]
    public void IsHighlighted_OnlyUnfinishedHigh_ReturnsTrue()
    {
        Assert.True(service.IsHighlighted(Item(1, "a", TodoPriority.High)));
        Assert.False(service.IsHighlighted(Item(2, "b", TodoPriority.Normal)));
        Assert.False(service.IsHighlighted(Item(3, "c", TodoPriority.Low)));
        Assert.False(service.IsHighlighted(Item(4, "d", TodoPriority.High, done: true)));
    }

    // AC9
    [Fact]
    public void SortByPriority_SamePriority_KeepsTodaysOrder()
    {
        var result = Sorted(
            Item(1, "Milk", TodoPriority.Normal), Item(2, "Rent", TodoPriority.High),
            Item(3, "Bread", TodoPriority.Normal), Item(4, "Tax", TodoPriority.High));

        Assert.Equal(["Rent", "Tax", "Milk", "Bread"], result);
    }

    // AC10
    [Fact]
    public void SortByPriority_FinishedTasks_ComeLastByPriority()
    {
        var result = Sorted(
            Item(1, "Old low", TodoPriority.Low, done: true), Item(2, "Old high", TodoPriority.High, done: true),
            Item(3, "Photos", TodoPriority.Low), Item(4, "Milk", TodoPriority.Normal));

        Assert.Equal(["Milk", "Photos", "Old high", "Old low"], result);
    }

    // Edge case: all same priority, none finished
    [Fact]
    public void SortByPriority_AllSameUnfinished_KeepsTodaysOrder()
    {
        var result = Sorted(
            Item(1, "A", TodoPriority.Normal), Item(2, "B", TodoPriority.Normal), Item(3, "C", TodoPriority.Normal));

        Assert.Equal(["A", "B", "C"], result);
    }
}
