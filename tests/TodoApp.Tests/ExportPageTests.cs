using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Components.Pages;
using TodoApp.Models;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>
/// Page tests for the Export CSV link (#6). The link is a plain download link, so the page can't change when it
/// is used: it has no click handler and its href carries nothing from the page.
/// </summary>
public sealed class ExportPageTests : IDisposable
{
    private readonly TestDb db = new();
    private readonly BunitContext ctx = new();
    private readonly TodoService service;

    public ExportPageTests()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        service = new TodoService(db, clock, new TodoChanges());
        ctx.Services.AddSingleton<ITodoService>(service);
        ctx.Services.AddSingleton<TimeProvider>(clock);
    }

    public void Dispose()
    {
        ctx.Dispose();
        db.Dispose();
    }

    private IRenderedComponent<Home> RenderHome()
    {
        var page = ctx.Render<Home>();
        page.WaitForState(() => page.FindAll(".todo-list, .todo-empty").Count > 0);
        return page;
    }

    private static IElement ExportLink(IRenderedComponent<Home> page) => page.Find("a.todo-export");

    private static void AssertPlainDownloadLink(IRenderedComponent<Home> page)
    {
        var link = ExportLink(page);
        Assert.Equal("export.csv", link.GetAttribute("href"));
        Assert.True(link.HasAttribute("download"));
        Assert.Equal("Export CSV", link.TextContent.Trim());
        Assert.Throws<MissingEventHandlerException>(() => link.Click());
    }

    // AC2
    [Fact]
    public void EmptyList_ShowsExportLink()
    {
        var page = RenderHome();

        AssertPlainDownloadLink(page);
    }

    // AC1
    [Fact]
    public async Task WithTasks_ExportLinkIsPlainDownloadLinkAfterSortButton()
    {
        await service.AddAsync("Buy milk");
        var page = RenderHome();

        AssertPlainDownloadLink(page);
        // The element right after the Sort by priority button. (bUnit wraps found elements, so comparing
        // positions of two separately found elements isn't reliable.)
        var next = page.Find("button.todo-sort").NextElementSibling;
        Assert.True(next is not null && next.ClassList.Contains("todo-export"),
            "The export link should come right after the Sort by priority button.");
    }

    // AC3
    [Fact]
    public async Task TagFilterAndSearchSet_ExportHrefStillExactlyExportCsv()
    {
        await service.AddAsync("Walk dog", null, "home");
        await service.AddAsync("Buy milk", null, "shop");
        var page = RenderHome();
        await page.FindAll(".todo-filter button").Single(b => b.TextContent.Trim() == "home").ClickAsync(new());
        await page.Find("input.todo-search").InputAsync(new() { Value = "walk" });

        AssertPlainDownloadLink(page);
    }

    // AC4
    [Fact]
    public async Task SortByPriorityOn_ExportHrefStillExactlyExportCsv()
    {
        await service.AddAsync("Read book", priority: TodoPriority.Low);
        await service.AddAsync("Fix sink", priority: TodoPriority.High);
        var page = RenderHome();
        await page.Find("button.todo-sort").ClickAsync(new());
        Assert.Equal("true", page.Find("button.todo-sort").GetAttribute("aria-pressed"));

        AssertPlainDownloadLink(page);
    }

    // AC11
    [Fact]
    public async Task SearchFilterSortAndMessageSet_ExportLinkHasNoHandlerAndPageUnchanged()
    {
        await service.AddAsync("Buy milk", null, "home");
        var done = await service.AddAsync("Milk shake", null, "home");
        await service.SetCompletedAsync(done.Id, true);
        await service.AddAsync("Walk dog", null, "garden");
        var page = RenderHome();
        await page.FindAll(".todo-filter button").Single(b => b.TextContent.Trim() == "home").ClickAsync(new());
        await page.Find("input.todo-search").InputAsync(new() { Value = "milk" });
        await page.Find("button.todo-sort").ClickAsync(new());
        await page.Find("form.todo-add").SubmitAsync(EventArgs.Empty); // empty title
        Assert.Equal("Title is required.", page.Find(".todo-error").TextContent.Trim());
        var before = page.Find("main.todo").InnerHtml;
        var remaining = page.Find(".todo-remaining").TextContent;

        AssertPlainDownloadLink(page);

        Assert.Equal("2 remaining", remaining.Trim());
        Assert.Equal(before, page.Find("main.todo").InnerHtml);
        Assert.Equal("Title is required.", page.Find(".todo-error").TextContent.Trim());
    }
}
