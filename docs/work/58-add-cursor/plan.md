# Plan: The Add button has no pointer cursor (#58)

Status: unattended, to be approved with the PR
Spec: [spec.md](spec.md). Written directly (unattended run, no plan mode).

## Context
`src/TodoApp/wwwroot/app.css` styles the page. Before #3 it had `.todo-add button, .todo-delete { cursor: pointer; }`.
Commit 5f2dff8 (#3) turned that selector list into `.todo-add button, .todo-meta { display: flex; align-items: center;
gap: 0.5rem; }`, meant for the row's date/priority group, and gave `.todo-delete` its own cursor rule. The Add button
(`<button type="submit">Add</button>` in `src/TodoApp/Components/Pages/Home.razor`) has no class of its own.

## Design choices
- **Undo the split** rather than only adding a cursor: `.todo-add button` goes back next to `.todo-delete` in the
  cursor rule, and leaves the flex rule, which then holds only `.todo-meta`. The flex rule was never meant for the
  button (it has one text node, so flex adds nothing). AC3 checks in the browser that the button doesn't move or
  change. Turned down: adding `cursor: pointer` to the flex rule (keeps a mistaken rule and would give `.todo-meta` a
  hand cursor) or a new rule only for the button (leaves the stray flex).
- **An automated guard for AC1/AC2:** bUnit renders markup without CSS, so no page test can see a cursor. A test reads
  `app.css`, finds the rules whose selector list contains `.todo-add button` (and `.todo-delete`) and checks that one
  of them sets `cursor: pointer`. It is a plain text check, not a CSS engine: it would miss a later rule that overrides
  the cursor, which the browser check covers.
- No class is added to the button and `Home.razor` doesn't change.

## Steps
1. Tests (`sdlc:test-writer`): `tests/TodoApp.Tests/StylesheetTests.cs`, finding `src/TodoApp/wwwroot/app.css` by
   walking up from the test's output folder to the folder with `TodoApp.slnx`. Red for the Add button, green for ✕.
   Commit on their own.
2. `app.css`: the cursor rule becomes `.todo-add button, .todo-delete { cursor: pointer; }`; the flex rule becomes
   `.todo-meta { display: flex; align-items: center; gap: 0.5rem; }` (merged with the existing `.todo-meta
   { margin-left: auto; }` is not done, to keep the diff small).
3. `dotnet build && dotnet test`, then the browser checks below and `verify.md`.
4. Added on the PR (AC4): extend `StylesheetTests` to the other controls with the hand. Test only, no change to
   `app.css` or the markup.

## Files touched
- `src/TodoApp/wwwroot/app.css`, `tests/TodoApp.Tests/StylesheetTests.cs` (new), `docs/work/58-add-cursor/*`.
- Product docs: none. `docs/features.md` and `docs/user-guide.md` don't describe cursors or styles, and what the user
  can do doesn't change.

## Test plan
| AC | Test (where) |
|---|---|
| AC1 | `StylesheetTests` (unit, on `app.css`): a rule for `.todo-add button` sets `cursor: pointer`; browser: computed cursor of **Add** |
| AC2 | `StylesheetTests`: a rule for `.todo-delete` sets `cursor: pointer`; browser: computed cursor of a ✕ |
| AC3 | browser: **Add**'s bounding box and computed `text-align`/`justify-content` and the form's boxes at 1280 and 360 px, on `main` and on the branch |
| AC4 | `StylesheetTests`: one test per selector (`.todo-sort`, `.todo-export`, `.todo-filter button`, `.todo-tag button`) checks a rule for it sets `cursor: pointer`. Already green, so each is seen red against a scratch copy of `app.css` with that cursor removed |
| — (refused add) | browser: after an add with a blank title, **Add** still has `cursor: pointer` |

## Risks
- Dropping `display: flex` from the button might shift its text. AC3 compares the box before and after; if it moves,
  keep the button in a flex rule of its own and say why.
- The text check could pass on a commented-out rule: the test strips `/* */` comments first.

## Verification
- In a browser, on throwaway data: hover **Add** and a ✕ (computed `cursor`), compare the add form's layout with
  `main` at two widths, screenshot.
