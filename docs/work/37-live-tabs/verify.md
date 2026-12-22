# Verify: Open tabs and windows don't show changes made in another one (#37)

Status: approved by Martin on 2026-12-23 (in chat)
Spec: [spec.md](spec.md), plan: [plan.md](plan.md). Verified on commit `4aeb175`, 2026-12-23.

## Build and tests
`dotnet build && dotnet test` on `4aeb175`: 0 warnings, 0 errors; 223 passed, 0 failed, 0 skipped (180 of them from before
this work item). The tests were run four more times during the build stage, with the same result.

## Acceptance criteria
Tests are in `LiveTabsPageTests` (page, bUnit over a real in-memory SQLite DB) unless named otherwise.

| AC | Covered by | Result |
|---|---|---|
| AC1 | `AddElsewhere_ShowsTaskLastAndCounts`, step 1 | Pass |
| AC2 | `DeleteElsewhere_RemovesRowWithoutMessage`, step 1 | Pass |
| AC3 | `TickAndUntickElsewhere_UpdatesRowAndCounter`, step 1 | Pass |
| AC4 | `DueDateSetAndClearedElsewhere_UpdatesDateAndOverdue`, step 1 | Pass |
| AC5 | `PriorityHighElsewhere_ShowsHighlighted`, step 1 | Pass |
| AC6 | `TagAddedAndRemovedElsewhere_UpdatesRowAndFilterBar`, step 1 | Pass |
| AC7 | `AddElsewhere_UpdatesEveryOtherTab`, step 13 | Pass |
| AC8 | `ChangeElsewhere_KeepsAddForm`, step 6 | Pass |
| AC9 | `DeleteElsewhere_KeepsTextTypedInOtherRow`, `RowTagInputsTests.Typed_KeepsRenderedValue_UntilShowTyped`, steps 2 and 3 | Pass (tests redone on `70bbd69`) |
| AC10 | `DeleteElsewhere_TaskWithTypedTag_ShowsMessage`, step 4 | Pass |
| AC11 | `DeleteElsewhere_OnlySpacesTyped_NoMessage`, step 7 | Pass |
| AC12 | `AddElsewhere_KeepsSearch`, step 8 | Pass |
| AC13 | `AddElsewhere_WithoutFilterTag_KeepsFilter`, step 9 | Pass |
| AC14 | `LastFilterTagRemovedElsewhere_ClearsFilter`, step 9 | Pass |
| AC15 | `PriorityElsewhere_MovesRowOnlyInSortedTab`, step 3 (the sorted tab) | Pass |
| AC16 | `ChangeElsewhere_KeepsMessage`, step 5 | Pass |
| AC17 | `OnlyTaskDeletedThenOneAddedElsewhere_SwitchesEmptyList`, step 16 | Pass |
| AC18 | `TenAddsElsewhere_AllShowInOrder`, step 10 | Pass |
| AC19 | step 11 (browser only) | Pass |
| AC20 | `OtherTabClosed_ChangesKeepWorking`, `ClosedTab_EndsItsSubscription`, `TodoChangesTests.Publish_AfterDispose_NotCalled`, step 13 | Pass (tests redone on `70bbd69`) |
| AC21 | `Tick_DeletedElsewhereNotYetUpdated_ShowsMessage`, and all of `StaleTaskPageTests` (#31) | Pass (tests only) |
| AC22 | `RefusedAddElsewhere_ChangesNothing`, `TodoChangesTests.OnChangedElsewhere_NothingSaved_NotCalled`, step 5 | Pass |
| — | Every kind of save is announced to other tabs only: `TodoChangesTests.OnChangedElsewhere_EachSave_NotifiesOtherServiceOnly` (7 cases) | Pass |
| — | A tab that fails stops neither the others nor the save: `TodoChangesTests.Publish_SubscriberThrows_OthersCalledAndSaveSucceeds` | Pass (test only) |
| — | First matching task replaces "No tasks match": `MatchingAddElsewhere_ReplacesNoMatchText`, step 8 | Pass |
| — | Row hidden by the filter gets its typed text back: `FilteredRowHiddenElsewhere_KeepsItsText`, step 9 | Pass |
| — | Message replaces an older one: `DeleteElsewhere_WithTypedTag_ReplacesMessage` | Pass (test only) |
| — | Several gone at once, whitespace: `RowTagInputsTests.FirstLost_…` (3 tests) | Pass (tests only) |
| — | Row being typed in moves by sorting; text and cursor go along: step 3 | Pass |
| — | Own delete with typed text, no message: `OwnDelete_WithTypedTag_NoMessage` | Pass (test only) |
| — | Changes in both tabs, last one wins: `ChangesInBothTabs_ShowTheSame` | Pass (test only) |
| — | Enter without a change event saves the tag and empties the box: `SubmitTag_OnlyInputEvent_SavesAndClears`, step 12 | Pass |
| — | Title with quotes, `Č` and `<b>` in row and message: `DeleteElsewhere_SpecialTitle_ShownAsIs`, steps 8 and 11 | Pass |
| — | Midnight refresh of the overdue marking: the existing `HomePageTests` | Pass (tests only) |
| — | Away too long to rejoin: step 15 (browser only) | Pass |
| — | Narrow window (390px): step 14 | Pass |

## Re-verification
| Commit | Date | What changed since the row before | Redone | Result |
|---|---|---|---|---|
| `70bbd69` | 2026-12-23 | Review findings 2 and 3, in `LiveTabsPageTests.cs` only: new test `ClosedTab_EndsItsSubscription`, and an assert in the AC9 test that a keystroke isn't rendered back. No app code changed | Build and all tests (0 warnings, 0 errors; 224 passed, 0 failed, 0 skipped); the AC9 and AC20 tests on their own (5 passed). Both new checks were seen failing with the page broken on purpose. Browser steps not redone: the app is the same as on `4aeb175` | Pass |

## Browser smoke test
Driven by Claude in a real browser (Chrome DevTools MCP), two to four tabs on the same instance. App: commit `4aeb175`,
started from the profile's `app` settings on port 5301, with throwaway data (never the user's own), empty at the start.
Tab 1 makes the changes, tab 2 is only watched or typed in.
**Controls:** the same commit with only the named part left out, port 5302, own data (steps 3 and 12).

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | Tab 1: add "Pay rent"; tick, untick, set due date to yesterday, clear it on "Buy milk"; "Call mum" to High, add and remove tag `family`; delete "Buy milk" | Each shows in tab 2 within 1 s: row, counter, Overdue, highlight, filter bar; no message (AC1–AC6) | Pass: each showed 7–34 ms after the click |
| 2 | Tab 2: type `wor` in Call mum's "+ tag" box. Tab 1 deletes "Buy milk". Tab 2: type `k`, Enter | Row gone, box still `wor` with the cursor at the end; then tag `work` saved, box empty (AC9) | Pass |
| 3 | Tab 2 sorted by priority, typing in Call mum's box while tab 1 changes its priority and ticks "Pay rent" every 20–25 ms: once fast (`Side   Project number 42 xyz`), once in six pieces (`Garden work 123`) | No letter lost, the row moves, the cursor stays in the box; Enter saves the whole tag and empties the box (AC9, AC15) | Pass: both complete; in the second run the box lost and got back the focus about 1,400 times. **Control fails:** with each keystroke rendered back into the box, the fast text became `SiProject number 42 xyz` |
| 4 | Tab 2: type `urgent` in Buy milk's box, cursor left in it. Tab 1 deletes "Buy milk" | Row gone, "“Buy milk” no longer exists …" (AC10) | Pass, after 5 ms |
| 5 | Tab 2: Add with an empty title. Then tab 1 adds "Bake bread" | "Title is required." only in tab 2; it stays when "Bake bread" appears (AC16, AC22) | Pass |
| 6 | Tab 2: due date, tags, High, and `Water pl` in the title. Tab 1 adds "Buy milk". Tab 2: type `ants`, Enter | All four values kept, title `Water plants`; the task is then added with all of them (AC8) | Pass |
| 7 | Tab 2: three spaces in Buy milk's box. Tab 1 deletes it | Row gone, no message (AC11) | Pass |
| 8 | Tab 2: search `milk` (no match). Tab 1 adds "Buy milk", `Milk "the" Čow <b>`, "Feed cat" | Two matching rows replace "No tasks match", search stays, counter goes up by 3, title as typed (AC12) | Pass |
| 9 | Tab 2: filter `home`, type `wor` in Buy milk's box. Tab 1 removes `home` from "Buy milk", adds "Walk dog"; then removes the last `home` | First: filter stays, one row, counter includes "Walk dog". Then: filter cleared, all rows, Buy milk's box says `wor` (AC13, AC14) | Pass |
| 10 | Tab 1 adds "Task 1" to "Task 10" one after another | All in order, counter right within 1 s of the last (AC18) | Pass, 6 ms after the last |
| 11 | Tab 2: search `milk`, `keep` and `lost` typed in two rows' boxes; then offline, connection cut. Tab 1 makes 17 changes (one added, one deleted, 15 ticks). Tab 2 online again | "Rejoining" dialog, then the current list; search and `keep` stay; the message names the deleted task that had `lost` (AC19) | Pass, all within 10 ms of rejoining |
| 12 | "+ tag" box: text sent as an input event without a change event, then submit | Tag saved, box empty | Pass. **Control fails:** without the extra render the box keeps the text |
| 13 | Four tabs open (one offline); tab 1 adds a task. One tab closed; tab 1 adds, ticks, deletes, sets a date | Both other online tabs show it; after the close tab 1 works, no message (AC7, AC20) | Pass |
| 14 | Window 390px wide: message for a deleted task with typed text | Message wraps, no sideways scrolling | Pass |
| 15 | Tab 2 offline for almost 4 minutes (the server lets go after 3), then online | Comes back by itself: current list, empty search; follows changes again | Pass |
| 16 | Tab 1 deletes every task, then adds "Pay rent" | "Nothing to do. Add a task above.", "0 remaining"; then "Pay rent", "1 remaining" (AC17) | Pass |

## Findings
None.

## Notes
- In tab 2, text was typed with real key presses and buttons were clicked. Tab 1's changes were scripted clicks and events.
  The date and priority in step 6 were set by the browser tool. Step 12 is scripted, because Chrome does send the change event
  when a row moves; that code is a safety net for browsers that don't.
- Times are between the click in tab 1 and the change on screen in tab 2, on one computer.
- Only Chrome was tested. The tool reports every tab as visible, so a tab really hidden behind another wasn't shown.
- AC21 needs an action in the few milliseconds before an update arrives, so only the tests show it.
- No errors in the server log. The browser console showed errors only while tab 2 was offline on purpose, and one 404 at
  the first load, probably the browser asking for a favicon: the app has none, and this work changes no static files.

Screenshot: [smoke-test.png](smoke-test.png) (step 14: the message in a 390px wide window)
