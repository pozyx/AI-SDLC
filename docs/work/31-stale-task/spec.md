# Spec: Changing a task that was deleted in another tab breaks the page (#31)

Status: approved by Martin on 2026-12-10 (in chat)
Intent: [intent.md](intent.md)

## Behaviour
The app is open in two tabs (or windows). A task is deleted in tab 1 but still shows in tab 2, because tabs
don't update on their own.

In tab 2 the user then does one of these on that task:
- ticks or unticks its checkbox,
- changes its due date (sets or clears it),
- changes its priority,
- adds a tag to it (types in the row's "+ tag" box and presses Enter).

Today the page stops responding. After this change:
- Nothing is saved. Tab 2 shows the message line above the search box (the same line that shows the invalid-tag
  message today) with: `“<title>” no longer exists (it was deleted in another tab or window). The list has been updated.`
  `<title>` is the task's title as tab 2 showed it, e.g. `“Buy milk” no longer exists (it was deleted in another
  tab or window). The list has been updated.`
- Tab 2's list is re-read: the deleted task is gone, and every other task shows as it is saved at that moment,
  including tasks added, changed or deleted in other tabs. The "remaining" counter and the tag filter bar match it.
- The page keeps working: every action can be used again without a reload.
- What the user set up in tab 2 stays: the search text, the "Sort by priority" toggle, the chosen tag filter,
  and text typed but not yet submitted in other rows' "+ tag" boxes. The one exception is the tag filter: if no
  task in the re-read list has the chosen tag any more, the filter is cleared, as it is today when the last task
  with that tag goes.
- The message stays until it's cleared the way the message line is cleared today: by the next "Add" or the next
  Enter in a "+ tag" box. Another "no longer exists" event replaces it.

Unchanged:
- The four actions on a task that still exists work as today, with no message.
- Deleting a task in tab 2 that was already deleted elsewhere: the row disappears, no message (as today).
- Removing a tag (✕) from a task that was already deleted elsewhere: the tag disappears from the row, no message (as today).
- An invalid tag (longer than the tag limit) shows today's invalid-tag message, also on a task that was deleted
  elsewhere, because the tag text is checked first. The row stays until the next action on it.

## Edge cases
- Each of the four actions on a deleted task: same message, same re-read list.
- Pressing Enter in an empty "+ tag" box of a deleted task: it counts as adding a tag, so the task is reported as gone.
- Adding a too-long tag to a deleted task: today's invalid-tag message wins; nothing else changes.
- The deleted task was the only task: after the re-read, the list shows "Nothing to do. Add a task above." and "0 remaining".
- The deleted task was the only one with the chosen tag filter: the filter is cleared and all tasks show.
- An active search: it stays, and applies to the re-read list; if nothing matches, today's "No tasks match" text shows.
- Other changes made in tab 1 before tab 2 acts (a task added, another ticked, another deleted): all visible in tab 2 after the re-read.
- Half-typed text in another row's "+ tag" box: kept after the re-read.
- A title with special characters (quotes, `Č`): shown as is inside the message.
- A page reload after the message: shows the same list; the message is gone.

## Acceptance criteria
Common setup unless an AC says otherwise: tasks "Buy milk" (not done, Normal priority, no due date, tag `home`)
and "Call mum" (not done) exist, both tabs show both, and "Buy milk" is then deleted in tab 1.

1. **AC1:** Given the setup, when the user ticks "Buy milk" in tab 2, then tab 2 shows
   `“Buy milk” no longer exists (it was deleted in another tab or window). The list has been updated.`,
   the list shows only "Call mum", and the counter shows "1 remaining".
2. **AC2:** Given the setup but with "Buy milk" ticked (done) before the delete, when the user unticks it in tab 2,
   then tab 2 shows the same message and the list shows only "Call mum".
3. **AC3:** Given the setup, when the user sets the due date of "Buy milk" in tab 2 to 2026-12-24, then tab 2 shows
   the same message, the list shows only "Call mum", and no task "Buy milk" exists after a reload.
4. **AC4:** Given the setup but with "Buy milk" due 2026-12-24, when the user clears its due date in tab 2,
   then tab 2 shows the same message and the list shows only "Call mum".
5. **AC5:** Given the setup, when the user changes the priority of "Buy milk" to High in tab 2, then tab 2 shows
   the same message and the list shows only "Call mum".
6. **AC6:** Given the setup, when the user types `urgent` in the "+ tag" box of "Buy milk" in tab 2 and presses Enter,
   then tab 2 shows the same message and the list shows only "Call mum".
7. **AC7:** Given AC1 has just happened, when the user ticks "Call mum" in tab 2, then "Call mum" is shown as done,
   the counter shows "0 remaining", and after a reload "Call mum" is still done.
8. **AC8:** Given the setup and, in tab 1 before the delete, "Pay rent" was added and "Call mum" was ticked,
   when the user ticks "Buy milk" in tab 2, then tab 2's list shows "Call mum" (done) and "Pay rent",
   not "Buy milk", and the counter shows "1 remaining".
9. **AC9:** Given the setup and tab 2 filtered by tag `home` (only "Buy milk" has it), when the user ticks "Buy milk"
   in tab 2, then the filter is cleared, the `home` button is gone from the filter bar, and "Call mum" shows.
10. **AC10:** Given the setup, plus "Bake bread" (not done, High priority), and tab 2 with `b` in the search box
    (matching "Buy milk" and "Bake bread", not "Call mum") and "Sort by priority" on, when the user ticks "Buy milk"
    in tab 2, then the search box still shows `b`, "Sort by priority" is still on, and the list shows only "Bake bread".
11. **AC11:** Given the setup and `work` typed (not submitted) in the "+ tag" box of "Call mum" in tab 2, when the user
    ticks "Buy milk" in tab 2, then the "+ tag" box of "Call mum" still contains `work`.
12. **AC12:** Given only "Buy milk" exists and is deleted in tab 1, when the user ticks it in tab 2, then tab 2 shows the
    message, "Nothing to do. Add a task above." and "0 remaining".
13. **AC13:** Given AC1 has just happened, when the user adds the task "Pay rent", then the message is gone and
    "Pay rent" is in the list.
14. **AC14:** Given the setup, when the user deletes "Buy milk" in tab 2, then the row disappears, no message shows,
    and the page keeps working (as today).
15. **AC15:** Given the setup, when the user removes the tag `home` from "Buy milk" in tab 2, then the tag disappears
    from the row, no message shows, and the page keeps working (as today).
16. **AC16:** Given the setup, when the user enters a 31-character tag on "Buy milk" in tab 2 (one over the limit of 30),
    then today's invalid-tag message shows, not the "no longer exists" message.
17. **AC17:** Given no task was deleted, when the user ticks "Call mum", sets its due date, changes its priority and adds
    the tag `family`, then each change is saved and no message shows (as today).
