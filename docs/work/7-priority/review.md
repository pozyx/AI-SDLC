# Review: Task priority, and sorting by priority (#7)

PR: [#32](https://github.com/pozyx/AI-SDLC/pull/32), also closes [#18](https://github.com/pozyx/AI-SDLC/issues/18)
Approved for merge by Martin on 2026-12-09 (in chat)

## Findings
Martin agreed to the decisions on findings 3–8 in chat on 2026-12-09, before the PR was opened.

| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | Implementer | `DeleteTask_RowAbove_KeepsRowElement` (#18) failed with `@key` too, so it couldn't show whether the fix works | Test dropped | The plan allowed for it; checked in the browser instead; `1104048` |
| 2 | Verify | In a 390px window the date and ✕ were cut off: too wide before #7, worse with the dropdown | Fixed | Rows wrap; re-checked in the browser; `07a508e` |
| 3 | `code-reviewer` agent | No automated test protects `@key`, so #18 and the "right box is ticked" part of AC13 have only browser evidence | Accepted, noted in PR | bUnit can't show it. A copy of the app without `@key` failed the same browser checks (verify steps 6 and 10) |
| 4 | `code-reviewer` agent | Changing the priority of a task that was deleted elsewhere causes an unhandled error | New issue [#31](https://github.com/pozyx/AI-SDLC/issues/31) | Ticking, due dates and adding tags already had the same problem; one fix should cover them all |
| 5 | `code-reviewer` agent | `verify.md` doesn't say whether the AC21 test was tried with a wrong default, as planned | Fixed | It was, and it failed as it should; note added in `f19bace` |
| 6 | `code-reviewer` agent | `AddTask_ClearsTagFilter_KeepsPriorityOrder` would pass even if the filter weren't cleared | Rejected | Wrong: Tax and Photos don't have the chosen tag, so they would be hidden and the test would fail |
| 7 | `code-reviewer` agent | AC5's bold and colour are checked only in the browser | Accepted | The page test checks the class; the look needs eyes (verify step 13) |
| 8 | `code-reviewer` agent | AC9, AC10 and AC19 weren't checked in the browser with their exact lists | Accepted | Covered by automated tests |
| — | CI `build-and-test` | Pass on `f19bace` (27 s) | — | |
| — | `claude-review` | Pass on `f19bace` (1 min 20 s), PR comment: "No issues found. Checked for bugs and CLAUDE.md compliance." | — | No workflow file changed, and the comment is there, so it really ran |

## Notes
- **Red before the fix isn't enough.** `test-writer` reported the #18 test as proof because it was red without `@key`. It was red
  with `@key` too. A test shows something only once it has also been seen green for the right reason.
- **A control makes a browser check stronger.** Running the same steps on a copy without the fix showed that they can fail, and
  turned #18 from "no visible bug" into a visible one. It cost a few minutes.
- **Read what a reviewer didn't check.** The first `code-reviewer` report said "no bugs", but its last section said that it hadn't read
  the tests or the CSS, which are most of the diff. It was sent back to finish. Candidate for its instructions: read every changed
  file except generated ones before reporting.
