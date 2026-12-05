# Plan: "Remaining" counter goes wrong after deleting a finished task (#1)

Status: approved by Martin on 2026-12-05
Spec: [spec.md](spec.md)

## Context
The service already counts correctly (`TodoService.CountRemainingAsync`, which is why a reload fixes the
number). The bug is in the page: `Home.razor` keeps its own tally (`remaining++`, `+= ±1`, `remaining--`)
and `DeleteAsync` subtracts one whether or not the deleted task was done (Home.razor:142). A service test
can't go red on this, so the failing test is a page test with **bUnit** (Martin's choice).

## Approach
1. **Add bUnit** to `tests/TodoApp.Tests/TodoApp.Tests.csproj`: `bunit` 2.15.2 (latest stable, targets
   net10.0). Check the v2 API against the bUnit docs before writing tests (`BunitContext`, `Render<T>`).
2. **Failing tests first**, new file `tests/TodoApp.Tests/HomePageTests.cs`:
   - Setup: `BunitContext` with services `ITodoService` → `new TodoService(TestDb, FixedClock)` and
     `TimeProvider` → the same `FixedClock` (Home needs both; the midnight timer is then harmless).
     Seed tasks through the service, render `Home`, read `.todo-remaining`.
   - One test per criterion, named `Method_Condition_ExpectedResult`:
     - AC1 `Delete_TaskTickedThenDeleted_CounterShowsTwo`: 3 open tasks, tick one, delete it → "2 remaining".
     - AC2 `Delete_OpenTask_CounterDropsByOne`.
     - AC3 `Delete_AllDoneTasksOneByOne_CounterStaysZero` (checks never negative).
     - AC4 `Counter_AfterMixedSequence_MatchesOpenTasksAndReload`: adds, ticks, unticks, deletes; counter
       equals the open tasks in the DB and the counter of a freshly rendered `Home` (= a reload).
     - Edge: `Add_InvalidTitle_CounterUnchanged`.
   - Run `dotnet test`, expect **red** on AC1, AC3, AC4. AC2 and the edge case pass already (deleting an
     open task works today); they are guards against the fix breaking them. Commit the red state? No:
     record the red output in the PR description, commit tests + fix together.
3. **Fix** in `src/TodoApp/Components/Pages/Home.razor`: drop the hand-kept arithmetic. After each
   successful add, tick/untick and delete, recount with `remaining = await Todos.CountRemainingAsync();`
   (one small helper). The rule stays in the service, so the page shows by construction what a reload
   shows. A failed add throws before the recount, so the counter stays unchanged.
4. `dotnet build && dotnet test` green (the Stop hook enforces this too).

## Files
- `tests/TodoApp.Tests/TodoApp.Tests.csproj` (bUnit reference)
- `tests/TodoApp.Tests/HomePageTests.cs` (new)
- `src/TodoApp/Components/Pages/Home.razor` (counter logic only)
- Reused: `TestDb`, `FixedClock`, `TodoService.CountRemainingAsync`

## Verification
- Tests: red before the fix (AC1/AC3/AC4), all green after.
- `verify.md`: browser smoke test on a second instance with a throwaway DB, e.g.
  `ConnectionStrings__Todos="Data Source=<scratchpad>/verify.db" ASPNETCORE_ENVIRONMENT=Development
  dotnet run --project src/TodoApp --no-launch-profile --urls http://localhost:5299`;
  walk AC1–AC3 by hand, then reload and compare (AC4). Never Martin's `todos.db`.
- Then PR "Fixes #1" and `review.md` per the work-item rules.

## Out of scope
Counter wording or placement; other page logic; component tests for other features.
