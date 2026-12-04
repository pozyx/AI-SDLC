# Intent: Due dates, with overdue tasks highlighted (#3)

Status: approved by Martin on 2026-12-04
Issue: [#3](https://github.com/pozyx/AI-SDLC/issues/3)

## Problem
Every task looks the same today, so there's no way to tell what's urgent or what has slipped.
People keep deadlines in their head, and missed ones go unnoticed.

## Who it's for
A busy person with a list of everyday tasks, a few of which have a deadline. Most tasks don't.

## Success criteria
- A task can have an optional due date (a date, no time of day). Tasks without one work exactly as now.
- The user can set, change and clear a task's due date.
- Overdue tasks (due date has passed, task not done) stand out in the list at a glance.
- Done tasks never show as overdue.
- Existing tasks and data keep working after the change.

## Out of scope
- A time of day on the due date.
- Sorting by due date; the list keeps its current order (sorting comes with F5).
- Reminders or notifications.
- Recurring tasks.
- A "due soon" highlight; only overdue stands out.
- A filter that shows only overdue tasks.
