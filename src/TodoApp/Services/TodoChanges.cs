namespace TodoApp.Services;

/// <summary>
/// Tells every open tab that a change was saved (#37). One instance for the whole app; it says that something
/// changed, not what, so a tab re-reads the list.
/// </summary>
public sealed class TodoChanges(ILogger<TodoChanges>? logger = null)
{
    private readonly Lock gate = new();
    private readonly List<Subscription> subscriptions = [];

    /// <summary>Calls <paramref name="handler"/> with the source of each change, until the result is disposed.</summary>
    public IDisposable Subscribe(Action<object> handler)
    {
        var subscription = new Subscription(this, handler);
        lock (gate)
        {
            subscriptions.Add(subscription);
        }

        return subscription;
    }

    /// <summary>Never throws: the change is already saved, and a tab that fails mustn't stop the others.</summary>
    public void Publish(object source)
    {
        Subscription[] current;
        lock (gate)
        {
            current = [.. subscriptions];
        }

        // Outside the lock, so a handler can subscribe or unsubscribe.
        foreach (var subscription in current)
        {
            try
            {
                subscription.Handler(source);
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "A tab could not be told about a change.");
            }
        }
    }

    private void Remove(Subscription subscription)
    {
        lock (gate)
        {
            subscriptions.Remove(subscription);
        }
    }

    private sealed class Subscription(TodoChanges owner, Action<object> handler) : IDisposable
    {
        public Action<object> Handler => handler;

        public void Dispose() => owner.Remove(this);
    }
}
