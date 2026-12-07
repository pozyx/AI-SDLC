# Review: Search tasks by title (#5)

PR: [#23](https://github.com/pozyx/AI-SDLC/pull/23)
Approved for merge by Martin on 2026-12-07 (in chat)

## Findings
| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | `code-reviewer` agent | `VisibleItems` re-ran the filter on each read, twice per render | Fixed | `5bf1260`: a local list computed once at the top of the markup |
| 2 | `code-reviewer` agent | Service tests build `TodoService(null!, …)` instead of using `TestDb` (tests/CLAUDE.md) | Waived | `MatchesSearch` needs no DB; chosen in the plan. Breaks loudly if the rule ever touches the DB |
| 3 | `code-reviewer` agent | Spaces (AC4, AC5), `%`/`_` (AC7) and Č/č (AC3) are only tested at service level, not through the page | Waived | The page only calls `MatchesSearch`; browser verify covered all three |
| 4 | `code-reviewer` agent | `@search.Trim()` would throw if `search` ever became `string?` | Waived | Non-null `string`; `@bind` gives `""`, never null |
| 5 | `code-reviewer` agent | Red-first can't be confirmed from history (tests and code in one commit) | Noted | Seen in this session: 23 new tests red (stub / missing search box) before the code; see the test-writer report in the session |
| 6 | Verify | One 404 on first load (no favicon); "form field should have an id or name" notices | Waived | Already there before #5, same as in #3's review |
| — | CI `build-and-test` | Pass (19 s) | — | |
| — | `claude-review` (on `5bf1260`) | Pass (58 s), PR comment: "No issues found. Checked for bugs and CLAUDE.md compliance." | — | Agrees with the code-reviewer agent; no inline comments |

## Notes
- The #18 risk (no `@key`) was tested on purpose: the browser verify shifted rows by changing the search, and
  checkbox and done/overdue state stayed with each task. No evidence for #18 from this item; it stays open.
- Lesson for the spec template: a text-matching feature needs explicit non-ASCII and wildcard-character cases.
  They decided the design here (C# instead of SQL `LIKE`).
- Red-first in one commit hides the evidence. Next time, commit the red tests separately before the code.
