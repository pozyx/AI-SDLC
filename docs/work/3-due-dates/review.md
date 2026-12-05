# Review: Due dates, with overdue tasks highlighted (#3)

PR: [#12](https://github.com/pozyx/AI-SDLC/pull/12)
Merge approved by Martin on 2026-12-05

## Findings
| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| 1 | Martin (manual check) | Day boundary unspecified and untested; a task due today showed as overdue (B3) | Fixed | Spec AC10–AC11, tests first (red), fix `156ef09` |
| 2 | Martin (manual check) | A page left open overnight keeps a stale highlight | Fixed | Spec AC12, midnight timer `156ef09` |
| 3 | Claude (this session) | Timer callback can re-arm after `Dispose()`, leaving an orphan timer | Fixed by `@claude` from a PR comment | `99d8fc6` |
| 4 | `@claude` (its own note) | Flag check and re-arm aren't atomic: one extra timer can fire once, then stops | Waived | Harmless (one extra re-render); a lock isn't worth it here |
| 5 | `@claude` (its own note) | No unit test for the component's timer | Waived | Delay logic is tested (`TimeUntilNextDay_*`); a component test needs bUnit, out of scope |
| 6 | Claude (this session) | The new `disposed` field sits between the comment and the method it describes | Waived | Cosmetic |
| 7 | Verify | Chrome hint: 4 form fields without `id`/`name`; one 404 on first load (probably favicon, also in v0) | Waived | Harmless; candidate for a later clean-up |
| — | `claude-review` (1st run) | "No issues found" (Sonnet 5.5, 4 turns, 13 s) | — | Shallow pass; findings 1–3 came from people and this session |
| — | `claude-review` (on `99d8fc6`) | Failed: bot actor not allowed | Fixed in workflow | PR #14 (`allowed_bots`); re-runs on the next human push |
| — | `claude-review` (on `af2bbe5`) | Green, but 3 turns, 7 s, no comment posted | — | Most likely skipped because it had already commented on #12; `99d8fc6` got no AI review, only Claude's and Martin's read |

## Notes
- Two workflow fixes were needed before `@claude` could work end to end: write permissions (PR #13) and
  `allowed_bots` for the review (PR #14). GitHub also held the bot's runs for approval (first-time contributor).
- The strongest findings came from Martin asking "what about midnight?", not from the AI review.
  Lesson: date rules in a spec need a "today" and a "just after midnight" case.
