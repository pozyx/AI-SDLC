---
paths:
  - "src/TodoApp/Data/**"
  - "src/TodoApp/Models/**"
  - "src/TodoApp/Migrations/**"
  - "src/TodoApp/Program.cs"
---

# Data layer and migrations

- EF Core packages stay on **10.0.x**. EF Core 11 targets .NET 11 only; the SDK is pinned in `global.json`.
- Schema changes go through migrations, never `EnsureCreated`. `Program.cs` runs `Database.Migrate()` on startup.
  - `dotnet tool restore` (once), then `dotnet tool run dotnet-ef migrations add <Name> --project src/TodoApp`
  - A test-first stub never changes an entity, `TodoDbContext` or a migration: a new mapped property without its
    migration breaks every database test. A test that needs a schema change waits for the entity and its migration.
- Services take `IDbContextFactory<TodoDbContext>` and create a short-lived context per call: Blazor Server
  circuits are long-lived, so a scoped DbContext would be held too long.
- Get time from the injected `TimeProvider`, never `DateTime.Now`/`UtcNow`, so tests can control the clock.
