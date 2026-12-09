# Intent: Task priority, and sorting by priority (#7)

Status: approved by Martin on 2026-12-09 (in chat)
Issue: [#7](https://github.com/pozyx/AI-SDLC/issues/7)

## Problem
Every task carries the same weight in the list. Important tasks sit wherever they happen to be, so the user has
to read through everything to decide what to do first.

## Who it's for
A user with a list of mixed importance who wants to see the most important unfinished tasks first.

## Success criteria
- Every task has a priority: low, normal or high. New tasks are normal unless the user chooses otherwise.
- The user can set the priority when adding a task and change it later.
- The user can see each task's priority in the list.
- The user can switch the list to priority order (high, then normal, then low) and back to today's order.
  The list opens in today's order.
- In priority order, finished tasks come below all unfinished ones.
- Tasks with the same priority keep today's order among themselves.
- In priority order, adding a task, ticking it or changing its priority puts it in the right place without a reload.
- Search and the tag filter still work, in either order.
- Existing tasks become normal priority and keep everything else they have (due date, tags, done or not).
- Due dates, overdue highlighting and the "remaining" counter work as they do now.

## Out of scope
- Sorting by anything else (due date, title), or letting the user arrange tasks by hand.
- Filtering by priority.
- More than three levels, or levels the user can name.
- Changing priority automatically, for example when a task becomes overdue.
- Remembering the chosen order across page reloads.
