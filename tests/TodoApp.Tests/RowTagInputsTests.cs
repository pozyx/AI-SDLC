using TodoApp.Models;
using TodoApp.Services;

namespace TodoApp.Tests;

/// <summary>Which deleted task with typed tag text the page's message names (#37).</summary>
public class RowTagInputsTests
{
    private static readonly TodoItem Milk = new() { Id = 1, Title = "Buy milk" };
    private static readonly TodoItem Mum = new() { Id = 2, Title = "Call mum" };
    private static readonly TodoItem Rent = new() { Id = 3, Title = "Pay rent" };

    private readonly RowTagInputs inputs = new();

    // Edge case: several deleted tasks with typed text, learnt of together: the highest in the default order
    [Fact]
    public void FirstLost_SeveralGoneWithText_ReturnsFirstInListOrder()
    {
        inputs.Typed(Rent.Id, "home");
        inputs.Typed(Mum.Id, "work");

        var lost = inputs.FirstLost([Milk, Mum, Rent], [Milk]);

        Assert.Equal(Mum.Id, lost?.Id);
    }

    // Edge case: only spaces counts as no text
    [Fact]
    public void FirstLost_OnlyWhitespaceTyped_SkipsThatTask()
    {
        inputs.Typed(Milk.Id, "   ");

        Assert.Null(inputs.FirstLost([Milk, Mum], [Mum]));

        inputs.Typed(Mum.Id, "work");
        Assert.Equal(Mum.Id, inputs.FirstLost([Milk, Mum], [])?.Id);
    }

    // AC2, AC9: a gone task without text, or text on a task that still exists, is not lost
    [Fact]
    public void FirstLost_NoTextOnGoneTask_ReturnsNull()
    {
        inputs.Typed(Mum.Id, "work");

        Assert.Null(inputs.FirstLost([Milk, Mum], [Mum]));
    }

    // AC9: a keystroke never changes what the box renders; writing it back would lose letters (#4)
    [Fact]
    public void Typed_KeepsRenderedValue_UntilShowTyped()
    {
        inputs[Milk.Id] = "wo";
        inputs.Typed(Milk.Id, "work");

        Assert.Equal("wo", inputs[Milk.Id]);
        Assert.Equal("work", inputs.Text(Milk.Id));

        inputs.ShowTyped(Milk.Id);
        Assert.Equal("work", inputs[Milk.Id]);
    }

    // The change event sets both values; Clear empties both, for that task only
    [Fact]
    public void Clear_AfterChange_EmptiesOnlyThatTask()
    {
        inputs[Milk.Id] = "work";
        inputs[Mum.Id] = "family";
        Assert.Equal("work", inputs.Text(Milk.Id));

        inputs.Clear(Milk.Id);

        Assert.Equal(string.Empty, inputs[Milk.Id]);
        Assert.Equal(string.Empty, inputs.Text(Milk.Id));
        Assert.Equal("family", inputs.Text(Mum.Id));
    }
}
