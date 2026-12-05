# Plan: Due dates, with overdue tasks highlighted (#3)

Status: approved by Martin on 2026-12-05 (plan-mode approval)
Spec: [spec.md](spec.md) (approved). Made in plan mode.
On approval this file is saved as `docs/work/3-due-dates/plan.md`.

## Context
Issue #3: users want an optional due date on a task, and overdue tasks to stand out. Intent and spec
are approved (date only, no sorting, set on add and on each row, red date + "Overdue" label, past
dates allowed). The code already has what we need to build on: `TodoService` takes an injected
`TimeProvider` (`src/TodoApp/Services/TodoService.cs`), tests run on a real in-memory SQLite DB with
migrations applied (`tests/TodoApp.Tests/TestDb.cs`), and EF tooling is in `dotnet-tools.json`.

## Steps
1. **Model:** add `DateTime? DueDate` to `TodoItem` (`src/TodoApp/Models/TodoItem.cs`). Date only:
   the service always stores `.Date` (time 00:00).
2. **Migration:** `dotnet tool restore`, then
   `dotnet tool run dotnet-ef migrations add AddDueDate --project src/TodoApp`.
   A nullable column, so existing rows get `NULL` (AC9). Check the generated migration by eye.
3. **Service** (`ITodoService` + `TodoService`), all rules stay here:
   - `AddAsync(string title, DateTime? dueDate = null)`: title validation unchanged; stores `dueDate?.Date`.
   - `SetDueDateAsync(int id, DateTime? dueDate)`: sets or clears (`null`), `KeyNotFoundException`
     like `SetCompletedAsync`.
   - `bool IsOverdue(TodoItem item)`: `!item.IsCompleted && item.DueDate < clock.GetLocalNow().DateTime`.
     Uses the injected clock (rule in `.claude/rules/data-and-migrations.md`).
4. **UI** (`src/TodoApp/Components/Pages/Home.razor`), no logic beyond calling the service:
   - Add form: `<input type="date" @bind="newDueDate">` next to the title; reset after add.
   - Each row: `<input type="date">` showing `DueDate` (`yyyy-MM-dd`); `@onchange` parses the value
     (empty → `null`) and calls `SetDueDateAsync`, then updates the item in the list.
   - When `Todos.IsOverdue(item)`: add class `overdue` to the row and a `<span class="todo-overdue">Overdue</span>`.
5. **CSS** (`src/TodoApp/wwwroot/app.css`): `.todo-list li.overdue input[type=date]` and
   `.todo-overdue` in red; small spacing for the date box.
6. `dotnet build && dotnet test`, then run the app and check by hand (see Verification).

## Files touched
- `src/TodoApp/Models/TodoItem.cs`
- `src/TodoApp/Migrations/*_AddDueDate.cs` (+ Designer, updated snapshot), generated
- `src/TodoApp/Services/ITodoService.cs`, `src/TodoApp/Services/TodoService.cs`
- `src/TodoApp/Components/Pages/Home.razor`, `src/TodoApp/wwwroot/app.css`
- `tests/TodoApp.Tests/TodoServiceTests.cs`, new `tests/TodoApp.Tests/FixedClock.cs`
  (a `TimeProvider` subclass returning a fixed local time; avoids a new package)

## Test plan
Service tests on `TestDb`, named `Method_Condition_ExpectedResult` (`tests/CLAUDE.md`). Overdue tests
use `FixedClock` at a fixed "now", with dates relative to it. bUnit isn't added; the UI ACs are covered
through the service plus a manual check.

| AC | Test |
|---|---|
| AC1 | `Add_WithoutDueDate_StoresNoDueDateAndIsNotOverdue` |
| AC2 | `Add_WithDueDate_StoresDateOnly` (a time part is dropped) |
| AC3 | `SetDueDate_ChangesDate_PersistsAfterReload` (re-read via `GetAllAsync`) |
| AC4 | `SetDueDate_Null_ClearsDate` |
| AC5 | `IsOverdue_OpenTaskDueYesterday_ReturnsTrue` |
| AC6 | `IsOverdue_OpenTaskDueTomorrow_ReturnsFalse` |
| AC7 | `IsOverdue_CompletedTaskDueYesterday_ReturnsFalse` |
| AC8 | `IsOverdue_NoDueDate_ReturnsFalse` |
| AC9 | `Migration_ExistingTasks_LoadWithNoDueDate` (migrate to `InitialCreate`, insert a row with SQL, migrate to latest, load) |
| — | `SetDueDate_UnknownId_Throws` |

## Risks
- **Time zones / "today":** `CreatedAt` is stored in UTC, but a due date is a calendar date in the
  user's local time. Blazor Server runs on the server, so "local" is the server's clock. Fine for a
  single-user local app; noted as a limitation, not solved.
- **`input type="date"` binding** in Blazor: needs `yyyy-MM-dd`; an empty value must become `null`, not throw.
- **Migration on an existing `todos.db`:** covered by AC9's test and by starting the app on the old DB file.
- The add form now has two inputs; the existing title error message must still show (spec edge case).

## Verification
- `dotnet build && dotnet test`: all old tests plus the new ones green.
- `dotnet run --project src/TodoApp` against the existing DB: old tasks load with an empty date box;
  add one with a past date (shows overdue), one with a future date (doesn't), one without; change and
  clear a date and reload the page; complete an overdue task (highlight goes) and un-complete it (comes back).

## Amendment for AC10–AC12 (2026-12-05)
Status: approved by Martin on 2026-12-05
- **Tests first:** `IsOverdue_OpenTaskDueToday_ReturnsFalse` (theory at 00:00, 12:00, 23:59) for AC10;
  `IsOverdue_OpenTaskDueYesterday_AtMidnight_ReturnsTrue` for AC11; `TimeUntilNextDay_*` for AC12.
  Run them before changing code and record which fail.
- **Fix** `IsOverdue` if AC10/AC11 fail.
- **AC12:** new `TimeSpan TimeUntilNextDay()` on the service (from the injected clock, so it's tested).
  `Home.razor` creates a timer through the injected `TimeProvider` for that delay; when it fires, it
  re-renders (`InvokeAsync(StateHasChanged)`) and re-arms for the next day. The page becomes
  `IDisposable` so the timer stops with the circuit. Checked by hand by setting the machine clock is
  impractical, so AC12's UI part is covered by the service test plus code review.
