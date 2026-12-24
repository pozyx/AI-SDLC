using System.Text.RegularExpressions;

namespace TodoApp.Tests;

// bUnit renders markup without CSS, so cursors can only be checked on the stylesheet text.
// This is a plain text parse, not a CSS engine: it does not see a later rule that overrides the cursor.
public class StylesheetTests
{
    // AC1: the Add button has a pointer cursor
    [Fact]
    public void AddButton_InStylesheet_SetsPointerCursor() =>
        Assert.True(SomeRuleSetsPointerCursor(".todo-add button"),
            "No rule with '.todo-add button' in its selector list sets 'cursor: pointer'.");

    // AC2: the delete (✕) button keeps its pointer cursor
    [Fact]
    public void DeleteButton_InStylesheet_SetsPointerCursor() =>
        Assert.True(SomeRuleSetsPointerCursor(".todo-delete"),
            "No rule with '.todo-delete' in its selector list sets 'cursor: pointer'.");

    // AC4: the other controls that show the hand today keep it
    [Theory]
    [InlineData(".todo-sort")]           // "Sort by priority"
    [InlineData(".todo-export")]         // "Export CSV"
    [InlineData(".todo-filter button")]  // tag filter buttons and "Show all"
    [InlineData(".todo-tag button")]     // the ✕ in a tag
    public void OtherClickableControl_InStylesheet_SetsPointerCursor(string selector) =>
        Assert.True(SomeRuleSetsPointerCursor(selector),
            $"No rule with '{selector}' in its selector list sets 'cursor: pointer'.");

    private static bool SomeRuleSetsPointerCursor(string selector)
    {
        var css = Regex.Replace(File.ReadAllText(FindAppCss()), @"/\*.*?\*/", "", RegexOptions.Singleline);
        foreach (Match rule in Regex.Matches(css, @"([^{}]+)\{([^{}]*)\}"))
        {
            var selectors = rule.Groups[1].Value.Split(',')
                .Select(s => Regex.Replace(s.Trim(), @"\s+", " "));
            if (selectors.Contains(selector) &&
                Regex.IsMatch(rule.Groups[2].Value, @"(^|;|\s)cursor\s*:\s*pointer\s*(;|$)"))
                return true;
        }
        return false;
    }

    private static string FindAppCss()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TodoApp.slnx")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "src", "TodoApp", "wwwroot", "app.css");
    }
}
