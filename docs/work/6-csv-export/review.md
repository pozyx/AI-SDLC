# Review: Export tasks to CSV (#6)

PR: [#43](https://github.com/pozyx/AI-SDLC/pull/43)
Approved for merge by Martin on 2026-12-20 (in chat)

## Findings
Martin agreed to the decisions in chat on 2026-12-20, before the PR was opened (finding 1 fix; "accept all as proposed"
for 2 and 3).

| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | `sdlc:code-reviewer` agent | `Assert.NotEqual(0, milk.Id)` in `Export_TwoTasks_FileNameAndExactContent` checks nothing about the export; `milk` otherwise unused | Fixed | Assert and variable removed in `6d02a21`; AC1 and AC13 rows re-verified and re-approved (`35dc326`, `975b572`) |
| 2 | `sdlc:code-reviewer` agent | No automated test covers the `/export.csv` endpoint (`Program.cs`): a route rename or content-type change wouldn't fail a test | Waived | The plan's choice: three lines of wiring, all rules in the service; curl checked `Content-Type` and `Content-Disposition` in verify step 1 |
| 3 | `sdlc:code-reviewer` agent | A cell starting with a tab or CR gets no `'` prefix | Rejected | Not a defect: matches the spec and the plan's Risks; a title typed in the box can't start with either |
| 4 | `sdlc:code-reviewer` agent (fresh, on the fix, `35dc326`) | No findings | — | AC1 test still asserts the file name and exact content |
| — | CI `build-and-test` | Pass on `975b572` (2026-12-20 15:57 UTC, 29 s) | — | `hook-tests` also passed (21 s) |
| — | `claude-review` | Pass on `975b572` (2026-12-20 15:57 UTC, 37 s), PR comment: "No issues found. Checked for bugs and CLAUDE.md compliance." | — | No workflow file changed, and the comment is there, so it really ran |

## Notes
- **A one-line test fix still costs a loop.** Removing a dead assert meant re-verifying two rows, a new approval and a
  fresh `code-reviewer`. That is the rule working as intended: cheap here because the re-verify could point at an
  unchanged production diff (`git diff --stat 65492c0 6d02a21 -- src/ tests/`).
- **Keep the verify status line in its standard form.** The re-approval first went into the status line; Martin had it
  put back to `Status: approved by … (in chat)` and the "re-approved for `6d02a21`" detail moved into the
  re-verification section. Process-log line added.
- **The spreadsheet part of AC5–AC7 rests on Martin's report in chat** (verify step 9); Claude had no spreadsheet.
