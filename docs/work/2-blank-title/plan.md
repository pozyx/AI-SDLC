# Plan: Can add a task with a blank title (#2)

Status: approved by Martin on 2026-12-07 (in chat)
Spec: [spec.md](spec.md). Made in plan mode.

## Context
`TodoService.AddAsync` (src/TodoApp/Services/TodoService.cs:23) refuses a title only when
`string.IsNullOrEmpty(title)`, so `"   "` gets through and is stored. `Home.razor` already shows any
`ArgumentException` from the service as `.todo-error`, clears nothing on failure, and only refreshes the
counter after a successful add. So the fix belongs in the service alone; the page needs no change.

## Steps
1. **Failing tests first** (bug rule in `tests/CLAUDE.md`), via the `test-writer` agent from spec.md:
   - Service tests in `tests/TodoApp.Tests/TodoServiceTests.cs` (uses `TestDb`, no mocks).
   - Page tests in `tests/TodoApp.Tests/HomePageTests.cs`, reusing its helpers
     (`RenderHomeAsync`, `AddAsync`, `Counter`); add a small helper to set the due date input for AC3.
   - Run `dotnet test`; expect red on AC1, AC2, AC3; AC4, AC5 green already (guards).
2. **Fix**: in `AddAsync`, change `string.IsNullOrEmpty(title)` to `string.IsNullOrWhiteSpace(title)`.
   The blank check already runs before the length check, so 201 spaces are refused as blank. Message stays
   "Title is required."; the title is still stored as typed (no trimming).
3. `dotnet build && dotnet test` green.
4. Verify in the browser (below) → `verify.md`, then code-reviewer, PR "Fixes #2", `review.md`.

## Files touched
- `src/TodoApp/Services/TodoService.cs` (one condition)
- `tests/TodoApp.Tests/TodoServiceTests.cs`, `tests/TodoApp.Tests/HomePageTests.cs`
- `docs/work/2-blank-title/plan.md`, `verify.md`, `review.md`
- Reused: `TestDb`, `FixedClock`, `HomePageTests` helpers

## Test plan
| AC | Test |
|---|---|
| AC1 | Page: `Add_SpacesOnlyTitle_RefusedWithErrorAndCounterUnchanged` (no new row, error "Title is required.", counter same) |
| AC2 | Service `[Theory]`: `Add_RejectsWhitespaceOnlyTitle` with `" "`, `"   "`, `"\t"`, `"\n"`, `" \t\r\n "`, and 201 spaces; asserts `ArgumentException` and nothing stored |
| AC3 | Page: `Add_SpacesOnlyTitleWithDueDate_Refused` |
| AC4 | Service: `Add_TitleWithSurroundingSpaces_StoredAsTyped` (`"  milk  "`) |
| AC5 | Page: `Add_ValidTitleAfterBlankRefused_AddedAndErrorCleared` |

## Risks
- **Parallel work**: F2 (tags, #4) likely changes `AddAsync`'s signature and the same test files. Expect a
  small merge conflict; whoever merges second rebases. Keep this diff minimal to make that easy.
- `IsNullOrWhiteSpace` also treats other Unicode whitespace (e.g. non-breaking space) as blank. That's
  stricter than the spec asks, not looser; acceptable, no test for it (out of scope).
- Existing blank tasks in users' databases stay (out of scope per intent).

## Verification
- Tests: red before the fix (AC1–AC3), all green after.
- Browser smoke test on a second instance with a throwaway DB, port **5303**:
  `ConnectionStrings__Todos="Data Source=<scratchpad>/verify.db" ASPNETCORE_ENVIRONMENT=Development
  dotnet run --project src/TodoApp --no-launch-profile --urls http://localhost:5303`.
  Walk AC1, AC3, AC5 by hand (spaces only; spaces + date; then a real title), plus `"  milk  "`.
  Never Martin's `todos.db`. Record in `verify.md` with a screenshot.
