# Intent: Open tabs and windows don't show changes made in another one (#37)

Status: approved by Martin on 2026-12-22 (in chat)
Issue: [#37](https://github.com/pozyx/AI-SDLC/issues/37)

## Problem
With the app open in more than one tab or window, a change made in one doesn't show in the others until they are
reloaded or the user acts on a deleted task there. Two windows side by side can show different lists, and a tab you
switch back to can be out of date without any sign of it.

## Who it's for
Anyone who keeps the app open in several tabs or windows, e.g. one on a laptop screen and one on a second monitor.

## Success criteria
- A change made in one tab or window shows in every other open one within about a second, without a reload and
  without the user doing anything there. That includes two windows visible side by side.
- This holds for every change: adding and deleting a task, ticking and unticking it, its due date, its priority, and
  adding and removing tags.
- Everything on the page that depends on the tasks follows: the remaining counter, the overdue marking, the tags
  offered for filtering, and the place of tasks in the chosen order.
- What the user is in the middle of in a tab stays when a change arrives: text typed but not submitted (a new task,
  or a tag on a task that still exists), the search, the tag filter, the sorting, and a message being shown. The tag
  filter goes back to showing everything only when no task has its tag any more, as today.
- If a task is deleted in another tab while the user has text typed for a new tag on it, the task and that text
  disappear, and the page says that the task no longer exists. Any other task deleted elsewhere just disappears.
- A tab that lost its connection to the app for a while (e.g. the laptop slept) shows the current list once it's
  connected again, without waiting for the next change.
- What keeps working as it does now: every action in the tab where it's made; and acting on a task at the very moment
  it's deleted elsewhere, which still gives the message and the up-to-date list from #31.

## Out of scope
- Pointing out what changed (a highlight, a notice); the list just updates.
- Several users, accounts, or sync between devices. This stays a single-user app.
- Conflicts where the same task is changed in two tabs at once: the last change still wins silently.
- Sharing the search, tag filter, sorting or half-typed text between tabs; each tab keeps its own.
- Changes made to the saved tasks by anything other than the running app.
