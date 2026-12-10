# Verify: Changing a task that was deleted in another tab breaks the page (#31)

Status: approved by Martin on 2026-12-10 (in chat)
Spec: [spec.md](spec.md), plan: [plan.md](plan.md). Verified on commit `c86ddcf`, 2026-12-10; AC16 row redone on `fe49627`
(test-only change after code-reviewer finding 3; no production code changed, so the browser steps still hold).

## Build and tests
`dotnet build && dotnet test` on `c86ddcf`: 0 warnings, 0 errors; 160 passed, 0 failed, 0 skipped.
Again on `fe49627`: 0 warnings, 0 errors; 160 passed, 0 failed, 0 skipped.

## Acceptance criteria
Tests are in `StaleTaskPageTests` (page, bUnit over a real in-memory SQLite DB) unless named otherwise.

| AC | Covered by | Result |
|---|---|---|
| AC1 | `Tick_DeletedElsewhere_ShowsMessageAndRemovesRow`, step 1 | Pass |
| AC2 | `Untick_DeletedElsewhere_ShowsMessageAndRemovesRow`, step 2 | Pass |
| AC3 | `SetDueDate_DeletedElsewhere_ShowsMessageAndNothingSaved`, step 3 | Pass |
| AC4 | `ClearDueDate_DeletedElsewhere_ShowsMessageAndRemovesRow`, step 4 | Pass |
| AC5 | `ChangePriority_DeletedElsewhere_ShowsMessageAndRemovesRow`, step 5 | Pass |
| AC6 | `AddTag_DeletedElsewhere_ShowsMessageAndRemovesRow`, step 6 | Pass |
| AC7 | `AfterMessage_TickOtherTask_SavesAndCounts`, step 7 | Pass |
| AC8 | `DeletedElsewhere_OtherTabChanges_ShowAfterReread`, step 6 | Pass |
| AC9 | `DeletedElsewhere_OnlyTaskWithFilterTag_ClearsFilter`, step 1 | Pass |
| AC10 | `DeletedElsewhere_KeepsSearchAndSort`, step 5 | Pass |
| AC11 | `DeletedElsewhere_KeepsOtherRowsTagText`, step 6 | Pass |
| AC12 | `DeletedElsewhere_LastTask_ShowsEmptyListAndZero` | Pass (test only) |
| AC13 | `AfterMessage_AddTask_ClearsMessage`, step 7 | Pass |
| AC14 | `Delete_DeletedElsewhere_RemovesRowWithoutMessage`, step 8 | Pass |
| AC15 | `RemoveTag_DeletedElsewhere_RemovesTagWithoutMessage`, step 8 | Pass |
| AC16 | `AddTooLongTag_DeletedElsewhere_ShowsInvalidTagMessage` (since `fe49627` it also checks that the row stays), step 8 | Pass |
| AC17 | `ActionsOnExistingTask_SaveWithoutMessage`, step 7 (tick on an existing task) | Pass |
| — | Title with quotes and `Č` shown as is: `TodoServiceTests.NoLongerExistsMessage_UsesTitleAsGiven`, step 2 | Pass |
| — | Enter in an empty "+ tag" box of a deleted task: `AddEmptyTag_DeletedElsewhere_ShowsMessage` | Pass (test only) |
| — | A second gone task replaces the message: `SecondDeletedElsewhere_ReplacesMessage`, steps 2–6 | Pass |
| — | Reload after the message: same list, no message: `Reload_AfterMessage_SameListNoMessage`, step 7 | Pass |
| — | The page keeps working in a real Blazor Server circuit (bUnit can't show it): steps 1–9 | Pass |
| — | Narrow window (390px): step 9 | Pass |

## Browser smoke test
Driven by Claude in a real browser (Chrome DevTools MCP), two tabs on the same instance. App: commit `c86ddcf`,
Development mode, port 5301, throwaway SQLite DB in the session scratchpad (not `todos.db`).
Setup, typed in tab 1: Buy milk (tag `home`), Call mum, Učit se "Blazor" (ticked), Fix bike, Water plants (due 20/12/2026),
Bake bread, Buy bulbs, Post letter; then tab 2 opened. In each step tab 1 deletes the task first, then tab 2 acts on it.
**Control:** the commit before the fix (`17f9c94`, merge base with `main`), port 5302, own throwaway DB, two tabs. All four
row actions were run there on a task deleted in tab 1.

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | Tab 2 filtered by `home`; tick "Buy milk" | Message names "Buy milk"; row gone; filter cleared, all others show; "6 remaining"; no console error (AC1, AC9) | Pass. **Control fails:** "An unhandled error has occurred. Reload", circuit terminated |
| 2 | Untick the ticked "Učit se "Blazor"" | Message `“Učit se "Blazor"” no longer exists …`, title as typed; it replaces step 1's message; row gone (AC2) | Pass |
| 3 | Type 24/12/2026 into the due date of "Fix bike" | Message, row gone, "5 remaining" (AC3) | Pass. **Control fails:** circuit terminated |
| 4 | Clear the due date of "Water plants" with Backspace | Message, row gone, "4 remaining" (AC4) | Pass |
| 5 | Tab 2: type `b` in search, "Sort by priority" on; change "Bake bread" to High | Message; search still `b`; sort still on; only "Buy bulbs" listed (AC5, AC10) | Pass. **Control fails:** circuit terminated |
| 6 | Search cleared; type `work` in Call mum's "+ tag" box (no Enter). Tab 1: add "Pay rent", tick "Call mum", delete "Post letter". Tab 2: type `urgent` + Enter in Post letter's box | Message; list shows Buy bulbs, Pay rent, Call mum (done); "2 remaining"; Call mum's box still says `work` (AC6, AC8, AC11) | Pass. **Control fails:** circuit terminated |
| 7 | Tab 2: tick "Pay rent"; add "Feed cat"; reload | Tick saved, "1 remaining"; after Add the message is gone; after reload "Pay rent" still done, no message (AC7, AC13, AC17) | Pass |
| 8 | Tab 1 adds "Sell sofa" (tag `home`), tab 2 reloads, tab 1 deletes it. Tab 2: remove tag `home`; enter a 31-letter tag; delete the row | Tag gone, no message; then today's "A tag must be at most 30 characters" message, row stays; then row gone, no new message (AC15, AC16, AC14) | Pass |
| 9 | Window 390px wide; tab 2 ticks "Buy bulbs" deleted in tab 1 | Message wraps inside the page, no sideways scrolling (page 390px wide) | Pass |

## Findings
None.

## Notes
- All text was typed key by key (titles, tags, dates, search), with Enter where the app acts on it. Checkboxes, buttons and
  the priority dropdown were clicked or filled through the browser tool. Results were read from the live page (DOM state,
  `#blazor-error-ui` visibility, console errors), with a fresh snapshot of a tab before each action on it.
- The bug was also reproduced once before the fix was written (on the red-tests commit `bd491f6`, as plan step 2): same
  crash as the control.
- AC14–AC17 were green from the start, because they guard today's behaviour. During the build each was broken once on purpose
  (tag text checked after the lookup; remove-tag and delete throwing for a missing task; the priority not saved), each went
  red, and the code was restored.
- After the review, the AC16 test got a check that the row stays (`fe49627`). That line was seen failing once: with the list
  re-read after an invalid tag, it failed with "Collections differ". The code was then restored.
- In step 8 the invalid-tag message from AC16 stays on screen after the delete. That's today's behaviour: Delete never clears
  the message line.
- The new message uses the same red style as the existing error line, as the spec says.
- The console shows the known 404 from #5 on page load. No other errors on the fixed build.

Screenshot: [smoke-test.png](smoke-test.png) (tab 2 at 390px, after ticking "Buy bulbs" that tab 1 had deleted: message shown,
list re-read, page still working)
