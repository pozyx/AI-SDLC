# Spec: Overdue tasks are marked at midnight when the clocks change (#57)

Status: unattended, to be approved with the PR
Intent: [intent.md](intent.md)

## Behaviour
`ITodoService.TimeUntilNextDay()` returns the real time (what a timer counts) from now until the first moment of the
next calendar day in the clock's local time zone. The page schedules its refresh with it, so it fires at the day change
on every night. Only the calculation changes; the page, the overdue rule (`IsOverdue`) and the UI stay as they are.

## Edge cases
- **Clocks go forward (23-hour day):** before the change the wait is an hour shorter than the clock suggests (at 00:30,
  22 h 30 min, not 23 h 30 min); after it, the wait is what the clock suggests (at 12:00, 12 hours). The evening
  before, at 23:30, it is 30 minutes.
- **Clocks go back (25-hour day):** before the change the wait is an hour longer (at 00:30, 24 h 30 min, not 23 h 30
  min); after it, at 12:00, it is 12 hours.
- **Change at midnight, forward** (00:00 does not exist, the clock jumps to 01:00): the new day starts at the jump,
  so the wait ends there, not an hour after it.
- **Change at midnight, back** (the clock goes from 00:00 to 23:00, so the evening hour happens twice): the new day starts after the second time, when the date really changes.
- **Midnight happens twice** (the clock goes from 01:00 back to 00:00): the new day starts at the first 00:00.
- **During the repeated hour** (clocks went back): the wait is to the next day's midnight, as on any other time.
- **Normal day, UTC server:** unchanged (24 h at 00:00, 12 h at 12:00, 1 min at 23:59).

## Acceptance criteria
`TimeUntilNextDay()` is checked with a clock whose local time zone has daylight saving. Times are local; "wait" is real
time. Zones: `Europe/Prague` (2026: forward on 03-29 at 02:00, back on 10-25 at 03:00), `Asia/Beirut` and `Atlantic/Azores`.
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
7. **AC7 (the page):** An open page marks a task overdue by itself when the new day starts, on a night the clocks
   change: in Prague, a page opened at 03-29 00:30 with a task due 03-29 shows it as overdue **22 h 30 min of real time
   later** (03-30 00:00), not an hour after that. `Home.razor` itself doesn't change.
8. **AC8 (midnight happens twice):** In the Azores (`Atlantic/Azores`, 2026: back on 10-25 at 01:00 → 00:00), the wait
   is 30 min at 10-24 23:30 (the new day starts at the first 00:00, not 1 h 30 min at the second) and 12 h at 10-24 12:00.

The bold cases fail with the old calculation (AC7: the old wait, 23 h 30 min, has not ended at 22 h 30 min). AC8 passes with the old calculation too; it guards the choice of the first 00:00 in the new one.
