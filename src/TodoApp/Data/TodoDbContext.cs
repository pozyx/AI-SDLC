using Microsoft.EntityFrameworkCore;
using TodoApp.Models;

namespace TodoApp.Data;

public class TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)
{
    public DbSet<TodoItem> Todos => Set<TodoItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TodoItem>(e =>
        {
            e.Property(t => t.Title).IsRequired().HasMaxLength(200);
            e.HasMany(t => t.Tags).WithOne().HasForeignKey(g => g.TodoItemId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TodoTag>(e =>
        {
            e.ToTable("TodoTags");
            e.Property(g => g.Name).IsRequired().HasMaxLength(30);
            // A tag at most once per task, enforced by the database too.
            e.HasIndex(g => new { g.TodoItemId, g.Name }).IsUnique();
        });
    }
}
