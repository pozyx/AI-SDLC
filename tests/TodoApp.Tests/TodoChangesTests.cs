using TodoApp.Models;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>Announcing saved changes to other tabs (#37): two services on one database and one TodoChanges.</summary>
public sealed class TodoChangesTests : IDisposable
{
    private readonly TestDb db = new();
    private readonly TodoChanges changes = new();
    private readonly TodoService own;
    private readonly TodoService other;

    public TodoChangesTests()
    {
        own = new TodoService(db, TimeProvider.System, changes);
        other = new TodoService(db, TimeProvider.System, changes);
    }

    public void Dispose() => db.Dispose();

    // AC1-AC6: each kind of change is announced to the other tabs, not to the tab that made it
    [Theory]
    [InlineData("Add")]
    [InlineData("AddTags")]
    [InlineData("RemoveTag")]
    [InlineData("SetCompleted")]
    [InlineData("SetDueDate")]
    [InlineData("SetPriority")]
    [InlineData("Delete")]
    public async Task OnChangedElsewhere_EachSave_NotifiesOtherServiceOnly(string save)
    {
        var item = await own.AddAsync("Buy milk", null, "home");
        var ownCalls = 0;
        var otherCalls = 0;
        using var ownSubscription = own.OnChangedElsewhere(() => ownCalls++);
        using var otherSubscription = other.OnChangedElsewhere(() => otherCalls++);

        await (save switch
        {
            "Add" => own.AddAsync("Pay rent"),
            "AddTags" => own.AddTagsAsync(item.Id, "work"),
            "RemoveTag" => own.RemoveTagAsync(item.Id, "home"),
            "SetCompleted" => own.SetCompletedAsync(item.Id, true),
            "SetDueDate" => own.SetDueDateAsync(item.Id, new DateTime(2026, 12, 24)),
            "SetPriority" => own.SetPriorityAsync(item.Id, TodoPriority.High),
            "Delete" => own.DeleteAsync(item.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(save)),
        });

        Assert.Equal(1, otherCalls);
        Assert.Equal(0, ownCalls);
    }

    // AC22: a refused change, or one that changes no row, is announced to nobody
    [Fact]
    public async Task OnChangedElsewhere_NothingSaved_NotCalled()
    {
        var item = await own.AddAsync("Buy milk", null, "home");
        var gone = await own.AddAsync("Gone");
        await own.DeleteAsync(gone.Id);
        var calls = 0;
        using var subscription = other.OnChangedElsewhere(() => calls++);

        await Assert.ThrowsAsync<ArgumentException>(() => own.AddAsync(" "));
        await Assert.ThrowsAsync<ArgumentException>(() => own.AddAsync("Task", null, new string('a', 31)));
        await Assert.ThrowsAsync<ArgumentException>(() => own.AddTagsAsync(item.Id, new string('a', 31)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => own.SetCompletedAsync(gone.Id, true));
        await own.DeleteAsync(gone.Id);
        await own.RemoveTagAsync(item.Id, "nope");
        await own.AddTagsAsync(item.Id, "home");
        await own.AddTagsAsync(item.Id, " ");
        await own.SetPriorityAsync(item.Id, TodoPriority.Normal);

        Assert.Equal(0, calls);
    }

    // AC20: a closed tab is no longer called
    [Fact]
    public async Task Publish_AfterDispose_NotCalled()
    {
        var sources = new List<object>();
        var elsewhere = 0;
        var subscription = changes.Subscribe(sources.Add);
        var otherSubscription = other.OnChangedElsewhere(() => elsewhere++);
        var source = new object();
        changes.Publish(source);
        Assert.Same(source, Assert.Single(sources));
        Assert.Equal(1, elsewhere);

        subscription.Dispose();
        otherSubscription.Dispose();
        await own.AddAsync("Buy milk");
        changes.Publish(source);

        Assert.Single(sources);
        Assert.Equal(1, elsewhere);
    }

    // A failing tab stops neither the other tabs nor the save
    [Fact]
    public async Task Publish_SubscriberThrows_OthersCalledAndSaveSucceeds()
    {
        var calls = 0;
        using var before = changes.Subscribe(_ => calls++);
        using var failing = changes.Subscribe(_ => throw new InvalidOperationException("broken tab"));
        using var after = changes.Subscribe(_ => calls++);

        await own.AddAsync("Buy milk");

        Assert.Equal(2, calls);
        Assert.Equal("Buy milk", Assert.Single(await other.GetAllAsync()).Title);
    }
}
