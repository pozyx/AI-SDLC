using TodoApp.Services;

namespace TodoApp.Tests;

public sealed class TagServiceTests : IDisposable
{
    private readonly TestDb db = new();
    private readonly TodoService service;

    public TagServiceTests()
    {
        service = new TodoService(db, TimeProvider.System);
    }

    public void Dispose() => db.Dispose();

    private async Task<IReadOnlyList<string>> TagsOfAsync(int id) =>
        (await service.GetAllAsync()).Single(t => t.Id == id).Tags.Select(g => g.Name).ToList();

    // AC1: empty Tags box
    [Fact]
    public async Task Add_WithoutTags_StoresNoTags()
    {
        var added = await service.AddAsync("Task", null, "");

        Assert.Empty(await TagsOfAsync(added.Id));
    }

    // AC2: tags `home, garden` are saved as garden and home
    [Fact]
    public async Task Add_WithCommaSeparatedTags_StoresEachTagSorted()
    {
        var added = await service.AddAsync("Task", null, "home, garden");

        Assert.Equal(["garden", "home"], await TagsOfAsync(added.Id));
    }

    // AC3: trim, collapse spaces, lower-case
    [Fact]
    public void ParseTags_MixedCaseAndSpaces_NormalisesToOneForm()
    {
        var tags = TodoService.ParseTags("  Home ,HOME, big   job");

        Assert.Equal(["big job", "home"], tags);
    }

    // AC4: empty entries ignored
    [Fact]
    public void ParseTags_EmptyEntries_AreIgnored()
    {
        Assert.Equal(["home"], TodoService.ParseTags("home,, ,"));
    }

    // AC4 edge: null and whitespace-only input give no tags
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ParseTags_NullOrBlank_ReturnsEmpty(string? input)
    {
        Assert.Empty(TodoService.ParseTags(input));
    }

    // Edge: a tag at exactly the limit is fine
    [Fact]
    public void ParseTags_ExactlyMaxLength_IsAccepted()
    {
        var tag = new string('a', TodoService.MaxTagLength);

        Assert.Equal([tag], TodoService.ParseTags(tag));
    }

    // AC5: too long tag (length measured after normalising)
    [Fact]
    public void ParseTags_LongerThanMax_Throws()
    {
        Assert.Throws<ArgumentException>(() => TodoService.ParseTags(new string('a', TodoService.MaxTagLength + 1)));
    }

    // AC5: nothing is saved, neither task nor tags
    [Fact]
    public async Task Add_TagLongerThan30_ThrowsAndSavesNothing()
    {
        var tooLong = new string('a', TodoService.MaxTagLength + 1);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AddAsync("Task", null, $"home, {tooLong}"));

        Assert.Empty(await service.GetAllAsync());
    }

    // Edge: invalid title fails as today, whatever is in the Tags box
    [Fact]
    public async Task Add_InvalidTitleWithTags_ThrowsAndSavesNothing()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => service.AddAsync("", null, "home"));

        Assert.Empty(await service.GetAllAsync());
    }

    // AC6: tag added to an existing task survives reload (a fresh context via GetAllAsync)
    [Fact]
    public async Task AddTags_ToExistingTask_PersistsAfterReload()
    {
        var added = await service.AddAsync("Task");

        await service.AddTagsAsync(added.Id, "home");

        Assert.Equal(["home"], await TagsOfAsync(added.Id));
    }

    // AC7: same tag, different case, stays once
    [Fact]
    public async Task AddTags_SameTagDifferentCase_KeepsOneTag()
    {
        var added = await service.AddAsync("Task", null, "home");

        await service.AddTagsAsync(added.Id, "Home");

        Assert.Equal(["home"], await TagsOfAsync(added.Id));
    }

    // Edge: a comma in the row box splits into several tags
    [Fact]
    public async Task AddTags_WithComma_AddsSeveralTags()
    {
        var added = await service.AddAsync("Task");

        await service.AddTagsAsync(added.Id, "work, home");

        Assert.Equal(["home", "work"], await TagsOfAsync(added.Id));
    }

    // Edge: too-long tag on an existing task is rejected and nothing is added
    [Fact]
    public async Task AddTags_TagLongerThan30_ThrowsAndAddsNothing()
    {
        var added = await service.AddAsync("Task", null, "home");

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.AddTagsAsync(added.Id, "ok, " + new string('a', 31)));

        Assert.Equal(["home"], await TagsOfAsync(added.Id));
    }

    // AC8: remove one, others stay after reload
    [Fact]
    public async Task RemoveTag_OneOfSeveral_KeepsTheOthersAfterReload()
    {
        var added = await service.AddAsync("Task", null, "home, garden, work");

        await service.RemoveTagAsync(added.Id, "garden");

        Assert.Equal(["home", "work"], await TagsOfAsync(added.Id));
    }

    // Unknown id
    [Fact]
    public async Task AddTags_UnknownId_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.AddTagsAsync(999, "home"));
    }

    // Edge: deleting a task removes its tags with it
    [Fact]
    public async Task DeleteTask_WithTags_RemovesItsTags()
    {
        var added = await service.AddAsync("Task", null, "home, work");

        await service.DeleteAsync(added.Id);

        await using var ctx = db.CreateDbContext();
        Assert.Equal(0, ctx.Set<TodoApp.Models.TodoTag>().Count());
    }
}
