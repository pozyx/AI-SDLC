# Plan: Open tabs and windows don't show changes made in another one (#37)

Status: approved by Martin on 2026-12-22 (in chat)
Spec: [spec.md](spec.md). Made in plan mode.

## Context
Tabs show an old list until they're reloaded; the spec makes every open tab follow changes within 1 second.
- The app is Blazor Server (`App.razor`, `InteractiveServer`): every open tab is a component living in the one server
  process, so one tab's save can reach the others in memory, and a changed page is pushed to its browser at once.
- `src/TodoApp/Services/TodoService.cs` is where every change is saved. It's registered as scoped in `Program.cs`, so
  each tab has its own instance.
- `src/TodoApp/Components/Pages/Home.razor` loads `items` once, then edits that copy after each action of its own.
  `RunOnTaskAsync` (#31) handles a deleted task and re-reads the list. Search, sort, `TagFilter`, the add form and
  `RowTagInputs` are separate page fields, so a re-read doesn't touch them. `TagFilter.Reconcile` already clears a dead filter.
- The "+ tag" box sends its text only on the browser's change event (leaving the box, or Enter). Sending and re-setting it
  on every keystroke lost letters (#4, `docs/work/4-tags/verify.md`).

## Design choices
- **An in-memory notifier, `TodoChanges`** (singleton): `TodoService` announces each saved change, every tab re-reads.
  Turned down: polling the database (constant reads, up to a second late), a SignalR hub or browser-side messaging (a second
  channel next to the one Blazor already has). No new dependency. It reaches the tabs of one running app, which is the scope.
- **It says "something changed", not what.** The tab re-reads the whole list, so it always shows the saved state, also
  after several quick changes. Turned down: sending the change itself, which every tab would have to apply correctly.
- **The page subscribes through `ITodoService.OnChangedElsewhere(Action handler)`**, which returns an `IDisposable`. It skips
  changes saved by the same service instance, i.e. the tab's own. Nothing is announced when nothing was saved (a refused
  add, a delete of a gone task, a tag the task already has).
- **`TodoChanges` is a required constructor parameter of `TodoService`**, not an optional one: a forgotten registration
  then fails at once instead of silently turning live updates off. The existing `new TodoService(…)` calls in tests get it.
- **One thing at a time per tab.** Loading, own actions and incoming refreshes go through one `SemaphoreSlim` in the page.
  Otherwise a refresh that started before the tab's own save could finish after it and show the old state, or an added task
  could end up in the list twice (which breaks the page, because rows are keyed by id).
- **After its own save a tab re-reads the list too**, instead of editing its copy: a refresh may have replaced the row object
  the click came from. One exception, removing a tag: it edits the current row, found by id, because #31 AC15 has the row
  of a deleted task stay there.
- **The "+ tag" box gets two values.** An extra `@oninput` records what's typed, and that text decides about the message and is
  what Enter submits. The box's rendered `value` still changes only on the change event, so a re-render never writes over
  what's being typed. This is what avoids the lost letters of #4.
- **`RowTagInputs` moves from `Home.razor` to `src/TodoApp/Services/`**, like `TagFilter`, so its rules are unit-tested.
- **Lost connection: no code expected.** Blazor keeps the disconnected page alive on the server for a while; it goes on
  receiving changes and the browser gets them on rejoining. After a longer time `ReconnectModal` resumes or reloads, and
  the page starts afresh. Checked in the browser (AC19).

## Steps
1. **Tests** (`sdlc:test-writer`), from the test plan below, with stubs that throw `NotImplementedException`:
   `TodoChanges` (`Subscribe(Action<object>)` → `IDisposable`, `Publish(object source)`), `ITodoService.OnChangedElsewhere`,
   and `RowTagInputs` in `Services/` with the members of step 3. `TodoService` takes the third constructor parameter but doesn't
   use it yet; `Program.cs` registers the singleton; existing tests pass a `new TodoChanges()`. `Home.razor` isn't touched.
   - "Tab 2" is a rendered `Home` with its own `TodoService`; "tab 1" is a second `TodoService` on the same `TestDb` and the
     same `TodoChanges`, or a second `BunitContext` where the AC looks at tab 1's page.
   - `StaleTaskPageTests` keeps working: there the delete goes through the page's own service, which is not announced to it.
   - Commit the red tests on their own; carry on with steps 2–5 in the same turn.
2. **Service.** `TodoChanges`: thread-safe subscribe, unsubscribe and publish; a subscriber that throws is logged and stops neither
   the others nor the save. `TodoService`: publish (source `this`) after each save that changed at least one row, in `AddAsync`,
   `AddTagsAsync`, `RemoveTagAsync`, `SetCompletedAsync`, `SetDueDateAsync`, `SetPriorityAsync`, `DeleteAsync`.
3. **`RowTagInputs`:** the indexer is what the box renders (set by the change event, which also sets the typed text);
   `Typed(id, text)` records a keystroke; `Text(id)` is the typed text; `Clear(id)`; `ShowTyped(id)` makes the box render the typed
   text; `FirstLost(before, after)` returns the first task, in list order, that is gone and has text other than whitespace.
4. **Page** (`Home.razor`), wiring only:
   - `OnInitializedAsync`: subscribe **before** the first read, so no change falls in between. `Dispose`: unsubscribe.
   - `ReloadAsync`: read the list; if `FirstLost` finds a task, set `NoLongerExistsMessage`; clear the text of gone tasks; replace
     `items`; `filter.Reconcile`; `RefreshRemainingAsync`; `ShowTyped` for rows the search or filter now hides, so their text is
     back when they show again.
   - On a change elsewhere: `InvokeAsync` → take the semaphore → `ReloadAsync` → `StateHasChanged`; nothing once disposed. A failed
     read is logged, the page stays as it was, and the next change tries again. `error` is otherwise left alone.
   - Own actions run inside the semaphore and end in `ReloadAsync` (except removing a tag, above). `DeleteAsync` clears the row's
     text first, so a tab's own delete shows no message. `RunOnTaskAsync` clears the row's text, reloads, then sets its message.
   - "+ tag" box: add `@oninput` → `Typed`. `AddTagsAsync` submits `Text(id)`. If the browser sent no change event before the submit
     (possible after a row moved), `ShowTyped` and one render come first, so that clearing afterwards really empties the box.
5. `dotnet build && dotnet test`.
6. **Product docs** (sections below).

Then `/sdlc:verify`.

## Files touched
- New: `src/TodoApp/Services/TodoChanges.cs`, `src/TodoApp/Services/RowTagInputs.cs`
- Changed: `src/TodoApp/Services/ITodoService.cs`, `src/TodoApp/Services/TodoService.cs`, `src/TodoApp/Program.cs`,
  `src/TodoApp/Components/Pages/Home.razor`
- New tests in `tests/TodoApp.Tests/`: `LiveTabsPageTests.cs`, `TodoChangesTests.cs`, `RowTagInputsTests.cs`
- Existing tests: only the `new TodoService(…)` calls. If another one has to change, it's reported, not just adapted.
- `docs/features.md`: "Several tabs" (rewritten: live updates, what stays, the message), and "Shaped by" there.
- `docs/user-guide.md`: "Good to know", the "Several tabs" item.
- No schema change, no migration.

## Test plan
"Page" = `LiveTabsPageTests`, "changes" = `TodoChangesTests` (`TodoService` over `TestDb`), "inputs" = `RowTagInputsTests`.
Page tests wait with bUnit's `WaitForAssertion` (1 second by default).

| AC | Test (where) |
|---|---|
| AC1 | `AddElsewhere_ShowsTaskLastAndCounts` (page) |
| AC2 | `DeleteElsewhere_RemovesRowWithoutMessage` (page) |
| AC3 | `TickAndUntickElsewhere_UpdatesRowAndCounter` (page) |
| AC4 | `DueDateSetAndClearedElsewhere_UpdatesDateAndOverdue` (page) |
| AC5 | `PriorityHighElsewhere_ShowsHighlighted` (page) |
| AC6 | `TagAddedAndRemovedElsewhere_UpdatesRowAndFilterBar` (page) |
| AC7 | `AddElsewhere_UpdatesEveryOtherTab` (page, three contexts) |
| AC8 | `ChangeElsewhere_KeepsAddForm` (page) + browser, text still being typed |
| AC9 | `DeleteElsewhere_KeepsTextTypedInOtherRow` (page) + browser with real keys, for cursor and letters |
| AC10 | `DeleteElsewhere_TaskWithTypedTag_ShowsMessage` (page, input event only) + browser |
| AC11 | `DeleteElsewhere_OnlySpacesTyped_NoMessage` (page) |
| AC12 | `AddElsewhere_KeepsSearch` (page) |
| AC13 | `AddElsewhere_WithoutFilterTag_KeepsFilter` (page) |
| AC14 | `LastFilterTagRemovedElsewhere_ClearsFilter` (page) |
| AC15 | `PriorityElsewhere_MovesRowOnlyInSortedTab` (page, two contexts) |
| AC16 | `ChangeElsewhere_KeepsMessage` (page) |
| AC17 | `OnlyTaskDeletedThenOneAddedElsewhere_SwitchesEmptyList` (page) |
| AC18 | `TenAddsElsewhere_AllShowInOrder` (page) |
| AC19 | browser: tab 2 offline, change in tab 1, back online |
| AC20 | `OtherTabClosed_ChangesKeepWorking` (page, two contexts, one disposed) + browser |
| AC21 | `Tick_DeletedElsewhereNotYetUpdated_ShowsMessage` (page: the delete goes through a service with a separate `TodoChanges`) |
| AC22 | `RefusedAddElsewhere_ChangesNothing` (page, two contexts) |
| — | Each of the seven saves is announced to another service, not to its own: `OnChangedElsewhere_EachSave_…` (changes) |
| — | Nothing saved, nothing announced: `OnChangedElsewhere_NothingSaved_NotCalled` (changes) |
| — | Unsubscribed, and a subscriber that throws: `Publish_AfterDispose_…`, `Publish_SubscriberThrows_…` (changes) |
| — | First matching task replaces "No tasks match": `MatchingAddElsewhere_ReplacesNoMatchText` (page) |
| — | Filter tag removed from one of several tasks; the hidden row's text comes back: `FilteredRowHiddenElsewhere_KeepsItsText` (page) |
| — | Message replaces an older one: `DeleteElsewhere_WithTypedTag_ReplacesMessage` (page) |
| — | Several gone at once, the first in list order; whitespace: `FirstLost_…` (inputs) |
| — | Own delete of a row with typed text shows no message: `OwnDelete_WithTypedTag_NoMessage` (page) |
| — | Changes in both tabs, same and different tasks: `ChangesInBothTabs_ShowTheSame` (page, two contexts) |
| — | Enter without a change event saves the tag and empties the box: `SubmitTag_OnlyInputEvent_SavesAndClears` (page) |
| — | Title with quotes and `Č` in row and message: `DeleteElsewhere_SpecialTitle_ShownAsIs` (page) |
| — | Row being typed in moves by sorting; text and cursor go along: browser |
| — | Midnight refresh: the existing `HomePageTests` stay green |

## Risks
- **Lost letters in the "+ tag" box** (#4) come from the browser round trip, which bUnit can't show. Real, fast typing in the
  browser while tab 1 makes changes is the evidence. If letters are lost, stop and rethink the box, don't tune it.
- **A moved or removed row and the cursor.** Blazor puts the focus back after moving an element, but the browser may then skip
  the change event; submitting the typed text covers that. Checked in the browser.
- **A tab's save does the other tabs' re-reads on the way**, since SQLite reads run synchronously: a few ms per open tab, fine
  for one user. If AC18 gets slow in the browser, hand the refresh to a background thread.
- **Test database:** `TestDb` is one shared connection, which isn't thread-safe. Tests make changes one after another, never in
  parallel; a flaky test would be the sign.
- **A page that isn't unsubscribed** would leak and be called for ever. Covered by AC20 and the unsubscribe test.

## Verification
- `dotnet build && dotnet test`: old and new tests green.
- The app on a throwaway database, two windows side by side:
  - every kind of change in window 1 shows in window 2 within 1 second, untouched (AC1–AC6), also with a background tab;
  - with real key presses in window 2 while window 1 changes things: AC8, AC9, AC10, and a sorted row that moves while
    being typed in, followed by Enter: tag saved complete, box empty, cursor still there;
  - AC19: tab 2 offline (browser network emulation, or its connection cut), a task added in tab 1, tab 2 back online;
  - a longer loss, past what can be rejoined: the page comes back by itself with the current list;
  - AC20: close a tab, go on in the other; no errors in the server log or the browser console.
