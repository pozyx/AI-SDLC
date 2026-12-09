namespace TodoApp.Models;

/// <summary>
/// How important a task is. Stored as these numbers, so don't change them: Normal is 0 so that it's the default,
/// also for tasks from before priorities existed (#7).
/// </summary>
public enum TodoPriority
{
    Low = -1,
    Normal = 0,
    High = 1,
}
