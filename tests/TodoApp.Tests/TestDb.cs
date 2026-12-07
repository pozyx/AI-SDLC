using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TodoApp.Data;

namespace TodoApp.Tests;

/// <summary>
/// A real SQLite database held in memory. The connection stays open for the
/// lifetime of the test, because an in-memory SQLite database disappears when
/// its last connection closes.
/// </summary>
public sealed class TestDb : IDbContextFactory<TodoDbContext>, IDisposable
{
    private readonly SqliteConnection connection;
    private readonly DbContextOptions<TodoDbContext> options;

    public TestDb(params IInterceptor[] interceptors)
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        options = new DbContextOptionsBuilder<TodoDbContext>().UseSqlite(connection).AddInterceptors(interceptors).Options;
        using var db = CreateDbContext();
        db.Database.Migrate();
    }

    public TodoDbContext CreateDbContext() => new(options);

    public void Dispose() => connection.Dispose();
}
