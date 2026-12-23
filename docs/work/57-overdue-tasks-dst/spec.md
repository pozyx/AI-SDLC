# Spec: Overdue tasks are marked at midnight when the clocks change (#57)

Status: unattended, to be approved with the PR
Intent: [intent.md](intent.md)

## Behaviour
`ITodoService.TimeUntilNextDay()` returns the real time (what a timer counts) from now until the first moment of the
next calendar day in the clock's local time zone. The page schedules its refresh with it, so it fires at the day change
on every night. Only the calculation changes; the page, the overdue rule (`IsOverdue`) and the UI stay as they are.

## Edge cases
- **Clocks go forward (23-hour day):** at 12:00 the wait is 11 hours, not 12; at 23:30 the wait is 30 minutes.
- **Clocks go back (25-hour day):** at 12:00 the wait is 13 hours, not 12.
- **Change at midnight, forward** (00:00 does not exist, the clock jumps to 01:00): the new day starts at the jump,
  so the wait ends there, not an hour after it.
- **Change at midnight, back** (the clock goes from 00:00 to 23:00, so the evening hour happens twice): the new day starts after the second time, when the date really changes.
- **During the repeated hour** (clocks went back): the wait is to the next day's midnight, as on any other time.
- **Normal day, UTC server:** unchanged (24 h at 00:00, 12 h at 12:00, 1 min at 23:59).

## Acceptance criteria
`TimeUntilNextDay()` is checked with a clock whose local time zone has daylight saving. Times are local; "wait" is real
time. Zones: `Europe/Prague` (2026: forward on 03-29 at 02:00, back on 10-25 at 03:00) and `Asia/Beirut`.
1. **AC1 (clocks go forward):** In Prague, the wait is 12 h at 03-28 12:00, 30 min at 03-28 23:30 and **22 h 30 min at
   03-29 00:30** (the day has 23 h).
2. **AC2 (clocks go back):** In Prague, the wait is **24 h 30 min at 10-25 00:30** (the day has 25 h) and 12 h at
   10-25 12:00.
3. **AC3 (repeated hour):** In Prague at 10-25 02:30, the wait is **22 h 30 min the first time** it is 02:30 (before the
   clocks go back) and 21 h 30 min the second time.
4. **AC4 (change at midnight, forward):** In Beirut (2026: forward on 03-29 at 00:00 → 01:00) the wait is 30 min at 03-28
   23:30: the new day starts at the jump, not an hour later. At 03-29 12:00 it is 12 h.
5. **AC5 (change at midnight, back):** In Beirut (2026: back on 10-25 at 00:00 → 23:00 the evening before), 10-24 23:30 happens
   twice. The wait is **1 h 30 min the first time** (the new day starts after the repeated hour) and 30 min the second time.
6. **AC6 (normal night):** With a UTC clock, the wait is 24 h at 00:00, 12 h at 12:00 and 1 min at 23:59, as before (the
   existing tests).
7. **AC7 (the page):** The page's timer uses `TimeUntilNextDay()` unchanged, so nothing in `Home.razor` changes (the
   existing page tests cover the refresh).

The bold cases fail with the old calculation.
