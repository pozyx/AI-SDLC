# Review: Overdue tasks are marked at midnight when the clocks change (#57)

Merge approval: on GitHub, 1 required, requested from pozyx on 2026-12-23

## Findings
| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| none | `sdlc:code-reviewer`, on `7e3c5ff` | No findings (it did not run the build or tests; I did, see `verify.md`) | n/a | n/a |

Reviewed: `7e3c5ff`. Only `docs/` changed after it.

## Notes
- The ambiguous-midnight branch in `TimeUntilNextDay()` has no test (see `verify.md`).
- The tests need tzdata for `Europe/Prague` and `Asia/Beirut`; present here and on Ubuntu runners.
