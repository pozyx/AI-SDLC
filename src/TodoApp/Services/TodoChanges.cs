namespace TodoApp.Services;

/// <summary>Tells every open tab that a change was saved (#37).</summary>
public sealed class TodoChanges(ILogger<TodoChanges>? logger = null)
{
    public IDisposable Subscribe(Action<object> handler) => throw new NotImplementedException();

    public void Publish(object source) => throw new NotImplementedException();
}
