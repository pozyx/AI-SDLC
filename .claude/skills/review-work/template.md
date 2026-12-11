# Review: <title> (#<issue>)

PR: [#<n>](<PR URL>)
<On "approve for merge": Approved for merge by <approver> on <date> (in chat)>

## Findings
<Every review before and after the PR, one table: code-reviewer, claude-review, human reviewers, CI, and problems found by
verify that were fixed. Label the source exactly as below. Say once above the table when the user agreed to the decisions.>

| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | `code-reviewer` agent / `claude-review` / <reviewer> / CI / Verify | | Fixed / Waived / Rejected / New issue #<n> | <reason, commit> |
| — | CI `build-and-test` | Pass / Fail on `<sha>` (<time>) | — | |
| — | `claude-review` | Pass on `<sha>` (<time>), PR comment: "<first line>" | — | <whether it really ran> |

## Notes
<Lessons from this item. A process idea (something that should change CLAUDE.md, a rule, a template or a skill) also
gets a dated line in `docs/process-log.md`, where `/retro` picks it up.>
-
