# Verify: Overdue tasks are marked at midnight when the clocks change (#57)

Status: unattended, to be approved with the PR
Spec: [spec.md](spec.md), plan: [plan.md](plan.md). Verified on commit `7e3c5ff`, 2026-12-23.

## Build and tests
`dotnet build`: 0 warnings, 0 errors. `dotnet test`: 235 passed, 0 failed, 0 skipped (225 before, plus 10 new).
Before the fix, the red tests (commit `3621850`): 4 of the 10 new tests failed (Prague 03-29 00:30, Prague 10-25 00:30,
Prague repeated hour first pass, Beirut 10-24 23:30 first pass was not in that run; see note below).

## Acceptance criteria
| AC | Covered by | Result |
|---|---|---|
| AC1 | `NextDayDstTests.TimeUntilNextDay_FollowsTheClocksChanging` (Prague, 03-28/03-29 rows) | Pass; the 03-29 00:30 row failed on the old code |
| AC2 | same theory, Prague 10-25 rows | Pass; the 00:30 row failed on the old code |
| AC3 | `TimeUntilNextDay_InTheRepeatedHour` | Pass; first pass failed on the old code |
| AC4 | same first theory, Beirut rows | Pass |
| AC5 | `TimeUntilNextDay_WhereTheClocksGoBackAtMidnight` | Pass; added after the red run, so not seen red (by hand: the old code gives 30 min, the test expects 90) |
| AC6 | existing `TimeUntilNextDay_ReturnsTimeToNextMidnight` | Pass, unchanged |
| AC7 | `git diff main...HEAD -- src/TodoApp/Components` is empty; existing page tests | Pass |
| Browser smoke test | none | **Not run (unattended)**: the change is only a calculation; nothing in the UI differs |

Not covered by a test: a midnight that happens twice (the clock going from 01:00 back to 00:00). The code handles it
(earliest instant); no zone with stable rules for it was found.
