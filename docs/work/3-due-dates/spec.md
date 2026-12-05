# Spec: Due dates, with overdue tasks highlighted (#3)

Status: approved by Martin on 2026-12-05; amendment (AC10–AC12) approved by Martin on 2026-12-05
Intent: [intent.md](intent.md)

## Behaviour
- **Adding:** next to the title box there's an optional date box. Leaving it empty adds the task
  with no due date, exactly as today.
- **Each row** shows a date box with the task's due date (empty if it has none). Changing it saves
  the new date straight away; emptying it clears the due date.
- **Overdue:** a task is overdue when its due date has passed and it isn't done. A task due today is
  not overdue; it becomes overdue at 00:00 local time the day after its due date. An overdue row shows
  its date in red and an "Overdue" label next to it, so it doesn't rely on colour alone.
- A due date is a calendar date with no time of day. A date in the past is allowed; the task is
  simply overdue straight away.
- The list keeps its current order. The "N remaining" counter is not affected by due dates.

## Edge cases
- A task with no due date is never overdue.
- Completing an overdue task removes the highlight; un-completing it brings the highlight back.
- Clearing the due date of an overdue task removes the highlight.
- Tasks created before this change have no due date and behave exactly as before.
- A page left open across midnight updates the highlight by itself at 00:00, without a reload or a click.
- Adding a task with an invalid title fails as today, whether or not a date was entered.

## Acceptance criteria
1. **AC1:** Given the add form, when I add a task with a title and no date, then it's saved with no due date and isn't overdue.
2. **AC2:** Given the add form, when I add a task with a title and a date, then it's saved with that due date.
3. **AC3:** Given a task, when I set or change its due date, then the new date is saved and shown after a page reload.
4. **AC4:** Given a task with a due date, when I clear it, then it has no due date after a page reload.
5. **AC5:** Given an open task due yesterday, then it shows as overdue (red date and "Overdue" label).
6. **AC6:** Given an open task due tomorrow, then it doesn't show as overdue.
7. **AC7:** Given a completed task due yesterday, then it doesn't show as overdue.
8. **AC8:** Given an open task with no due date, then it doesn't show as overdue.
9. **AC9:** Given a database created before this change, when the app starts, then existing tasks load with no due date.

### Added after the manual check (2026-12-05)
Martin's review: the day boundary was untested and unspecified, and a page left open overnight would
stay wrong until reloaded.
10. **AC10:** Given an open task due today, at any time today (00:00 to 23:59), then it doesn't show as overdue.
11. **AC11:** Given an open task due yesterday, at 00:00 today, then it shows as overdue.
12. **AC12:** Given the page is open, when local midnight passes, then the highlight updates without a reload.
