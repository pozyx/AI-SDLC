# Verify: "Remaining" counter goes wrong after deleting a finished task (#1)

Smoke test in a real browser, driven by Claude through the Chrome DevTools MCP, 2026-12-05.
App: commit `46445c4`, Development mode, port 5299, throwaway SQLite DB in the session scratchpad (not
Martin's `todos.db`). Martin chose to have Claude drive; he plays tester and checks this record.

| # | Step | Expected | Result |
|---|---|---|---|
| 1 | Add A, B, C | "3 remaining" | Pass |
| 2 | Tick A, delete A (AC1, the reported bug) | "2 remaining" (the bug showed 1) | Pass |
| 3 | Delete an open task (AC2) | Drops by one: "1 remaining" | Pass (see note 1) |
| 4 | Add D; tick B and D; delete D, then B (AC3) | "0 remaining" after each delete, never negative; empty-list text | Pass |
| 5 | Add E, F; tick E (1), untick E (2), tick F (1) | Counter follows each change | Pass |
| 6 | Reload the page (AC4) | Same as before reload: "1 remaining", E open, F done | Pass |
| 7 | Submit an empty title (edge case) | "Title is required.", nothing added, counter stays 1 | Pass |

Notes:
1. Step 3 was meant to delete B, but C was deleted: Claude clicked with an element id from a snapshot
   taken before A's row was removed. Blazor reuses the `<li>` elements by position (the list has no
   `@key`), so that button had become "Delete C". C was open too, so AC2 is still covered; from then on
   Claude took a fresh snapshot before each click. A test-driving slip, not an app failure.
2. Console: the same harmless observations as #3's verify (one 404, probably the favicon; "form field
   should have an id or name"). No errors from the app.

Candidate follow-up (not part of #1): add `@key="item.Id"` to the list rows, so Blazor keeps each row's
DOM element with its task. Not a visible bug today, but it can matter for focus or in-progress input when
rows are removed.

Screenshot after step 7: [smoke-test.png](smoke-test.png).
