# Review: Tags, and filtering the list by tag (#4)

PR: [#25](https://github.com/pozyx/AI-SDLC/pull/25)
Approved for merge by Martin on 2026-12-07 (in chat), for `5a51929`. **Superseded:** `main` (F3 search, B2 blank
title) was merged in afterwards with conflicts resolved (finding 10), so the approval has to be renewed.

## Findings
| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | Verify (1st run) | Row "add tag" box lost letters over Blazor Server: `Side   Project` saved as `sect` | Fixed | Box is its own `<form>` with `@bind`, Enter submits; `a40b592` |
| 2 | Verify | Add form wider than the column (page scrolls sideways); long chips wrap inside | Fixed (Martin's call) | Add form wraps, chips `nowrap`; re-checked in browser; `0714caf` |
| 3 | Implementer | `AddTagInRow_OnEnter_ShowsChipAndPersists` held a stale element after a re-render | Test changed | Re-finds the input; `d5d1452` |
| 4 | code-reviewer (should fix 1) | Enter-to-submit in the row box has no automated test; after finding 1 the page test submits the form directly | Waived, noted in PR | bUnit can't press Enter as a browser does; covered by verify steps 4–5 |
| 5 | code-reviewer (should fix 2) | Row actions only service-tested: ✕ with the tag still in use (AC8), duplicate in row (AC7), too-long tag in row | Fixed | 3 bUnit tests by test-writer, green at once (coverage gap, no bug); `977d958` |
| 6 | code-reviewer (should fix 3) | Two simultaneous submits of the same tag hit the unique index → `DbUpdateException` breaks the Blazor circuit | Fixed | Race reproduced by an EF command interceptor (red first); `AddTagsAsync` retries once in a fresh context; `977d958` |
| 7 | code-reviewer (nit) | `RemoveTagAsync` ignores an unknown task, `AddTagsAsync` throws | Waived | Same as `DeleteAsync`; the UI only removes stored chips |
| 8 | code-reviewer (nit) | Row tag-box text isn't pruned for deleted tasks | Waived | A few strings per page; gone with the circuit |
| 9 | Verify | Chrome hint "form field without id or name" now counts more inputs; favicon 404 | Waived | Same harmless issue as in #3 |
| 10 | Auto-fix (merge conflict) | After #23 and #24 merged: conflicts in `Home.razor` (list loop) and `app.css` | Resolved, awaiting re-approval | Tag filter AND search; filter bar moved above the empty/no-match messages so it stays when the search matches nothing; both CSS rules kept. New test `ChooseTagAndSearch_ShowsOnlyTasksMatchingBoth_BarStaysWhenNoneMatch`; 107 tests green |
| — | code-reviewer | Merge conflicts expected with F3 (#23) and B2 (#24) in `Home.razor`, `AddAsync`, `GetAllAsync` | — | Whichever merges second rebases, combines tag filter and search, re-runs all tests |
| — | `claude-review` | "No issues found. Checked for bugs and CLAUDE.md compliance." | — | No workflow file changed, so it really ran (2 min). Nothing beyond what the code-reviewer agent and verify found |
| — | CI `build-and-test` | Green on `977d958` (37 s) | — | |

## Notes
- Verify paid off again: both real bugs in this item (finding 1 and the layout) came from the browser, not
  from 69 green tests. bUnit runs without a network and doesn't type key by key, so Blazor Server
  round-trip problems are invisible to it. Candidate rule for `work-items.md`: for any text box that acts
  on Enter, verify by typing (not `fill`) in the browser.
- The stale-element rule in `work-items.md` (fresh snapshot after a re-render) applies to bUnit too
  (finding 3). Candidate for `tests/CLAUDE.md`.
- The race test only works because the fix keeps the plain `INSERT` the interceptor looks for; an
  `INSERT OR IGNORE` fix would have made it pass without testing anything. A test that "goes green"
  needs a look at why.
