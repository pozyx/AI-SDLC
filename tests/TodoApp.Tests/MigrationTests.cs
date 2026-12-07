using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TodoApp.Data;

namespace TodoApp.Tests;

public class MigrationTests
{
    [Fact]
    public async Task Migration_ExistingTasks_LoadWithNoDueDate()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<TodoDbContext>().UseSqlite(connection).Options;

        // A database as it was before due dates existed, with one task in it.
        await using (var db = new TodoDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("20261203173224_InitialCreate");
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO Todos (Title, IsCompleted, CreatedAt) VALUES ('Old task', 0, '2026-12-01 10:00:00')");
        }

        await using (var db = new TodoDbContext(options))
        {
            await db.Database.MigrateAsync();
            var item = Assert.Single(await db.Todos.ToListAsync());
            Assert.Equal("Old task", item.Title);
            Assert.Null(item.DueDate);
        }
    }

    // AC18
    [Fact]
    public async Task Migration_ExistingTasks_LoadWithNoTags()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<TodoDbContext>().UseSqlite(connection).Options;

        // A database as it was before tags existed, with one task in it.
        await using (var db = new TodoDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("20261205184119_AddDueDate");
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO Todos (Title, IsCompleted, CreatedAt) VALUES ('Old task', 0, '2026-12-01 10:00:00')");
        }

        await using (var db = new TodoDbContext(options))
        {
            await db.Database.MigrateAsync();
            var item = Assert.Single(await db.Todos.Include(t => t.Tags).ToListAsync());
            Assert.Equal("Old task", item.Title);
            Assert.Empty(item.Tags);
        }
    }
}
