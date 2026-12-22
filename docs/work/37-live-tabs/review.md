# Review: Open tabs and windows don't show changes made in another one (#37)

PR: [#55](https://github.com/pozyx/AI-SDLC/pull/55)
Approved for merge by Martin on 2026-12-23 (in chat)
Reviewed: `18ff205`

## Findings

| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | `sdlc:code-reviewer` agent | Docs: `docs/features.md` ("Several tabs", exceptions) says **Delete** on a task already deleted elsewhere does "no re-read". It now re-reads the list, so other changes appear too, and the message can show for another deleted task that had typed text | Fixed | Agreed by Martin on 2026-12-23 (in chat); `69b6473` |
| 2 | `sdlc:code-reviewer` agent | Test gap: no test fails if `Home.razor` stops unsubscribing when a tab closes. Closed tabs would then stay in memory and be called on every change; the `disposed` check hides it from `OtherTabClosed_ChangesKeepWorking`. `plan.md` (Risks) says this is covered | Fixed | Agreed by Martin on 2026-12-23 (in chat): page test `ClosedTab_EndsItsSubscription`, seen failing without the unsubscribe; `69b6473` |
| 3 | `sdlc:code-reviewer` agent | Suggestion: no page test fails if a keystroke in the "+ tag" box is rendered back (lost letters, #4); `RowTagInputsTests` covers it only below the page. The page's semaphore and the failed-refresh catch have no test either | Fixed (keystroke check); lock and failed refresh waived | Agreed by Martin on 2026-12-23 (in chat): one assert in the AC9 page test, seen failing when the keystroke is rendered back. Waived: a lock test would have to force exact timing and could be flaky; a failed refresh is rare, loses nothing saved, and the code is a simple catch-and-log; `69b6473` |
| 4 | `sdlc:code-reviewer` agent | Suggestion: `docs/features.md` ("Tags") says the filter clears "when a new task is added without that tag"; that's now true only for a task added in this tab | Fixed | Agreed by Martin on 2026-12-23 (in chat); `69b6473` |
| — | CI `build-and-test` | Pass on `e4cc94d` (51 s) | — | |
| — | `claude-review` | Fail on `e4cc94d`, twice (35 s, 32 s): it stopped without posting a review | Fixed outside this item | Not about this change: the project's ask rule for `gh api` denied a command the review workflow needs. Fixed in [#56](https://github.com/pozyx/AI-SDLC/pull/56), merged into this branch |
| — | CI `build-and-test` | Pass on `29e31e3` (32 s) | — | |
| — | `claude-review` | Pass on `29e31e3` (58 s), PR comment: "No issues found. Checked for bugs and CLAUDE.md compliance." | — | It really ran and posted, but its log shows one model and 6 denied actions, so probably a light review (`docs/process-log.md`) |

## Notes
- Two reviews: the whole branch up to `d2b68ff` (findings 1–4), then the batch of fixes up to `18ff205` (no findings).
- The reviewer didn't run the build, the tests or a browser; `verify.md` has those. It didn't open `smoke-test.png`.
- After the second review only `docs/` changed here, plus the merge of `main` with #56 (reviewed there). App code and tests
  are the same as in `verify.md`'s last row.
- **A change to the review workflow can't be tested by its own PR**, because the check skips itself there. #54 broke it and
  stayed green; this PR was the first to show it. Running the workflow's prompt locally, with posting blocked, showed
  the cause in a minute.
