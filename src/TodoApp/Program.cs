using Microsoft.EntityFrameworkCore;
using TodoApp.Components;
using TodoApp.Data;
using TodoApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<TodoDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Todos")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TodoChanges>();
builder.Services.AddSingleton<ITodoService, TodoService>();

var app = builder.Build();

// Apply any pending EF Core migrations so the SQLite file is always up to date.
using (var scope = app.Services.CreateScope())
{
    var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<TodoDbContext>>();
    using var db = dbFactory.CreateDbContext();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();

// CSV export (#6): the page links here with a download link; all rules are in the service.
app.MapGet("/export.csv", async (ITodoService todos) =>
{
    var export = await todos.ExportCsvAsync();
    return Results.File(export.Content, "text/csv", export.FileName);
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
