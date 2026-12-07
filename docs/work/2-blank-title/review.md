# Review: Can add a task with a blank title (#2)

PR: [#24](https://github.com/pozyx/AI-SDLC/pull/24)
Approved for merge by Martin on 2026-12-07 (in chat)

## Findings
| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | `code-reviewer` agent | AC5 test only asserted the error was gone at the end, so "cleared" and "never shown" looked the same | Fixed | `e6b28ff`: asserts the error after the blank add, then titles "A", "B"; checked red without the fix, green with it |
| 2 | `code-reviewer` agent | Tests and fix are in one commit, so "failing test first" isn't visible in the history | Waived | Red run (9 failed / 31 passed) recorded in the PR description; same practice as #1 |
| 3 | `code-reviewer` agent | plan.md said AC5 would be green before the fix; it was red | Waived (plan was wrong, test is right) | The blank row was stored, so a later valid add gave 3 rows. Plan left as approved; noted here and in the PR |
| 4 | Plan risk / `code-reviewer` | `IsNullOrWhiteSpace` also refuses non-breaking space and other Unicode whitespace | Waived | Stricter than the spec, never looser; out of scope per intent |
| 5 | Verify | A due date picked during a refused add stays in the form and is saved with the next valid task | Waived for this PR | Matches spec and existing empty-title behaviour; candidate for a new issue if Martin wants it |
| 6 | Verify | The browser collapses spaces around a title ("  milk  " shows as "milk") | Waived | Display only; stored as typed per AC4 |
| — | `claude-review` (CI) | "No issues found" | — | Shallow pass, as on #12; finding 1 came from the local `code-reviewer` |
| — | `build-and-test` (CI) | Green | — | 40/40 locally as well |

## Notes
- First work item with the `test-writer` and `code-reviewer` subagents. The test-writer's red run caught the
  plan's wrong guess about AC5; the code-reviewer found a test that passed for a weaker reason than its name
  claimed. Lesson: when a test is red before the fix, also check it asserts what its name says.
- Parallel sessions share the Chrome DevTools MCP profile: verify failed to open a browser while another
  session held it. Candidate change: run that MCP with `--isolated` (Martin's call, config change).
- F2 (tags, #4) is likely to touch `AddAsync` and the same test files; whichever PR merges second rebases.
