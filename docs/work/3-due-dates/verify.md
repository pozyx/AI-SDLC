# Verify: Due dates, with overdue tasks highlighted (#3)

Smoke test in a real browser, driven by Claude through the Chrome DevTools MCP, 2026-12-05 (local date).
App: commit `156ef09`, Development mode, port 5299, throwaway SQLite DB (not Martin's `todos.db`).
Earlier the same day Martin checked by hand against his own `todos.db` (migration on existing data: OK).

| # | Step | Expected | Result |
|---|---|---|---|
| 1 | Add "Due yesterday" with 2026-12-04 | Saved, Overdue label, red date (AC2, AC5) | Pass |
| 2 | Add "Due today" with 2026-12-05 | Not overdue (AC10) | Pass |
| 3 | Add "Due tomorrow" with 2026-12-06 | Not overdue (AC6) | Pass |
| 4 | Add "No date" | No date, not overdue (AC1, AC8) | Pass |
| 5 | Add form after each add | Title and date reset | Pass |
| 6 | Row: change "Due tomorrow" to 2026-12-01 | Becomes overdue (AC3) | Pass |
| 7 | Row: clear "Due today" | Date empty (AC4) | Pass |
| 8 | Complete "Due yesterday" | Highlight goes (AC7) | Pass |
| 9 | Reload page | Steps 6–8 persisted; "3 remaining" | Pass |
| 10 | Un-complete "Due yesterday" | Highlight comes back | Pass |
| 11 | Add with a date but no title | "Title is required.", nothing added | Pass |

Not covered: AC12 (refresh at midnight) needs the clock to pass midnight; covered by `TimeUntilNextDay_*`
tests and code review only. AC9 covered by `Migration_ExistingTasks_LoadWithNoDueDate` and Martin's check.

Observations (not failures):
- One 404 for a static resource on first load, probably the favicon; it's in v0 too.
- Chrome's console issue "A form field element should have an id or name attribute" (4 inputs). Harmless
  for Blazor; candidate for a later clean-up.

Screenshot after step 9: [smoke-test.png](smoke-test.png).
