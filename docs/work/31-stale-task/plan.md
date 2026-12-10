# Plan: Changing a task that was deleted in another tab breaks the page (#31)

Status: approved by Martin on 2026-12-10 (in chat)
Spec: [spec.md](spec.md). Made in plan mode.

## Context
- `src/TodoApp/Services/TodoService.cs`: `SetCompletedAsync`, `SetDueDateAsync`, `SetPriorityAsync` and `AddTagsAsync` look the
  task up and throw `KeyNotFoundException($"Todo {id} not found.")` when it's gone. `AddTagsAsync` checks the tag text
  (`ParseTags`, `ArgumentException`) **before** the lookup, which is why an over-long tag wins (spec AC16).
  `DeleteAsync` and `RemoveTagAsync` use `ExecuteDeleteAsync` and never throw (AC14, AC15).
- `src/TodoApp/Components/Pages/Home.razor`: `ToggleAsync`, `SetDueDateAsync`, `SetPriorityAsync` don't catch anything;
  `AddTagsAsync` catches only `ArgumentException`. An exception escaping an event handler ends the Blazor Server circuit:
  that's the bug. The page already has one message line (`error`, `role="alert"`), cleared at the start of `AddAsync`
  and `AddTagsAsync`, and already reloads the list in `AddTagsAsync` (`items = [.. await Todos.GetAllAsync()]`).
  `TagFilter.Reconcile` clears a filter whose tag no task has; `RefreshRemainingAsync` re-reads the counter.
- Rows are keyed by `item.Id` (#18), so a row that disappears takes its own checkbox and input state with it.

## Design choices
- **Keep the service throwing; the page catches `KeyNotFoundException`.** The four methods already throw it and have
  "unknown id throws" tests. Turned down: changing them to return a bool, which changes four signatures and their tests
  for no visible gain.
- **One page helper wraps the four actions:** `RunOnTaskAsync(TodoItem item, Func<Task> action)` runs the action; on
  `KeyNotFoundException` it sets the message, reloads `items`, calls `filter.Reconcile(items)`, refreshes the counter and
  drops the row's half-typed tag text. One place, so all four actions behave the same (intent). The local updates after a
  save (`item.IsCompleted = …` etc.) stay inside the action, so they only run when the save succeeded.
- **The message text comes from the service**, as `TodoService.NoLongerExistsMessage(string title)` (static, like
  `MaxTagLength`). The page already shows the service's own messages (invalid tag, blank title), and this keeps the
  wording testable without rendering. Turned down: a string in the `.razor` file (CLAUDE.md: keep logic out of it).
- **Search, sort and the other rows' tag text need no code:** they live in page fields that the reload doesn't touch.
- **The bug is reproduced twice before the fix:** by the red page tests (bUnit lets the exception escape the handler) and
  in a browser on the red-tests commit, since the issue says it hasn't been seen in one yet.

## Steps
1. **Tests** (`test-writer`): the test plan below, with a throwing stub for `TodoService.NoLongerExistsMessage`. "Deleted in
   another tab" = the test calls `service.DeleteAsync` directly after rendering, so the page still shows the task.
   Expected red: AC1–AC13 and the uncovered edge cases (the exception escapes, or the stub throws). Expected green from the
   start: AC14–AC17, which guard today's behaviour. Check each red one is red for that reason. Commit the red tests on
   their own, then continue with steps 2–4 in the same turn (the Stop hook doesn't let a turn end on red).
2. **Reproduce in a browser** on that commit: a second instance on port 5301 with a throwaway database (as in
   `.claude/rules/work-items.md`), two tabs, the issue's steps. Expect the page to stop responding; note the result for `verify.md`.
   Stop the instance.
3. **Service** (`TodoService`): `NoLongerExistsMessage(title)` returns
   `“<title>” no longer exists (it was deleted in another tab or window). The list has been updated.` with the title as given.
4. **Page** (`Home.razor`), wiring only:
   - Add `RunOnTaskAsync` as described above.
   - `ToggleAsync`, `SetDueDateAsync`, `SetPriorityAsync`: their body runs through it.
   - `AddTagsAsync`: keep `error = null` and the `ArgumentException` catch; the service call and the reload run through it,
     so an over-long tag still shows today's message.
   - `DeleteAsync`, `RemoveTagAsync`, `AddAsync`: unchanged.
5. `dotnet build && dotnet test`, then the browser check below and `verify.md`.
6. Fresh `code-reviewer`, then a PR with "Closes #31", and `review.md`.

## Files touched
- New: `tests/TodoApp.Tests/StaleTaskPageTests.cs`
- Changed: `src/TodoApp/Services/TodoService.cs`, `src/TodoApp/Components/Pages/Home.razor`,
  `tests/TodoApp.Tests/TodoServiceTests.cs` (one test for the message)
- Docs, in `docs/work/31-stale-task/`: `plan.md`, `verify.md`, `smoke-test.png`, `review.md`

## Test plan
"Page" = `StaleTaskPageTests`, bUnit over `TestDb`, set up like `PriorityPageTests`. Data goes in through the service;
"tab 1 deletes" is `service.DeleteAsync` after the render. A reload is a second render.

| AC | Test (where) |
|---|---|
| AC1 | `Tick_DeletedElsewhere_ShowsMessageAndRemovesRow` (page) |
| AC2 | `Untick_DeletedElsewhere_ShowsMessageAndRemovesRow` (page) |
| AC3 | `SetDueDate_DeletedElsewhere_ShowsMessageAndNothingSaved` (page) |
| AC4 | `ClearDueDate_DeletedElsewhere_ShowsMessageAndRemovesRow` (page) |
| AC5 | `ChangePriority_DeletedElsewhere_ShowsMessageAndRemovesRow` (page) |
| AC6 | `AddTag_DeletedElsewhere_ShowsMessageAndRemovesRow` (page) |
| AC7 | `AfterMessage_TickOtherTask_SavesAndCounts` (page) |
| AC8 | `DeletedElsewhere_OtherTabChanges_ShowAfterReread` (page) |
| AC9 | `DeletedElsewhere_OnlyTaskWithFilterTag_ClearsFilter` (page) |
| AC10 | `DeletedElsewhere_KeepsSearchAndSort` (page) |
| AC11 | `DeletedElsewhere_KeepsOtherRowsTagText` (page) |
| AC12 | `DeletedElsewhere_LastTask_ShowsEmptyListAndZero` (page) |
| AC13 | `AfterMessage_AddTask_ClearsMessage` (page) |
| AC14 | `Delete_DeletedElsewhere_RemovesRowWithoutMessage` (page) |
| AC15 | `RemoveTag_DeletedElsewhere_RemovesTagWithoutMessage` (page) |
| AC16 | `AddTooLongTag_DeletedElsewhere_ShowsInvalidTagMessage` (page) |
| AC17 | `ActionsOnExistingTask_SaveWithoutMessage` (page) |
| — | Message wording, title with quotes and `Č`: `NoLongerExistsMessage_UsesTitleAsGiven` (`TodoServiceTests`) |
| — | Enter in an empty "+ tag" box: `AddEmptyTag_DeletedElsewhere_ShowsMessage` (page) |
| — | A second gone task replaces the message: `SecondDeletedElsewhere_ReplacesMessage` (page) |
| — | Reload after the message: `Reload_AfterMessage_SameListNoMessage` (page) |
| — | The page actually stops responding today: browser, step 2 |

## Risks
- **bUnit may not behave like a Blazor Server circuit.** A green page test proves the exception is caught, not that the
  real circuit survives. The browser check in Verification is the evidence for "the page keeps working".
- **Bound controls keep the browser's value.** In tab 2 the checkbox, date or dropdown of the deleted row already shows the
  new value; the row is removed, so that's fine. If a check shows a stale value elsewhere, report it and decide with Martin.
- **Green from the start:** AC14–AC17 guard today's behaviour, so they can't fail first. Check once by hand that each
  would catch a regression (e.g. AC16 goes red if the tag text were checked after the lookup), then restore.
- **Other unhandled exceptions** (a database error) still end the circuit. Out of scope (intent).

## Verification
- `dotnet build && dotnet test`: old and new tests green.
- Port 5301 with a throwaway database, two tabs, a fresh snapshot after each re-render:
  - For each of the four actions: delete in tab 1, act in tab 2; the message names the task, the row is gone, and a
    following tick in tab 2 is saved (AC1–AC7). Add a tag by **typing** and Enter, not by filling the value.
  - Changes from tab 1 show in tab 2 after the message; filter, search and sort stay (AC8–AC11).
  - Delete and remove-tag on a deleted task, and an over-long tag, work as before (AC14–AC16).
- Screenshot to `docs/work/31-stale-task/smoke-test.png`, results in `verify.md`.
