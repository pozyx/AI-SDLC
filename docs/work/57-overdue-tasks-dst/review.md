# Review: Overdue tasks are marked at midnight when the clocks change (#57)

Merge approval: on GitHub, 1 required, requested from pozyx on 2026-12-23

## Findings
| # | Source | Finding | Decision | Why / commit |
|---|---|---|---|---|
| none | `sdlc:code-reviewer`, on `7e3c5ff` | No findings (it did not run the build or tests; I did, see `verify.md`) | n/a | n/a |
| 1 | pozyx, PR comment | `spec.md` edge cases said 11/13 h at 12:00, against AC1/AC2 | Fixed | `b92b15f` |
| 2 | pozyx, PR comment | No page test covered the refresh, though spec and `verify.md` said so | Fixed: `OverdueAtMidnightPageTests` (AC7), both files corrected | `b92b15f` |
| 3 | pozyx, PR comment | No test for a midnight that happens twice | Fixed: Azores rows (AC8) | `b92b15f` |
| S1 | `sdlc:code-reviewer`, on `b92b15f` | `tests/CLAUDE.md` says "use `FixedClock`"; add when to use `ManualClock` | Waived (suggestion) | n/a |
| S2 | same | The `GetLocalNow()` assert in the page test checks the clock, not the page | Waived (suggestion; it pins the test's arithmetic) | n/a |
| S3 | same | The invalid-midnight comment in `TodoService.cs` relies on a lesser-known .NET rule | Waived (suggestion; covered by the Beirut test) | n/a |
| S4 | same | Some test names only loosely follow `Method_Condition_ExpectedResult` | Waived (suggestion) | n/a |

Reviewed: `b92b15f` (fresh `sdlc:code-reviewer`: no real problems; it could not run the build or tests either). Only
`docs/` changed after it.

## Notes
- Build and tests for `b92b15f` have not run yet: see `verify.md`, Re-verification. The PR's CI run needs a maintainer's
  approval first.
- The tests need tzdata for `Europe/Prague`, `Asia/Beirut` and `Atlantic/Azores`; present here and on Ubuntu runners.
