# Verify: Task priority, and sorting by priority (#7)

Smoke test in a real browser, driven by Claude (Chrome DevTools MCP), 2026-12-09.
App: commit `1104048`, Development mode, port 5301, throwaway SQLite DB in the session scratchpad (not `todos.db`).
Steps 14–16 ran with the row-wrapping CSS that is committed with this file.
Setup: the DB was created by the app from `main`, with one finished task that has a due date and a tag.

**Control:** a copy of the same commit without `@key` on the rows, on port 5302 with its own DB. It shows whether the checks
for moving rows can fail at all.

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | Open the app on the old database | "Old task" is Normal and still has its date, tag and tick (AC21) | Pass |
| 2 | No tasks: click "Sort by priority" | Same message as before, the button becomes active | Pass |
| 3 | Add Photos (Low), Milk (untouched), Rent (High) | Photos, Milk, Rent; each shows its priority; the form is back to Normal (AC1, AC2, AC6) | Pass |
| 4 | Choose High, title of only spaces, Add | "Title is required.", no new task, the form still says High (AC4) | Pass |
| 5 | Click "Sort by priority" twice | Rent, Milk, Photos; then Photos, Milk, Rent (AC7, AC8) | Pass |
| 6 | Sorted: tick Rent, then untick it | Moves last, then back to the top; **only Rent's box is ticked**; counter 2, then 3 (AC13, AC14) | Pass. **Control fails:** Milk looks ticked too |
| 7 | Sorted: add Tax (High), change Photos to High | Each goes to its place (AC12, AC15) | Pass |
| 8 | Sorted, three Low tasks: change the second to High | The others still show Low | Pass (control too) |
| 9 | Sorted: change Roof to Low and back to High with the keyboard | The row moves down and up, and focus stays on Roof's dropdown | Pass |
| 10 | Type "gar" in Roof's tag box, delete the row above, type "den" + Enter | Text and focus stay with Roof, which gets the tag `garden` (#18) | Pass. **Control fails:** both jump to Paint |
| 11 | Search "buy" and tag filter `home`, with sorting on and off; a search with no match | The right rows in the right order; neither resets the other (AC17, AC18) | Pass |
| 12 | Sorted: add the tag `home` to Photos and set its date to yesterday | No row moves, Photos shows Overdue (AC16) | Pass |
| 13 | Look at high, overdue and finished rows | High is bold orange, clearly different from the red "Overdue"; finished high is plain (AC5) | Pass |
| 14 | Window 390px wide, long title, two tags | Everything readable, no sideways scrolling | **Failed, fixed, pass** (finding 1) |
| 15 | Reload while sorted | Today's order, the button isn't active (AC11) | Pass |
| 16 | Today's order: change Photos to High, tick Milk, reload | No row moves; both changes are still there after the reload (AC3, AC20) | Pass |

Not checked here with their exact lists: AC9, AC10 and AC19. They are covered by `SortByPriority_SamePriority_KeepsTodaysOrder`,
`SortByPriority_FinishedTasks_ComeLastByPriority` and `SortAndChangePriority_CounterUnchanged`.

## Findings
1. **Rows were cut off in a narrow window.** At 390px the page was 521px wide, so the date and ✕ were off-screen. It was already
   too wide before #7 (433px with the dropdown hidden), and the dropdown made it worse. Fixed: rows now wrap (`app.css`). This
   also gives long titles more room in a wide window.
2. **#18 is a visible bug once rows move, and `@key` fixes it** (steps 6 and 10, compared with the control). No automated test
   covers this: bUnit couldn't show the difference. If someone removes `@key`, all tests stay green.

## Notes
- Steps 9 and 10 used real key presses. In step 10 the delete was clicked by script, so that focus stayed in the box.
  The other steps were scripted clicks and change events, reading the browser's live state (what is ticked and selected).
- The migration test for AC21 was green from the start, so it was tried once with a wrong default (-1) in the migration. It failed
  with "Expected: Normal, Actual: Low"; the default was then restored.
- The console shows a 404 and the "form field should have an id or name" notices. Both were already noted in #5.

Screenshot: [smoke-test.png](smoke-test.png) (sorted by priority, after the fix)
