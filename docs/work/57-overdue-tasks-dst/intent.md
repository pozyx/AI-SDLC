# Intent: Overdue tasks are marked at midnight when the clocks change (#57)

Status: unattended, to be approved with the PR
Issue: [#57](https://github.com/pozyx/AI-SDLC/issues/57)

## Problem
An open page marks tasks as overdue at midnight without a reload ([#3](https://github.com/pozyx/AI-SDLC/issues/3),
AC12). `TimeUntilNextDay()` in `src/TodoApp/Services/TodoService.cs` works out the wait by subtracting local clock
times, but the timer in `src/TodoApp/Components/Pages/Home.razor` counts real time. On the day the clocks go forward
the day has 23 hours, so the page refreshes at 01:00. On the day they go back the day has 25 hours, so it refreshes at
23:00 and then waits again. Reloading the page always shows the right state.

It matters only when the page stays open over that night and the server runs in a time zone with daylight saving. Not
reproduced; found by reading the code. The tests use a clock in UTC, so they can't show it.

## Who it's for
Whoever keeps the page open overnight in a daylight-saving time zone. Nobody else sees a change.

## Success criteria
- Over the night the clocks go forward, tasks that become overdue are marked at midnight, not at 01:00.
- The same holds for the night they go back, and for a normal night.
- Tests use a time zone with daylight saving and fail without the fix.

## Out of scope (decided in the issue)
- "Midnight" is the start of the new day in the server's time zone, as today. The browser's time zone is out of scope.
- Where the clocks change exactly at midnight, tasks are marked at the first moment of the new day.
