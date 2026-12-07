# Verify: Search tasks by title (#5)

Smoke test in a real browser, driven by Claude (Chrome DevTools MCP), 2026-12-07.
App: commit `e667b56` + the uncommitted search changes (to be committed with this file), Development mode,
port 5302, throwaway SQLite DB in the session scratchpad (not `todos.db`).
Setup: added "Buy milk", "Call mum", "Pay bills", "Čistit okna", "100% done" through the add form.

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | Click the search box, type "il" on the keyboard | Buy milk, Pay bills; counter "5 remaining" (AC1, AC11) | Pass |
| 2 | Search "MILK", then "bUy" | Buy milk (AC2) | Pass |
| 3 | Search "čist", then "ČIST" | Čistit okna (AC3) | Pass |
| 4 | Search "cist" | `No tasks match "cist".` (accents count, AC3) | Pass |
| 5 | Search "  milk  ", then "buy m" | Buy milk (AC4) | Pass |
| 6 | Search "   " (spaces only), then clear the box | All 5 tasks (AC5, AC6) | Pass |
| 7 | Search "%", then "_" | "100% done"; then `No tasks match "_".` (AC7, AC8) | Pass |
| 8 | Search "xyz" | `No tasks match "xyz".`, no rows (AC8) | Pass |
| 9 | Search "l", tick "Call mum" | Still shown, done style, counter "4 remaining" (AC10, AC13) | Pass |
| 10 | Change the search "a" → "u" → "" → "l" so rows shift position | Each row's checkbox and done style follow its own task (#18 probe) | Pass |
| 11 | With "l": set Pay bills due 2026-12-01, delete Buy milk | Search stays "l"; Pay bills shows Overdue; Buy milk gone (AC13) | Pass |
| 12 | With "l": add "Oat milk", then "Wash car" | Oat milk shown, Wash car hidden; counter "5 remaining" (AC12) | Pass |
| 13 | Reload the page | Search empty; all 6 tasks with saved done/due state, Wash car included (AC12, AC14) | Pass |

Not covered: AC9 (no tasks + search) and AC14's "searching never changes tasks" are covered by the bUnit tests
`Home_NoTasksWithSearch_ShowsNothingToDo` and `Home_Search_DoesNotChangeTasks`, and step 13 shows nothing changed.

Observations (not failures):
- Typing in step 1 used real key presses. The other searches set the value and fired `input` events, which is
  what `@bind:event="oninput"` listens to. Ticks and deletes were real clicks; the date and the adds were set by script.
- #18 (no `@key`) didn't show up here: checkboxes and the done/overdue styles stayed correct when filtering
  moved rows. Blazor still reuses rows by position, so #18 remains open.
- The console shows one 404 on first load. The app has no favicon, so this was there before #5. The
  "form field should have an id or name" notices are also from before.

Screenshot: [smoke-test.png](smoke-test.png) (search "l" after steps 9–12)
