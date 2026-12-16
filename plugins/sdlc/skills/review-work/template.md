# Review: <title> (#<issue>)

PR: [#<n>](<PR URL>)
<On "approve for merge": Approved for merge by <approver> on <date> (in chat)>

## Findings
<Every review before and after the PR, one table: sdlc:code-reviewer, the PR's automated review, human reviewers, CI, and
problems found by verify that were fixed. Label the source exactly as below (the check names are the profile's
github.ciCheck and github.reviewCheck). Say once above the table when the user agreed to the decisions.>

| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | `sdlc:code-reviewer` agent / `<review check>` / <reviewer> / CI / Verify | | Fixed / Waived / Rejected / New issue #<n> | <reason, commit> |
| — | CI `<CI check>` | Pass / Fail on `<sha>` (<time>) | — | |
| — | `<review check>` | Pass on `<sha>` (<time>), PR comment: "<first line>" | — | <whether it really ran> |

## Notes
<Lessons from this item. A process idea (something that should change CLAUDE.md, a rule, a template, a skill or the
plugin) also gets a dated line in `docs/process-log.md`, where `/sdlc:retro` picks it up.>
-
