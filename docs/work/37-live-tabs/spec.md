# Spec: Open tabs and windows don't show changes made in another one (#37)

Status: approved by Martin on 2026-12-22 (in chat)
Intent: [intent.md](intent.md)

"Tab" below means a browser tab or window with the app open. "Tab 1" is where a change is made, "tab 2" is any other
open tab. "As today" is the behaviour in [features.md](../../features.md).

## Behaviour
When a change is saved in tab 1, every other open tab shows the list as it is saved now, within 1 second (with the
app running on the user's own computer). Nobody has to reload, click or focus tab 2. It works the same whether tab 2
is in the background or visible side by side with tab 1.

**Which changes:** adding a task, deleting it, ticking and unticking it, setting, changing or clearing its due date,
changing its priority, adding tags, and removing a tag. A refused change (e.g. a blank title) changes nothing in any tab.

**What updates in tab 2:** the rows, the "N remaining" counter, the "Overdue" marking, the High highlight, the buttons
in the tag filter bar, the empty-list and "No tasks match" texts, and, with "Sort by priority" on, the order of the
rows. The result is what a reload would show, with tab 2's own search, tag filter and sorting applied. Nothing points
out what changed.

**What stays in tab 2:**
- Everything typed or chosen in the add form (title, due date, tags, priority).
- Text typed in the "+ tag" box of a task that still exists, also while the cursor is still in the box; the cursor
  stays there and typing can go on.
- The search text and "Sort by priority".
- The chosen tag filter, as long as at least one task has its tag. If none has it any more, the filter clears and all
  tasks show, as today. A task added in tab 1 without the chosen tag doesn't clear tab 2's filter; it just doesn't show.
- A message already in the message line. It's cleared as today, by the next **Add** or Enter in a "+ tag" box in tab 2.

**A task deleted in tab 1** disappears from tab 2 without a message, with one exception: if text was typed in its
"+ tag" box in tab 2 and not submitted, the text goes with the row, and tab 2's message line shows today's message:
`“<title>” no longer exists (it was deleted in another tab or window). The list has been updated.`
It replaces a message already there.

**After a lost connection** (e.g. the laptop slept), tab 2 shows the current list within 1 second of being connected
again, without waiting for another change. If the page can rejoin where it was, everything under "What stays" stays,
and the rule for a deleted task with typed text applies. If it was away too long to rejoin, it starts afresh as today:
the current list, with an empty form, search and filter.

**Unchanged:** what every action does in the tab where it's made, including its messages. Acting in tab 2 on a task
that tab 1 has just deleted, before tab 2 has updated, behaves as today: the "no longer exists" message for a tick,
due date, priority or tag; no message for deleting the task or removing a tag.

## Edge cases
- The only task is deleted in tab 1: tab 2 shows "Nothing to do. Add a task above." and "0 remaining".
- The first task is added in tab 1 while tab 2 shows the empty list: the task replaces the empty-list text.
- A task added in tab 1 that doesn't match tab 2's search or tag filter: no new row, but the counter goes up.
- The first task that matches tab 2's search is added in tab 1: it replaces the "No tasks match" text.
- A tag used for the first time in tab 1: its button appears in tab 2's filter bar. The last use of it removed: the
  button goes.
- The chosen tag is removed in tab 1 from one of several tasks that have it: that row goes from tab 2's filtered list,
  and the filter stays. Text typed in that row's "+ tag" box is back when the row shows again.
- Only spaces typed in the "+ tag" box of a deleted task: counts as no text, so no message.
- Text typed in the "+ tag" box of one task while another task is deleted: the text stays, no message.
- Several deleted tasks with typed text: the message names one of them, the last one to go; if tab 2 learns of them
  together (after a lost connection), the one highest in the default order.
- With "Sort by priority" on, a row whose "+ tag" box is being typed in moves because of a change in tab 1: the text
  and the cursor move with it.
- Several changes quickly after each other in tab 1: tab 2 ends up showing the last saved state.
- Changes made in both tabs: both end up showing the same tasks. The same task changed in both: the last one wins, silently.
- More than two tabs: all of them update.
- A tab that was closed: changes in the remaining tabs work as before.
- A task with a due date before today added in tab 1: shows as overdue in tab 2. A page left open over midnight still
  updates the overdue marking by itself, as today.
- A title with special characters (quotes, `Č`): shown as is, in the row and in the message.

## Acceptance criteria
Common setup unless an AC says otherwise: tasks "Buy milk" (not done, Normal, no due date, tag `home`) and "Call mum"
(not done, Normal, no due date, no tags) exist, in that order, and tab 1 and tab 2 both show them and "2 remaining".
Every "then" about tab 2 holds within 1 second, without a reload or any action in tab 2.

1. **AC1:** Given the setup, when "Pay rent" is added in tab 1, then tab 2 shows "Buy milk", "Call mum", "Pay rent" in
   that order and "3 remaining".
2. **AC2:** Given the setup, when "Buy milk" is deleted in tab 1, then tab 2 shows only "Call mum" and "1 remaining",
   the `home` button is gone from its filter bar, and no message shows.
3. **AC3:** Given the setup, when "Buy milk" is ticked in tab 1, then tab 2 shows it as done and "1 remaining"; when it's
   unticked in tab 1, then tab 2 shows it as not done and "2 remaining".
4. **AC4:** Given the setup, when the due date of "Buy milk" is set to yesterday in tab 1, then tab 2 shows that date and
   "Overdue" on it; when the date is cleared in tab 1, then tab 2 shows no date and no "Overdue" on it.
5. **AC5:** Given the setup, when the priority of "Call mum" is changed to High in tab 1, then tab 2 shows High,
   highlighted, on "Call mum".
6. **AC6:** Given the setup, when the tag `family` is added to "Call mum" in tab 1, then tab 2 shows `family` on that row
   and in the filter bar; when it's removed in tab 1, then it's gone from both in tab 2.
7. **AC7:** Given the setup and a third open tab, when "Pay rent" is added in tab 1, then tab 2 and tab 3 both show it.
8. **AC8:** Given the setup and, in tab 2's add form, title `Water plants`, due date 2026-12-24, tags `garden` and priority
   High, not submitted, when "Pay rent" is added in tab 1, then tab 2 shows "Pay rent" and its add form still holds
   all four values.
9. **AC9:** Given the setup and `wor` typed in the "+ tag" box of "Call mum" in tab 2 with the cursor still in it, when
   "Buy milk" is deleted in tab 1 and the user then types `k` and presses Enter in tab 2, then "Buy milk" is gone, no
   message shows, and "Call mum" has the tag `work`.
10. **AC10:** Given the setup and `urgent` typed in the "+ tag" box of "Buy milk" in tab 2 with the cursor still in it,
    when "Buy milk" is deleted in tab 1, then tab 2 shows only "Call mum" and the message
    `“Buy milk” no longer exists (it was deleted in another tab or window). The list has been updated.`
11. **AC11:** Given the setup and three spaces typed in the "+ tag" box of "Buy milk" in tab 2, when "Buy milk" is deleted
    in tab 1, then tab 2 shows only "Call mum" and no message.
12. **AC12:** Given the setup and `milk` in tab 2's search box, when "Pay rent" and then "Milk the cow" are added in
    tab 1, then tab 2's search box still holds `milk`, its list shows "Buy milk" and "Milk the cow", and its counter
    shows "4 remaining".
13. **AC13:** Given the setup and tab 2 filtered by `home`, when "Pay rent" (no tags) is added in tab 1, then tab 2 is
    still filtered by `home`, shows only "Buy milk", and shows "3 remaining".
14. **AC14:** Given the setup and tab 2 filtered by `home`, when the tag `home` is removed from "Buy milk" in tab 1, then
    tab 2's filter is cleared and it shows "Buy milk" and "Call mum".
15. **AC15:** Given the setup and "Sort by priority" on in tab 2, when the priority of "Call mum" is changed to High in
    tab 1, then tab 2 shows "Call mum" above "Buy milk" with "Sort by priority" still on, and tab 1, not sorted, keeps
    "Buy milk" first.
16. **AC16:** Given the setup and the message "Title is required." showing in tab 2, when "Pay rent" is added in tab 1,
    then tab 2 shows "Pay rent" and still shows "Title is required."
17. **AC17:** Given only "Buy milk" exists, when it's deleted in tab 1, then tab 2 shows "Nothing to do. Add a task above."
    and "0 remaining"; when "Pay rent" is then added in tab 1, then tab 2 shows "Pay rent" and "1 remaining".
18. **AC18:** Given the setup, when ten tasks "Task 1" to "Task 10" are added in tab 1 one straight after another, then
    within 1 second of the last one tab 2 shows all twelve tasks in the order they were added and "12 remaining".
19. **AC19:** Given the setup, `milk` in tab 2's search box, and tab 2's connection to the app lost, when "Milk the cow" is
    added in tab 1 and tab 2 then rejoins where it was, then within 1 second of rejoining tab 2 shows "Buy milk" and
    "Milk the cow", and its search box still holds `milk`.
20. **AC20:** Given the setup, when tab 2 is closed and "Pay rent" is then added in tab 1, then tab 1 shows "Pay rent" and
    "3 remaining", no message shows, and tab 1 keeps working.
21. **AC21:** Given "Buy milk" was deleted in tab 1 and tab 2 hasn't updated yet, when the user ticks "Buy milk" in tab 2,
    then tab 2 shows the "no longer exists" message from AC10, the list shows only "Call mum", and the page keeps
    working (as today).
22. **AC22:** Given the setup, when an **Add** with an empty title is refused in tab 1, then tab 1 shows "Title is
    required." and tab 2 shows no message and an unchanged list.
