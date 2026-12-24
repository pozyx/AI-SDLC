# Verify: The Add button has no pointer cursor (#58)

Status: unattended, to be approved with the PR
Spec: [spec.md](spec.md), plan: [plan.md](plan.md). Verified on commit `e7801f2`, 2026-12-24.

## Build and tests
`dotnet build && dotnet test` on `e7801f2`: build clean; 240 passed, 0 failed, 0 skipped.
On `175bf08` (red tests, before the fix): 239 passed, 1 failed (`AddButton_InStylesheet_SetsPointerCursor`).

AC4, added on the PR in `da8697a` (test only, `app.css` unchanged): `dotnet build && dotnet test` on `da8697a`: build
clean; 244 passed, 0 failed, 0 skipped. The 4 new cases were green from the start, so each was seen red in a scratch
copy of `da8697a` whose `app.css` had `cursor: pointer` removed from the `.todo-sort, .todo-export, .todo-filter button`
rule and from `.todo-tag button`: 4 failed (one per selector), the Add and ✕ tests passed.

## Acceptance criteria
| AC | Covered by | Result |
|---|---|---|
| AC1 | `StylesheetTests.AddButton_InStylesheet_SetsPointerCursor` (seen red on `175bf08`), steps 1–2 | Pass |
| AC2 | `StylesheetTests.DeleteButton_InStylesheet_SetsPointerCursor`, steps 1–2 | Pass |
| AC3 | steps 1–2 | Pass |
| AC4 | `StylesheetTests.OtherClickableControl_InStylesheet_SetsPointerCursor` (4 cases, seen red in a scratch copy, see above) | Pass |
| — (refused add) | step 3 | Pass |

## Browser smoke test
Driven by Claude in a real browser (Chrome DevTools MCP). App: commit `e7801f2`, started from the profile's `app`
settings on port 5358, with throwaway data in a new temp folder. Setup: one task "milk", added through the form.
**Control:** the same app and data on `175bf08`, whose `app.css` is the same as `main`'s (`45a1daa`); measured first,
then the app was stopped, the fix applied and the app restarted. Same port, same data.

Readings are `getComputedStyle` and `getBoundingClientRect` (x, y, width, height in px) from the page.

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | 1280 px wide: cursor of **Add** and of milk's ✕; box of **Add**, of its text, of the form's boxes, of the row | Add and ✕ `pointer` (AC1, AC2); boxes as on control (AC3) | Pass: Add `pointer`, ✕ `pointer`; Add `856.3,153.4,39.7,41`, text `864.3,166.4,23.7,15`, `text-align: center`; form boxes and row identical to control. **Control fails:** Add `default` (✕ `pointer`) |
| 2 | Same at 360 px wide (the form wraps, Add on the third line) | as step 1 | Pass: Add `pointer`, ✕ `pointer`; Add `120,202.4,39.7,39`, text `128,214.4,23.7,15`; form boxes and row (`16,349.4,328,63`) identical to control. **Control fails:** Add `default` |
| 3 | Click **Add** with an empty title | "Title is required." shown; Add still `pointer` | Pass |

## Findings
None.

## Notes
- AC4 had no new browser run: it adds a test only, and `app.css` and the markup are the same as at `e7801f2`.
- The button's computed `display` changed from `flex` to `block` (it was in the `.todo-meta` rule by mistake); every
  measured box and the text's position stayed the same to 0.1 px. `.todo-meta` is still `display: flex`, cursor `auto`.
- The screenshot can't show the mouse cursor itself; the cursor was read from the computed style.
- The only console error was a 404 for `/favicon.ico`, on the control as well.

Screenshot: [smoke-test.png](smoke-test.png) (the page at 1280 px after step 3: the add form, the message, the "milk" row)
