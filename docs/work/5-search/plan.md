# Plan: Search tasks by title (#5)

Status: approved by Martin on 2026-12-07 (in chat)
Spec: [spec.md](spec.md) (approved). Made in plan mode.

## Context
Issue #5: users with a long list want to type part of a title and see only the tasks that match. The intent
is approved. The spec is approved too. In short: filter as you
type, substring match, case ignored (Č/č too), matched literally, outer spaces trimmed, a no-match message,
the counter unchanged, adding a task keeps the search, and the search isn't saved.
`Home.razor` already loads every task into `items` and the service holds the rules, so search is a pure
in-memory filter. No DB query, no schema change, no migration.

## Steps
1. **Tests first** (`test-writer` agent): write the tests in the table below, plus a throwing stub for
   `MatchesSearch`. Run them and record which go red and why.
2. **Service rule** (`ITodoService` + `TodoService`):
   `bool MatchesSearch(TodoItem item, string? search)`. It trims `search`; null, empty or only spaces → `true`;
   otherwise `item.Title.Contains(trimmed, StringComparison.OrdinalIgnoreCase)`.
   - It's done in C#, not SQL: SQLite's `LIKE`/`lower()` only fold ASCII case (so "čist" wouldn't find "Čistit"),
     and `%`/`_` would act as wildcards (AC3, AC7). `OrdinalIgnoreCase` folds Č/č and treats every character literally.
3. **UI** (`src/TodoApp/Components/Pages/Home.razor`). The page only calls the service and holds no rule of its own:
   - `<input type="search" class="todo-search" @bind="search" @bind:event="oninput" placeholder="Search tasks" aria-label="Search tasks">`
     between the add form/error and the list.
   - Rows: `foreach (var item in items.Where(i => Todos.MatchesSearch(i, search)))`.
   - Empty states: `items.Count == 0` → the existing "Nothing to do…" (AC9). Otherwise, if no row matches →
     `<p class="todo-empty todo-no-match">No tasks match "@search.Trim()".</p>` (AC8).
   - Add, tick, re-date and delete stay as they are. `search` isn't touched, so the filter stays (AC12, AC13).
     The counter keeps using `CountRemainingAsync` (AC11).
4. **CSS** (`src/TodoApp/wwwroot/app.css`): `.todo-search` gets the full width and the same look as the add input.
5. `dotnet build && dotnet test`, all green. Then verify in the browser on **port 5302** (see Verification)
   and write `verify.md`.

## Files touched
- `src/TodoApp/Services/ITodoService.cs`, `src/TodoApp/Services/TodoService.cs`
- `src/TodoApp/Components/Pages/Home.razor`, `src/TodoApp/wwwroot/app.css`
- `tests/TodoApp.Tests/TodoServiceTests.cs`, `tests/TodoApp.Tests/HomePageTests.cs` (+ bUnit helper `SearchAsync`)
- `docs/work/5-search/plan.md`, later `verify.md`, `review.md`

## Test plan
The rule is tested on `TodoService` (`MatchesSearch` needs no DB, but the tests sit with the other service tests).
What the user sees is tested in bUnit `HomePageTests` over `TestDb`. Names follow `Method_Condition_ExpectedResult`.

| AC | Test |
|---|---|
| AC1 | `MatchesSearch_SubstringAnywhere_ReturnsTrue` (theory: start/middle/end) + `Home_Search_ShowsOnlyMatchingRows` ("il" → Buy milk, Pay bills) |
| AC2 | `MatchesSearch_DifferentCase_ReturnsTrue` (MILK, bUy) |
| AC3 | `MatchesSearch_CzechUpperLower_ReturnsTrue` ("čist" ↔ "Čistit okna"), `MatchesSearch_DifferentAccent_ReturnsFalse` ("cesta" vs "česta") |
| AC4 | `MatchesSearch_OuterSpaces_AreIgnored`, `MatchesSearch_InnerSpace_Counts` ("buy m" vs "Buymilk") |
| AC5 | `MatchesSearch_EmptyOrWhitespaceOrNull_ReturnsTrue` (theory) |
| AC6 | `Home_ClearSearch_ShowsAllRows` |
| AC7 | `MatchesSearch_PercentAndUnderscore_AreLiteral` |
| AC8 | `Home_SearchWithNoMatch_ShowsNoMatchMessage` |
| AC9 | `Home_NoTasksWithSearch_ShowsNothingToDo` |
| AC10 | `Home_Search_ShowsDoneAndOpenTasks` |
| AC11 | `Home_Search_CounterCountsAllOpenTasks` |
| AC12 | `Home_AddWhileSearching_ShowsOnlyIfMatches` (then clear → hidden one appears) |
| AC13 | `Home_TickRedateDeleteWhileSearching_KeepsSearch` (search text + rows still filtered; change saved via `GetAllAsync`) |
| AC14 | `Home_Search_DoesNotChangeTasks` (`GetAllAsync` unchanged) + `Home_FreshRender_SearchIsEmpty` (a new render = reload) |

## Risks
- **Rows reused by position (#18, no `@key`):** filtering shows and hides rows constantly, so a reused row could
  show a stale checkbox or date. Martin decided to leave the fix to #18. Verify checks tick/re-date/delete while
  filtering in a real browser, and anything wrong goes to #18 as evidence.
- **Merge with F2 tags (#4), running in parallel:** both change `Home.razor` (row loop, area above the list) and
  `ITodoService`. Whichever merges second rebases and combines the filters (the intent says this).
- **`@bind:event="oninput"`** re-renders on each keystroke over the SignalR circuit. Fine at this size.
- `OrdinalIgnoreCase` uses simple case folding. That's enough for Czech and English, not for e.g. German ß/SS
  (no special handling planned).

## Verification
- `dotnet build && dotnet test`: everything green.
- Second app instance with a throwaway DB, never `todos.db` (`.claude/rules/work-items.md`):
  `ConnectionStrings__Todos="Data Source=<scratchpad>/verify-5.db" ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/TodoApp --no-launch-profile --urls http://localhost:5302`
- In the browser (chrome-devtools, fresh snapshot after each re-render): add Buy milk / Call mum / Pay bills / Čistit okna / 100% done.
  Then type "il", "MILK", "čist", "  milk  ", "%", "xyz" and clear; tick, re-date and delete a row while
  filtering; add a non-matching task while filtering; reload. Screenshot → `docs/work/5-search/smoke-test.png`,
  notes → `verify.md`.
