# Plan: Task priority, and sorting by priority (#7)

Status: approved by Martin on 2026-12-09 (in chat)
Spec: [spec.md](spec.md). Made in plan mode.

## Context
- `src/TodoApp/Components/Pages/Home.razor` loads all tasks into `items` in today's order (`GetAllAsync`: `CreatedAt`,
  then `Id`) and appends new ones. Each render filters that list in memory with `TagFilter.Apply` and
  `ITodoService.MatchesSearch`. Sorting becomes one more in-memory step after the filters.
- `src/TodoApp/Services/TodoService.cs` holds the rules and saves single fields with methods like `SetDueDateAsync`.
- Rows have no `@key` ([#18](https://github.com/pozyx/AI-SDLC/issues/18)), so Blazor reuses them by position.
  Until now rows only moved when others were hidden or deleted; here they move when ticked or re-prioritised.

## Design choices
- **Stored as a number: Low = -1, Normal = 0, High = 1** (Martin's choice). The new column's default of 0 makes existing
  tasks Normal without editing the migration, and a new `TodoItem` is Normal by itself. Turned down: 0/1/2 and text,
  which both need a hand-edited default. Catch: `Enum.GetValues` lists negative values last, so the dropdowns use a
  written-out list: Low, Normal, High.
- **`@key="item.Id"` on the rows, which also closes #18** (Martin's choice). Without it, ticking Rent in priority order
  leaves the browser's tick on that position, so the task that moves up can look ticked. Keyboard focus would also
  land on another task's dropdown. Turned down: a separate work item for a one-line change that this one needs.
- **Sort in memory, in the service**, not in SQL: the page already holds the list, and a change must move the row without
  a reload. `items` itself always stays in today's order, so switching back needs no work. LINQ's `OrderBy` is
  stable, so ties keep today's order.
- **The on/off state is a `bool` in the page.** It has no rules of its own, so it doesn't need a class like `TagFilter`.
- **The button sits outside the tag bar** (`.todo-filter`), because that bar is hidden when no task has tags.

## Steps
1. **Data and signature** (before the tests, because `test-writer` can't stub database changes):
   - New enum `TodoPriority` with the values above, and `TodoItem.Priority`.
   - `dotnet tool restore`, then `dotnet tool run dotnet-ef migrations add AddPriority --project src/TodoApp`. Check that it only
     adds a required INTEGER column `Priority` with default 0. No default in `TodoDbContext`.
   - `AddAsync` gets a last, optional parameter `TodoPriority priority = TodoPriority.Normal` that isn't used yet. A throwing
     stub there would break every existing test.
   - Existing tests stay green. Commit.
2. **Tests** (`test-writer`): the test plan below, with throwing stubs for the three new service members in step 3.
   Check that each red test is red for the right reason. Commit the red tests on their own, then go on to
   steps 3–4 in the same turn (the Stop hook doesn't let a turn end on red).
3. **Service** (`ITodoService`, `TodoService`):
   - `AddAsync` saves the priority.
   - `Task SetPriorityAsync(int id, TodoPriority priority)`: like `SetDueDateAsync`, including `KeyNotFoundException`.
   - `IEnumerable<TodoItem> SortByPriority(IEnumerable<TodoItem> items)`: unfinished first, then priority from high to low.
   - `bool IsHighlighted(TodoItem item)`: high and not finished.
4. **Page** (`Home.razor`), wiring only:
   - Add form: a dropdown (`aria-label="Priority"`) between tags and Add, bound to `newPriority`. Pass it to `AddAsync` and reset
     it to Normal next to the other resets, so a refused add keeps it.
   - "Sort by priority" button (`class="todo-sort"`, `aria-pressed` like the tag buttons) directly above the list, outside the
     branches for empty and no-match. Clicking flips `sortByPriority`.
   - `visible`: after both filters, pass through `SortByPriority` when the button is on.
   - `<li>`: add `@key="item.Id"`.
   - Row: a dropdown (`class="todo-priority"`, plus `high` when `IsHighlighted`; `aria-label="Priority for <title>"`) in
     `.todo-meta`, before the date. Use `@bind:get`/`@bind:set`; the setter saves, then updates `item.Priority`.
5. **Styles** (`wwwroot/app.css`): the form dropdown matches the inputs; the button looks like the tag buttons, also when active;
   `.todo-priority.high` is bold and dark orange, so it isn't mistaken for the red "Overdue". Rows may wrap if they get too tight.
6. `dotnet build && dotnet test`, then the browser check below and `verify.md`.
7. Fresh `code-reviewer`, then a PR with "Closes #7" and "Closes #18", and `review.md`.

## Files touched
- New: `src/TodoApp/Models/TodoPriority.cs`, `src/TodoApp/Migrations/*_AddPriority.cs` (+ Designer),
  `tests/TodoApp.Tests/PriorityServiceTests.cs`, `tests/TodoApp.Tests/PriorityPageTests.cs`
- Changed: `src/TodoApp/Models/TodoItem.cs`, `src/TodoApp/Migrations/TodoDbContextModelSnapshot.cs`,
  `src/TodoApp/Services/ITodoService.cs`, `src/TodoApp/Services/TodoService.cs`,
  `src/TodoApp/Components/Pages/Home.razor`, `src/TodoApp/wwwroot/app.css`, `tests/TodoApp.Tests/MigrationTests.cs`
- Docs, in `docs/work/7-priority/`: `plan.md`, `verify.md`, `smoke-test.png`, `review.md`

## Test plan
"Service" = `PriorityServiceTests` over `TestDb`; "page" = `PriorityPageTests`, bUnit over `TestDb`, set up like `TagPageTests`.
A reload in a page test is a second render.

| AC | Test (where) |
|---|---|
| AC1 | `Add_WithoutPriority_StoresNormal` (service), `AddTask_PriorityUntouched_ShowsNormalAfterReload` (page) |
| AC2 | `Add_WithHigh_StoresHigh` (service), `AddTask_High_ShowsHighAfterReloadAndFormResets` (page) |
| AC3 | `SetPriority_ToLow_Persists` (service), `ChangePriority_InRow_ShowsLowAfterReload` (page) |
| AC4 | `AddTask_BlankTitle_ShowsErrorAndKeepsChosenPriority` (page) |
| AC5 | `IsHighlighted_OnlyUnfinishedHigh_ReturnsTrue` (service), `Rows_MixedPriorities_OnlyUnfinishedHighHighlighted` (page); how it looks: browser |
| AC6 | `Open_MixedPriorities_ShowsTodaysOrder` (page) |
| AC7 | `SortButton_Clicked_ShowsPriorityOrderAndIsActive` (page) |
| AC8 | `SortButton_ClickedTwice_ShowsTodaysOrderAndIsInactive` (page) |
| AC9 | `SortByPriority_SamePriority_KeepsTodaysOrder` (service) |
| AC10 | `SortByPriority_FinishedTasks_ComeLastByPriority` (service) |
| AC11 | `Reload_WhileSorted_ShowsTodaysOrder` (page) |
| AC12 | `AddTask_WhileSorted_AppearsInItsPlace` (page) |
| AC13 | `Tick_WhileSorted_MovesBelowUnfinished` (page); that the right boxes look ticked: browser |
| AC14 | `Untick_WhileSorted_MovesBackUp` (page) |
| AC15 | `ChangePriority_WhileSorted_MovesRow` (page) |
| AC16 | `TagAndDueDate_WhileSorted_KeepOrderAndShowOverdue` (page) |
| AC17 | `Sort_WithSearch_OrdersMatchesAndKeepsSearch` (page) |
| AC18 | `Sort_WithTagFilter_OrdersMatchesAndStaysOnAfterShowAll` (page) |
| AC19 | `SortAndChangePriority_CounterUnchanged` (page) |
| AC20 | `ChangeAndTick_InTodaysOrder_NoRowMoves` (page) |
| AC21 | `Migration_ExistingTasks_AreNormalAndKeepTheirData` (`MigrationTests`, from `20261207224250_AddTags`) |
| — | No tasks, or no match: `SortButton_EmptyOrNoMatch_ShowsSameMessageAndWorks` (page) |
| — | Same priority, none finished: `SortByPriority_AllSameUnfinished_KeepsTodaysOrder` (service) |
| — | Finished task re-prioritised while sorted: `ChangePriority_FinishedWhileSorted_MovesOnlyAmongFinished` (page) |
| — | Removing a tag while sorted: `RemoveTag_WhileSorted_KeepsOrder` (page) |
| — | Add that clears the tag filter: `AddTask_ClearsTagFilter_KeepsPriorityOrder` (page) |
| — | Add refused for a too-long tag: `AddTask_TagTooLong_KeepsChosenPriority` (page) |
| — | Unknown id: `SetPriority_UnknownId_Throws` (service) |
| — | #18: `DeleteTask_RowAbove_KeepsRowElement` (page), if bUnit can show it (see Risks); otherwise browser |

## Risks
- **bUnit may not see the `@key` problem.** It has no real browser state, so AC13 and the #18 test could pass without `@key`.
  Run the #18 test once without `@key`: if it's still green, drop it and let the browser check be the evidence.
- **Some tests are green from the start:** AC21 and the Normal default because of step 1, AC20 because it guards today's behaviour.
  For AC21, check once that it goes red with a wrong default in the migration, then restore it.
- **Focus when a row moves:** moving an element in the page can drop keyboard focus, even with `@key`. If the browser check
  shows that, report it and decide with Martin.
- **Crowded rows:** the page is 32rem wide and rows already hold a title, tags, "Overdue", a date and ✕. Check long titles and a
  narrow window.
- **Migration on real data:** it runs on the next app start, also on Martin's own `todos.db`. It only adds a column, and AC21 covers it.

## Verification
- `dotnet build && dotnet test`: old and new tests green.
- A second instance on port 5301 with a throwaway database, set up as in `.claude/rules/work-items.md`. For AC21, start it on a
  database created by the app from `main`, with a finished, tagged and dated task.
- In the browser, with a fresh snapshot after each change:
  - Add, change and sort (AC1–AC12), reload, search and tag filter (AC17, AC18).
  - **Tick and untick while sorted:** every checkbox matches its own task, also the one that took the moved row's place (AC13, AC14).
  - **Change a priority so that a task with the same old priority takes its place:** both dropdowns show the right word (AC15).
  - **By keyboard:** change a dropdown while sorted; focus stays with that task.
  - **#18:** type half a tag in a lower row without Enter, delete the row above; text and focus stay with their task.
  - High stands out from Overdue; finished high is plain; rows stay readable in a narrow window (AC5).
- Screenshot to `docs/work/7-priority/smoke-test.png`, results in `verify.md`.
