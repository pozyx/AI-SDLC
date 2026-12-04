using TodoApp.Services;

namespace TodoApp.Tests;

public sealed class TodoServiceTests : IDisposable
{
    private readonly TestDb db = new();
    private readonly TodoService service;

    public TodoServiceTests()
    {
        service = new TodoService(db, TimeProvider.System);
    }

    public void Dispose() => db.Dispose();

    [Fact]
    public async Task Add_StoresTaskAsIncomplete()
    {
        var added = await service.AddAsync("Buy milk");

        var all = await service.GetAllAsync();
        var item = Assert.Single(all);
        Assert.Equal(added.Id, item.Id);
        Assert.Equal("Buy milk", item.Title);
        Assert.False(item.IsCompleted);
    }

    [Fact]
    public async Task Add_RejectsEmptyTitle()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => service.AddAsync(""));
    }

    [Fact]
    public async Task Add_RejectsTitleOverMaxLength()
    {
        var tooLong = new string('x', TodoService.MaxTitleLength + 1);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AddAsync(tooLong));
    }

    [Fact]
    public async Task GetAll_ReturnsTasksInOrderAdded()
    {
        await service.AddAsync("First");
        await service.AddAsync("Second");
        await service.AddAsync("Third");

        var titles = (await service.GetAllAsync()).Select(t => t.Title);

        Assert.Equal(["First", "Second", "Third"], titles);
    }

    [Fact]
    public async Task SetCompleted_MarksAndUnmarksTask()
    {
        var item = await service.AddAsync("Walk the dog");

        await service.SetCompletedAsync(item.Id, true);
        Assert.True((await service.GetAllAsync()).Single().IsCompleted);

        await service.SetCompletedAsync(item.Id, false);
        Assert.False((await service.GetAllAsync()).Single().IsCompleted);
    }

    [Fact]
    public async Task SetCompleted_UnknownId_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SetCompletedAsync(999, true));
    }

    [Fact]
    public async Task Delete_RemovesTask()
    {
        var keep = await service.AddAsync("Keep");
        var remove = await service.AddAsync("Remove");

        await service.DeleteAsync(remove.Id);

        var item = Assert.Single(await service.GetAllAsync());
        Assert.Equal(keep.Id, item.Id);
    }

    [Fact]
    public async Task CountRemaining_CountsOnlyIncompleteTasks()
    {
        var a = await service.AddAsync("A");
        await service.AddAsync("B");
        await service.AddAsync("C");

        await service.SetCompletedAsync(a.Id, true);

        Assert.Equal(2, await service.CountRemainingAsync());
    }
}
