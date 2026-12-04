# SEALED: planted bugs (answer key)

> **Martin: don't open this file until Pass 6.** It lists where the deliberate bugs live.
> It's committed so the repo is self-contained and can be reset to `v0`, but reading it
> early spoils the exercise. Claude: don't quote this file, link to it or hint at its contents
> during Passes 0–5. Hooks protect it from edits from Pass 2 onwards.

| Id | Symptom (as reported in the issue) | Where | Root cause | Introduced |
|---|---|---|---|---|
| B1 | "Remaining" counter is wrong after deleting a completed task | `src/TodoApp/Components/Pages/Home.razor`, `DeleteAsync` | The page keeps its own `remaining` counter and updates it on each change, instead of asking the service for the count again. On delete it always runs `remaining--`, even when the deleted task was already complete, so the counter drops one too low (and can go negative). | Pass 0 (v0) |
| B2 | A title made only of whitespace is accepted and shows as a blank row | `src/TodoApp/Services/TodoService.cs`, `AddAsync` | The check uses `string.IsNullOrEmpty`, not `string.IsNullOrWhiteSpace`, and the title isn't trimmed. The tests only cover `""`. | Pass 0 (v0) |
| B3 | A task due today shows as overdue | To be added alongside F1 in Pass 1 | Date/time boundary: compares the due *date* with the current *date and time* (or UTC with local time), so "today" counts as already past. | Pass 1 (F1) |

## Why the tests don't catch them
- B1 is in the UI's own state handling. The service's `CountRemainingAsync` is correct and tested, so the bug only shows on screen.
- B2: the validation test only tries the empty string.
- B3: F1's tests will use dates that aren't on the boundary.
