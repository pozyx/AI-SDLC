# Plan: Tags, and filtering the list by tag (#4)

Status: approved by Martin on 2026-12-07 (in chat)
Spec: [spec.md](spec.md) (approved). Made in plan mode.

## Context
Issue #4: users want several tags per task and to filter the list by one tag. Intent and spec are
approved (AC1–AC18): tags are normalised (trim, collapse spaces, lower-case, ≤30 chars, no comma),
entered comma-separated on add and per row, shown as chips with ✕, and a filter bar with "Show all".
The filter clears itself when its tag is gone or a new task without it is added. The counter is unchanged.
What exists to build on: `TodoService` with `IDbContextFactory` + `TimeProvider`
(`src/TodoApp/Services/TodoService.cs`), title validation via `ArgumentException` that `Home.razor`
already turns into an error message, `TestDb` (real in-memory SQLite), bUnit page tests
(`tests/TodoApp.Tests/HomePageTests.cs`) and a migration test pattern (`MigrationTests.cs`).

## Design choice: a `TodoTag` table (one row per task + tag)
A new entity `TodoTag { Id, TodoItemId, Name }`, one-to-many from `TodoItem.Tags`, unique index on
(`TodoItemId`, `Name`), cascade delete, `Name` max length 30. Why this over a JSON column or a shared
`Tag` table with a join table: "tags in use" is simply the distinct names that exist, so no orphaned
tags to clean up; deleting a task removes its tags by cascade; the unique index guarantees "a tag
once per task" in the database too. Renaming a tag across all tasks (out of scope) would be the
reason for a shared `Tag` table later.

## Steps
1. **Tests first** (after this plan is approved): the `test-writer` agent writes the tests in the test
   plan below from `spec.md`, with throwing stubs in `src/` where a member doesn't exist yet, runs them
   and reports which are red. Martin sees the red list before production code.
2. **Model:** new `src/TodoApp/Models/TodoTag.cs`; `TodoItem.Tags` (`List<TodoTag>`). Configure in
   `TodoDbContext.OnModelCreating`: max length 30, required, unique index, cascade.
3. **Migration:** `dotnet tool run dotnet-ef migrations add AddTags --project src/TodoApp`. A new table
   only, so existing tasks have no tags (AC18). Check the generated file by eye.
4. **Service rules** (`ITodoService` + `TodoService`), all in the service:
   - `public const int MaxTagLength = 30;`
   - `static IReadOnlyList<string> ParseTags(string? input)`: split on commas, trim, collapse inner
     whitespace, lower-case (invariant), drop empties, distinct, sort ordinal; throws
     `ArgumentException` when any tag is longer than 30.
   - `AddAsync(string title, DateTime? dueDate = null, string? tags = null)`: validates title, then
     tags, **before** saving anything (AC5), then saves task + tags in one `SaveChangesAsync`.
   - `AddTagsAsync(int id, string tags)`: parses, adds only the names the task doesn't have (AC7);
     `KeyNotFoundException` like `SetCompletedAsync`.
   - `RemoveTagAsync(int id, string tag)`.
   - `GetAllAsync()`: `Include(t => t.Tags.OrderBy(g => g.Name))` so rows show tags sorted.
5. **Filter state** in a small, UI-free class `src/TodoApp/Services/TagFilter.cs` (keeps the rules out
   of `Home.razor` and unit-testable): `string? Active`, `Choose(tag)`, `Clear()`,
   `IReadOnlyList<string> TagsInUse(items)` (distinct, sorted), `IEnumerable<TodoItem> Apply(items)`,
   `Reconcile(items)` (clears when `Active` is no longer in use: AC12, AC13) and
   `OnAdded(item)` (clears when the new task lacks `Active`: AC14, AC15).
6. **UI** (`src/TodoApp/Components/Pages/Home.razor`), only wiring:
   - Add form: a "Tags" text box (`aria-label="Tags (optional, comma-separated)"`), passed to `AddAsync`, reset after add.
   - Filter bar above the list, only when `TagsInUse` isn't empty: a button per tag
     (`aria-pressed` on the active one) and "Show all".
   - Each row: chips (`<span class="todo-tag">name <button aria-label="Remove tag name from title">✕</button>`)
     and an "add tag" box that calls `AddTagsAsync` on Enter. Errors from it use the existing `error` message.
   - The list renders `filter.Apply(items)`; after remove-tag and delete call `filter.Reconcile(items)`,
     after add call `filter.OnAdded(item)`. The counter code is untouched (AC16).
7. **CSS** (`src/TodoApp/wwwroot/app.css`): chips, filter bar, active button style.
8. `dotnet build && dotnet test`, then verify in the browser (below) and write `verify.md`.
9. Fresh `code-reviewer`, PR linked to #4 ("Closes #4"), `review.md`.

## Files touched
- New: `src/TodoApp/Models/TodoTag.cs`, `src/TodoApp/Services/TagFilter.cs`,
  `src/TodoApp/Migrations/*_AddTags.cs` (+ Designer), `tests/TodoApp.Tests/TagFilterTests.cs`,
  `tests/TodoApp.Tests/TagPageTests.cs`
- Changed: `src/TodoApp/Models/TodoItem.cs`, `src/TodoApp/Data/TodoDbContext.cs`,
  `src/TodoApp/Migrations/TodoDbContextModelSnapshot.cs`, `src/TodoApp/Services/ITodoService.cs`,
  `src/TodoApp/Services/TodoService.cs`, `src/TodoApp/Components/Pages/Home.razor`,
  `src/TodoApp/wwwroot/app.css`, `tests/TodoApp.Tests/TodoServiceTests.cs`, `tests/TodoApp.Tests/MigrationTests.cs`
- Docs: `docs/work/4-tags/plan.md`, `verify.md`, `review.md`

## Test plan
Service tests on `TestDb`; filter rules as plain unit tests; UI ACs as bUnit page tests over a real
`TestDb` (same setup as `HomePageTests`). Names `Method_Condition_ExpectedResult`. Final names are
test-writer's; this is the coverage it must reach.

| AC | Test (where) |
|---|---|
| AC1 | `Add_WithoutTags_StoresNoTags` (service) |
| AC2 | `Add_WithCommaSeparatedTags_StoresEachTagSorted` (service) |
| AC3 | `ParseTags_MixedCaseAndSpaces_NormalisesToOneForm` (service) |
| AC4 | `ParseTags_EmptyEntries_AreIgnored` (service) |
| AC5 | `Add_TagLongerThan30_ThrowsAndSavesNothing` (service) + `AddTask_TagTooLong_ShowsError` (page) |
| AC6 | `AddTags_ToExistingTask_PersistsAfterReload` (service) |
| AC7 | `AddTags_SameTagDifferentCase_KeepsOneTag` (service) |
| AC8 | `RemoveTag_OneOfSeveral_KeepsTheOthersAfterReload` (service) |
| AC9 | `TagsInUse_SeveralTasks_ReturnsDistinctSorted` (TagFilter) + filter bar buttons (page) |
| AC10 | `ChooseTag_ShowsOnlyTasksWithTag_DoneAndOpen` (page) |
| AC11 | `ShowAll_AfterFilter_ShowsAllTasks` (page) |
| AC12 | `RemoveTag_LastTaskWithActiveTag_ClearsFilter` (TagFilter + page) |
| AC13 | `DeleteTask_LastTaskWithActiveTag_ClearsFilter` (page) |
| AC14 | `AddTask_WithoutActiveTag_ClearsFilter` (TagFilter + page) |
| AC15 | `AddTask_WithActiveTag_KeepsFilter` (TagFilter + page) |
| AC16 | `Filter_Active_CounterCountsAllOpenTasks` (page) |
| AC17 | `NoTags_NoFilterBar` (page) |
| AC18 | `Migration_ExistingTasks_LoadWithNoTags` (migrate to `AddDueDate`, insert a row, migrate to latest) |
| — | `AddTags_UnknownId_Throws`, `DeleteTask_WithTags_RemovesItsTags` (cascade) |

## Risks
- **Parallel branches:** F3 search (#5) and B2 blank title (#2) also change `Home.razor`, `ITodoService`
  and `TodoService.AddAsync` (B2 changes the title check AC5 relies on). Expect merge conflicts; whoever
  merges second rebases and re-runs all tests. If F3 also adds a migration, the model snapshot conflicts
  and one migration has to be regenerated after rebase.
- **Filtered `Include` with `OrderBy`** must translate on SQLite; if not, sort in memory in the service.
- **Lower-casing:** `ToLowerInvariant` is fine for ASCII; Unicode edge cases (e.g. Turkish İ) aren't
  specified and are left as they are.
- **Enter in the row's "add tag" box** must not submit the add form; it's outside the form, but check in the browser.
- **bUnit + `Include`:** the page holds items in memory; after adding a tag the page must update the
  item's `Tags` (or reload it) so the chip and filter bar match what a reload shows.

## Verification
- `dotnet build && dotnet test`: old tests plus new ones green.
- Second instance on **port 5301** with a throwaway DB (copy of an old-schema DB to also see AC18):
  `ConnectionStrings__Todos="Data Source=<scratchpad>/verify.db" ASPNETCORE_ENVIRONMENT=Development
  dotnet run --project src/TodoApp --no-launch-profile --urls http://localhost:5301`. Never Martin's `todos.db`.
- In the browser (chrome-devtools, fresh snapshot after each re-render): add tasks with `Home, garden`,
  `work`, none; add and remove tags per row; filter by `home`, "Show all"; remove the last `home` tag
  while filtered; add a task while filtered; a 31-char tag shows the error; reload clears the filter.
  Screenshot to `docs/work/4-tags/smoke-test.png`, results in `verify.md`.
