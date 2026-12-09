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

    // AC21
    [Fact]
    public async Task Migration_ExistingTasks_AreNormalAndKeepTheirData()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<TodoDbContext>().UseSqlite(connection).Options;

        // A database as it was before priorities existed, with a finished, dated and tagged task.
        await using (var db = new TodoDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync("20261207224250_AddTags");
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO Todos (Id, Title, IsCompleted, CreatedAt, DueDate) VALUES (1, 'Old task', 1, '2026-12-01 10:00:00', '2026-12-24 00:00:00')");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO TodoTags (TodoItemId, Name) VALUES (1, 'home')");
        }

        await using (var db = new TodoDbContext(options))
        {
            await db.Database.MigrateAsync();
            var item = Assert.Single(await db.Todos.Include(t => t.Tags).ToListAsync());
            Assert.Equal(TodoApp.Models.TodoPriority.Normal, item.Priority);
            Assert.Equal("Old task", item.Title);
            Assert.True(item.IsCompleted);
            Assert.Equal(new DateTime(2026, 12, 24), item.DueDate);
            Assert.Equal(["home"], item.Tags.Select(t => t.Name).ToList());
        }
    }
}
