# Plan: Overdue tasks are marked at midnight when the clocks change (#57)

Status: unattended, to be approved with the PR
Spec: [spec.md](spec.md). Written without plan mode (unattended run).

## Design choices
- **Compute the next midnight as an instant, then subtract UTC.** In `TodoService.TimeUntilNextDay()`: take the local
  date's next midnight (`now.Date.AddDays(1)`, unspecified kind), convert it to UTC with the clock's `LocalTimeZone`, and
  return that minus `GetUtcNow()`. Both sides are real time, which is what the page's timer counts.
- **Midnight that doesn't exist** (`IsInvalidTime`): `GetUtcOffset` returns the offset from before the jump, so
  `midnight - offset` is the instant of the jump, the first moment of the new day (the issue's decision).
- **Midnight that happens twice** (`IsAmbiguousTime`): use the larger offset, which gives the earlier instant, the first
  00:00.
- **No change to `ITodoService`, `Home.razor` or the overdue rule.** Only the calculation was wrong.
- **Page test with a clock that moves** (`tests/TodoApp.Tests/ManualClock.cs`, added on review): `FixedClock` can't move,
  so the page's timer could never fire in a test. `ManualClock` has a real zone and fires its one-shot timers as a test
  advances it. No package for it (`FakeTimeProvider`), to keep the test project's dependencies as they are.
- Turned down: reading the zone from `TimeZoneInfo.Local` (the clock already owns its zone, and tests need to inject it).

## Steps
1. Tests first (`tests/TodoApp.Tests/NextDayDstTests.cs`), with a clock that has a real DST zone; red against the old code.
   Commit alone.
2. Fix `TimeUntilNextDay()`; tests green.
3. Product docs: `docs/features.md` line 47 gets "also on the nights the clocks change".
4. Verify, review, PR.

## Files touched
- `src/TodoApp/Services/TodoService.cs`; `tests/TodoApp.Tests/NextDayDstTests.cs` (and a small test clock);
  `tests/TodoApp.Tests/OverdueAtMidnightPageTests.cs` and `tests/TodoApp.Tests/ManualClock.cs` (added on review);
  `docs/features.md`; `docs/work/57-overdue-tasks-dst/`. `docs/user-guide.md`: no change (nothing the user does differs).

## Test plan
| AC | Test |
|---|---|
| AC1–AC5 | `NextDayDstTests`, one theory row per case, with `Europe/Prague` and `Asia/Beirut` (clocks change at midnight; Cuba's rules were too unstable) |
| AC6 | The existing `TimeUntilNextDay_ReturnsTimeToNextMidnight` |
| AC7 | `OverdueAtMidnightPageTests` (added on review: no existing page test covered the refresh) |
| AC8 | `NextDayDstTests.TimeUntilNextDay_MidnightHappensTwice_WaitsForTheFirst`, `Atlantic/Azores` (added on review) |

## Risks
- Time zone data missing on a machine (`TimeZoneNotFoundException`): the tests would fail loudly; CI's Ubuntu has tzdata.
- Timer firing a moment early would see the old date: unchanged from today, out of scope.
