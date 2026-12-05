# Review: "Remaining" counter goes wrong after deleting a finished task (#1)

PR: [#17](https://github.com/pozyx/AI-SDLC/pull/17)
Approved for merge by Martin on 2026-12-05 (his merge click on GitHub; this line added afterwards in the
Pass 2 journal PR, see [pass-2.md](../../journal/pass-2.md))

## Findings
| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | Martin (line comment, [thread](https://github.com/pozyx/AI-SDLC/pull/17#discussion_r4813646546)) | `RefreshRemainingAsync` hits the database on every click | Kept as is (Martin resolved the thread) | One small `COUNT` on local SQLite next to a write the click already does; in exchange the page can't drift from a reload. Counting `items` in the page would move the rule into `.razor` |
| 2 | Verify (Claude's driving slip) | List rows have no `@key`, so Blazor reuses rows by position after a delete | Deferred | Not a visible bug; out of scope for #1. Follow-up issue [#18](https://github.com/pozyx/AI-SDLC/issues/18) |
| — | `claude-review` | "No issues found. Checked for bugs and CLAUDE.md compliance." (59 s) | — | Summary comment only, no inline thread; finding 1 came from the human reviewer |

## Notes
- Martin's first line comment was saved via "Start a review", so it stayed a **pending** draft that only he could see;
  it counted only after "Review changes → Comment → Submit review".
