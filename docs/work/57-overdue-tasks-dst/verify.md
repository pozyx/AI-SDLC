# Verify: Overdue tasks are marked at midnight when the clocks change (#57)

Status: unattended, to be approved with the PR
Spec: [spec.md](spec.md), plan: [plan.md](plan.md). Verified on commit `7e3c5ff`, 2026-12-23.

## Build and tests
`dotnet build`: 0 warnings, 0 errors. `dotnet test`: 235 passed, 0 failed, 0 skipped (225 before, plus 10 new).
Before the fix, the red tests (commit `3621850`): 4 failed (Prague 03-29 00:30, Prague 10-25 00:30, Prague repeated
hour first pass, and one Havana row; Havana was replaced by Beirut afterwards, see the plan).

## Acceptance criteria
| AC | Covered by | Result |
|---|---|---|
| AC1 | `NextDayDstTests.TimeUntilNextDay_FollowsTheClocksChanging` (Prague, 03-28/03-29 rows) | Pass; the 03-29 00:30 row failed on the old code |
| AC2 | same theory, Prague 10-25 rows | Pass; the 00:30 row failed on the old code |
| AC3 | `TimeUntilNextDay_InTheRepeatedHour` | Pass; first pass failed on the old code |
| AC4 | same first theory, Beirut rows | Pass |
| AC5 | `TimeUntilNextDay_WhereTheClocksGoBackAtMidnight` | Pass; added after the red run, so not seen red (by hand: the old code gives 30 min, the test expects 90) |
| AC6 | existing `TimeUntilNextDay_ReturnsTimeToNextMidnight` | Pass, unchanged |
| AC7 | `OverdueAtMidnightPageTests.OpenPage_NewDayStartsOnTheNightTheClocksGoForward_MarksTaskOverdue` (added on review, `b92b15f`) | **Not run** (see Re-verification). Correction: this row first said existing page tests covered the refresh; none did |
| AC8 | `NextDayDstTests.TimeUntilNextDay_MidnightHappensTwice_WaitsForTheFirst` (Azores; added on review, `b92b15f`) | **Not run** (see Re-verification). Passes on the old code too by design; it guards the first-00:00 choice |
| Browser smoke test | none | **Not run (unattended)**: the change is only a calculation; nothing in the UI differs |

## Re-verification
| Commit | What changed | Build and tests | Result |
|---|---|---|---|
| `b92b15f` | PR review: spec edge cases fixed, AC7 is now a page test (with `tests/TodoApp.Tests/ManualClock.cs`), new AC8 | **Not run**: `dotnet` is not allowed in this `@claude` run, and the PR's CI run for this push is waiting for a maintainer to approve it (`action_required`) | Open until CI is green. Checked by hand only: expected values worked out from tzdata (`zdump`), and a fresh `sdlc:code-reviewer` traced compile and pass/fail by hand |
| `f373ed4` | Only `docs/` since `b92b15f`. Row added after the merge, by the retro of 2026-12-24 | CI on the PR: [pass](https://github.com/pozyx/AI-SDLC/actions/runs/51381832210) | **AC7 and AC8: pass.** Nothing is open any more |
