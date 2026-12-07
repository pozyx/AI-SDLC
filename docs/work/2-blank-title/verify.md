# Verify: Can add a task with a blank title (#2)

Smoke test in a real browser, driven by Claude through the Chrome DevTools MCP, 2026-12-07.
App: commit `3fdd92a`, Development mode, port 5303, throwaway SQLite DB in the session scratchpad
(not Martin's `todos.db`).

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | Add "Buy bread" | Added, "1 remaining" (setup) | Pass |
| 2 | Type 5 spaces, Add | No row, "Title is required.", still "1 remaining"; box keeps the spaces (AC1) | Pass |
| 3 | Keep the spaces, pick due date 2026-12-10, Add | Refused as in step 2, nothing added (AC3) | Pass |
| 4 | Type "Call the plumber", Add | Added, error gone, box cleared, "2 remaining" (AC5) | Pass |
| 5 | Type "  milk  ", Add | Added; DOM title text is `"  milk  "`, stored as typed (AC4) | Pass |
| 6 | Reload page | 3 tasks, no blank row, "3 remaining", "  milk  " still as typed | Pass |
| 7 | Type 3 spaces, Add (screenshot) | Refused, list unchanged | Pass |

Not covered: AC2's tab and line-break cases can't be typed into a single-line input; covered by
`TodoServiceTests.Add_RejectsWhitespaceOnlyTitle` (6 cases, including 201 spaces).

Observations (not failures):
- The due date picked in step 3 stayed in the form after the refusal and was saved with the next valid task
  (step 4, "Call the plumber" due 2026-12-10). That matches the spec ("a refused add leaves what's in the
  box as it is") and the existing empty-title behaviour, but a user might not notice the leftover date.
- The browser collapses the spaces around "  milk  " when displaying it, so it looks like "milk".
- One 404 for a static resource on first load (the favicon), as in earlier passes.
- Process: the first attempt to open the browser failed because another parallel session held the shared
  Chrome DevTools MCP profile; retried once it was released.

Screenshot after step 7: [smoke-test.png](smoke-test.png)
