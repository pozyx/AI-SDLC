# Features: what the app does now

Status: approved by Martin on 2026-12-10 (in chat)

The current behaviour of the to-do app, one section per area, for the team: product owner, tester, developer, and
Claude when it writes a spec ("as today" starts here). Each section links to the work items that shaped it; their
`spec.md` has the acceptance criteria and the reasons. For how to *use* the app, see the [user guide](user-guide.md).

Kept by the chain (`docs/SDLC-PRACTICE-PLAN.md`, Pass 4a): a work item that changes behaviour updates this file on its
own branch, and the review checks it. When this file and the code disagree, that's a bug in one of them.

The app is one page for one person: no accounts, no sharing. Tasks are stored in a local database and survive a
restart. Several tabs or windows can be open at once and follow each other's changes: see [Several tabs](#several-tabs).

## Tasks

- **Adding:** a title box, an optional due date, optional tags and a priority, then **Add**. The new task goes at the
  end of the list (in the default order) and the boxes empty; the priority goes back to Normal.
- **Title:** required and at most 200 characters (the box stops at 200). A title that is empty or only whitespace
  (spaces, tabs, line breaks) is refused with "Title is required." A title is stored exactly as typed, not trimmed:
  `"  milk  "` stays as is. It can't be edited after adding.
- **A refused add** (blank title, too-long tag) saves nothing, shows the message above the search box and keeps
  everything typed in the form, priority included. The message line holds one message at a time; the next **Add** or
  the next Enter in a "+ tag" box clears it.
- **Done:** a checkbox per row ticks a task done or back. A done task's title is struck through and grey.
- **Delete:** the ✕ at the end of a row deletes the task at once, with no confirmation and no undo. Its tags go with it.
- **Empty list:** "Nothing to do. Add a task above."

Shaped by: [#2 blank title](work/2-blank-title/spec.md), [#31 deleted in another tab](work/31-stale-task/spec.md).

## Remaining counter

- "**N remaining**" under the list counts every task that isn't done, in the whole list: search and the tag filter
  don't change it. It's never negative, and it's the same number a reload shows.
- It's right straight after every add, tick, untick and delete. Due dates and priorities don't affect it.

Shaped by: [#1 remaining counter](work/1-remaining-counter/spec.md).

## Due dates

- Optional, a calendar date with no time. Set in the add form or in the row's date box; changing a row's date saves
  it at once, and emptying the box clears it. A date in the past is allowed.
- **Overdue:** a task that isn't done and whose due date is before today, by the server's local time (the same as
  yours when the app runs on your computer). Due today is not overdue; it becomes overdue at 00:00 the next day. An overdue row shows its date in red and an "Overdue" label, so it doesn't
  rely on colour alone.
- Ticking an overdue task done removes the highlight; unticking brings it back. Clearing the date removes it too.
- A page left open over midnight updates the highlight by itself at 00:00, without a reload or a click, also on the nights the clocks change (in the server's time zone).
- Due dates don't change the order of the list.

Shaped by: [#3 due dates](work/3-due-dates/spec.md).

## Tags

- **Normal form:** leading and trailing spaces removed, runs of spaces inside made one, lower-cased. `  Home `, `HOME`
  and `home` are all the tag `home`. At most 30 characters after that; a comma separates tags, so a tag can't contain one.
- **Adding:** in the add form's Tags box, or in a row's "+ tag" box followed by Enter, comma-separated
  (`home, garden`). Empty entries are ignored, a tag typed twice is saved once, and a tag the task already has
  changes nothing. Enter in an empty "+ tag" box changes nothing.
- **Too long:** "A tag must be at most 30 characters: "<tag>"." Nothing is saved: in the add form neither the task nor
  any of its tags. The message is cleared by the next **Add** or the next Enter in a "+ tag" box.
- **Each row** shows its tags as chips in alphabetical order, each with a ✕ that removes the tag at once.
- **Filter bar** above the list: one button per tag used by at least one task, alphabetical, plus **Show all**.
  Clicking a tag shows only the tasks that have it, done or not; its button is marked active. No tags in use: no bar.
- **The filter clears by itself** when no task has its tag any more (removed from the last task, or the last such
  task deleted), and when a new task is added in this tab without that tag, so the new task is visible.
- The filter isn't remembered: a reload shows all tasks.

Shaped by: [#4 tags](work/4-tags/spec.md).

## Search

- A "Search tasks" box above the list. Typing shows only the tasks whose title contains the text anywhere; the list
  updates while typing, with no Search button. Done and open tasks are both searched.
- **Matching:** upper and lower case are the same, also for letters like Č/č; accents are not ignored ("cesta" doesn't
  match "česta"). The text is matched literally: `%`, `_`, `*`, `?` and `.` mean themselves. Whitespace at the start and
  end (spaces, tabs) is ignored, so a search of only whitespace counts as empty; spaces inside count ("buy m"
  matches "Buy milk").
- **No match:** `No tasks match "<text>".` When there are no tasks at all, the empty-list message shows instead.
- Search and the tag filter combine: a task shows only if it has the chosen tag **and** matches the search. Neither
  resets the other, and the tag filter bar stays visible when nothing matches.
- Rows work as usual while searching, and the search stays. A new task is saved and shows only if it matches.
- The search isn't remembered: a reload starts empty.

Shaped by: [#5 search](work/5-search/spec.md).

## Priority

- Every task is Low, Normal or High. New tasks default to Normal; tasks from before priorities existed are Normal.
- Set in the add form's dropdown, or in the row's dropdown, which saves at once, for done tasks too.
- **High stands out:** on a task that isn't done, a High dropdown is bold and coloured. Low, Normal and every done
  task look plain. The word is always shown, so it doesn't rely on colour alone.
- Overdue doesn't change a task's priority or its place in the list.

Shaped by: [#7 priority](work/7-priority/spec.md).

## Order of the list

- **Default:** the order the tasks were added, oldest first, done or not. The page opens in it. Ticking, changing a
  priority, a date or tags never moves a row; a new task goes last.
- **Sort by priority** (button above the list, marked active while on; click again to go back): tasks that aren't done
  first, then done ones; within each group High, Normal, Low; ties keep the default order. Rows move straight away
  when a task is added, ticked, unticked or its priority changes. Tags and dates don't move rows.
- The button only orders; search and the tag filter decide what shows. The chosen order isn't remembered: a reload
  opens in the default order.

Shaped by: [#7 priority](work/7-priority/spec.md).

## Export

- **Export CSV** (a link styled like a button, next to **Sort by priority**) downloads `tasks-<today>.csv`, today by
  the server's local time. The page stays as it is: list, search, tag filter, sort order, message line and counter
  don't change, and nothing is saved.
- **Contents:** every saved task as the database holds it at the click, done or not, in the default order, whatever
  the search, tag filter or sort order on screen. A header row `Title,Done,Due date,Tags,Priority`, then one row per
  task: the title as stored (spaces kept), `Yes`/`No`, the due date as `YYYY-MM-DD` or empty, the tags alphabetical
  in one cell separated by `, `, and `Low`/`Normal`/`High`. No tasks: only the header.
- **Format:** comma-separated, rows end in CRLF, UTF-8 with a byte-order mark so Excel shows letters like č and
  emoji correctly. A value with a comma, a double quote or a line break is wrapped in double quotes, inner quotes
  doubled.
- **Formula-like text:** a title or tags cell whose first character is `=`, `+`, `-` or `@` gets a `'` in front, so
  spreadsheets show it as text. Only the first character counts (`a=b`, ` =1` are written as they are).
- Opens in LibreOffice Calc, Google Sheets and Excel with English regional settings. Excel set to a decimal-comma
  language (e.g. Czech) needs Data → From Text/CSV instead of a double-click; known and accepted.

Shaped by: [#6 CSV export](work/6-csv-export/spec.md).

## Several tabs

- **Live updates:** a change saved in one tab or window shows in every other open one within about a second, without a
  reload or a click there, also in the background. It covers every change: adding, deleting, ticking, due date, priority
  and tags. The counter, overdue marking, filter bar and sort order follow. Nothing points out what changed.
- **What stays in the updated tab:** everything in the add form, text typed in "+ tag" boxes (the cursor too), the search,
  "Sort by priority", a message being shown, and the tag filter as long as a task has its tag. A task added elsewhere
  without that tag doesn't clear the filter; it just doesn't show.
- **Deleted elsewhere while you were typing a tag for it:** the row and the text go, and the message line says
  `“<title>” no longer exists (it was deleted in another tab or window). The list has been updated.`
  Only spaces don't count as text. Several such tasks: the message names one. Any other task deleted elsewhere just
  disappears, with no message.
- **Connection lost** (e.g. the laptop slept): on rejoining, the tab shows the current list and keeps what stays above.
  Away too long to rejoin, it starts afresh, like a reload.
- The same task changed in two tabs at once: the last change wins, with no message.
- **Export** reads the saved tasks at the click, so the file is up to date even at a moment when this tab
  doesn't show another tab's change yet.
- **Acting on a task just deleted in another tab**, before this tab has updated (tick or untick, due date, priority,
  adding a tag): nothing is saved, the page keeps working, and the message line shows the same message.
  The list is re-read as it is saved now, counter and filter bar included. Search, sort order and text half-typed in
  other rows' "+ tag" boxes stay; the tag filter stays unless no task has its tag any more. The message is cleared like
  the others (next **Add** or Enter in a "+ tag" box); a second such event replaces it.
- Exceptions on such a task: **Delete** removes the row with no message about it, and re-reads the list like any delete.
  Removing a tag (✕) removes only that chip, with no message and no re-read; the row stays until the next re-read or
  reload. A too-long tag shows the tag message, because the tag is checked first.

Shaped by: [#31 deleted in another tab](work/31-stale-task/spec.md),
[#37 live updates between tabs](work/37-live-tabs/spec.md).

## Not in the app (yet)

- Editing a title, undo, confirmation before delete.
- Remembering search, filter or sort order across reloads.
- Accounts, sharing, sync between devices.
