# Verify: Tags, and filtering the list by tag (#4)

Smoke test in a real browser, driven by Claude through the Chrome DevTools MCP, 2026-12-07.
App: commit `a40b592`, Development mode, port 5301, throwaway SQLite DB in the session scratchpad (not
Martin's `todos.db`). The DB was created at migration `AddDueDate` (before tags) with one task in it, so
the app's start-up migration to `AddTags` ran on existing data.

**First run (commit `d5d1452`) failed at step 4:** typing `Side   Project` into a row's "add tag" box and
pressing Enter saved the tag `sect`. The box sent every keystroke to the server and re-set its `value` on
each re-render, so over the Blazor Server round trip the re-render overwrote letters typed in between.
The bUnit tests couldn't see it (no network, no key-by-key typing). Fixed in `a40b592`: the box is its
own `<form>` with `@bind` (on change), Enter submits it; the page test now submits that form. Everything
below is the second run, from a fresh DB.

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | Open the app on the pre-tags DB | Old task loads with no tags, no filter bar (AC18, AC17) | Pass |
| 2 | Add "Water plants" with tags `  Home ,GARDEN,, home` | Saved as `garden`, `home`, sorted, once each (AC2, AC3, AC4) | Pass |
| 3 | Add "Write report" with `Work` | Tag `work`; filter bar `garden, home, work` | Pass |
| 4 | Old task row: type `Side   Project, Home`, Enter | Tags `home`, `side project`; box cleared; no task added by the add form (AC6) | Pass |
| 5 | "Water plants" row: type `HOME`, Enter | Still one `home` (AC7) | Pass |
| 6 | Complete "Water plants", choose `home` | Old task + done "Water plants" only; `home` pressed (AC10) | Pass |
| 7 | Counter while filtered | "2 remaining" = all open tasks, not just shown (AC16) | Pass |
| 8 | Add "Buy soil" with `garden, home` while `home` filter on | Filter stays, new task shows (AC15) | Pass |
| 9 | Add "Call bank" without tags while `home` filter on | Filter clears, all 5 tasks show (AC14) | Pass |
| 10 | Choose `side project`, remove it from the old task | Filter clears, `side project` gone from bar (AC12, AC8) | Pass |
| 11 | Choose `work`, delete "Write report" | Filter clears, `work` gone from bar (AC13) | Pass |
| 12 | Choose `garden`, then "Show all" | Only `garden` tasks, then all tasks (AC11) | Pass |
| 13 | Add a task with `home, abcdefghijklmnopqrstuvwxyz12345` (31 chars) | Error "A tag must be at most 30 characters…", no task added, input kept (AC5) | Pass |
| 14 | Choose `home`, reload | Filter gone; all tags from steps 2–10 still there (AC6, AC8) | Pass |

Not covered: AC9 only in part (bar order seen in steps 3 and 10; distinct/sorted is also in `TagFilterTests`).
AC1 (no tags) seen for "Call bank"; also covered by `Add_WithoutTags_StoresNoTags`.

Observations (not failures):
- **Layout (fixed after the run, at Martin's request):** the add form had four controls and was wider
  than the 32rem column, so the Add button stuck out and the page scrolled sideways; long chips like
  `side project ✕` wrapped inside the chip. Fix in `app.css`: the add form wraps (title on its own line,
  date + tags + Add on the next), chips don't wrap. Re-checked in the browser on port 5301: no sideways
  scroll, chips on one line. The screenshot below is from that re-check.
- Chrome's console issue "A form field element should have an id or name attribute" now counts more
  inputs (the tags box and one per row). Same harmless issue as in #3.
- One 404 for a static resource on first load (favicon), as in #3.

Screenshot after the layout fix, filter `home` active: [smoke-test.png](smoke-test.png).
