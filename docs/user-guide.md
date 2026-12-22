# To-do: user guide

Status: approved by Martin on 2026-12-10 (in chat)

A simple list of things you need to do. This page shows how to use it. (The exact rules, for the team, are in
[features.md](features.md).)

![The to-do list with six tasks: one done, one overdue, two high-priority, each with tags](images/guide-list.png)

## Add a task

1. Type what needs doing in **What needs doing?**
2. If you like, also pick a **due date**, type some **tags** separated by commas (`home, garden`), and choose a
   **priority** (Low, Normal or High; Normal if you don't change it).
3. Click **Add**. The task appears at the bottom of the list (unless you're sorting by priority, or it doesn't match
   your search), and the boxes are emptied for the next one. If you were filtering by a tag the new task doesn't
   have, the filter is switched off so you can see it.

If something isn't right, for example the title is empty, a short message in red says why and nothing is added.
What you typed stays in the boxes, so you can fix it and click **Add** again.

## Tick off, change or delete a task

- **Done:** tick the checkbox. The task is crossed out and no longer counts in "remaining". Untick it to bring it back.
- **Due date:** change the date box in the row, or empty it to remove the date. It's saved straight away.
- **Priority:** pick another one in the row's dropdown. High-priority tasks that aren't done yet stand out.
- **Delete:** click the **✕** at the end of the row. This can't be undone.

A task you haven't finished by its due date is marked **Overdue** in red, from the day after the due date.

You can't change a task's title. To fix a typo, add the task again and delete the old one.

## Organise with tags

- **Add a tag** to a task: type it in the row's **+ tag** box and press Enter. Several at once: separate them with
  commas.
- **Remove a tag:** click the **✕** on it.
- Tags don't care about capitals: `Home` and `home` are the same tag.

## Find tasks

![The list filtered to the tag "home" and sorted by priority](images/guide-filter-sort.png)

- **Search:** type in **Search tasks**. The list shows only tasks whose title contains what you typed, while you type.
  Empty the box to see everything again.
- **Filter by tag:** click a tag above the list to see only the tasks that have it. **Show all** shows everything
  again.
- **Sort by priority:** puts unfinished tasks first, High before Normal before Low, and finished tasks after them.
  Click it again to go back to the order you added them in.

Search, the tag filter and the sorting work together, and none of them changes the "remaining" count, which always
counts all unfinished tasks. When you reload the page, all three are reset.

## Export your tasks

Click **Export CSV** above the list. Your browser downloads a file named like `tasks-2026-12-20.csv` with all your
tasks, done or not, whatever you're searching for, filtering or sorting by. Each task is one row, with its title,
whether it's done, its due date, its tags and its priority. Open it in a spreadsheet, or keep it as a backup.

- **Excel with Czech (or similar) settings** may put a whole row in one column when you double-click the file. Open
  it with **Data → From Text/CSV** instead and choose comma as the separator. LibreOffice Calc and Google Sheets
  read it as it is.
- A title that starts with `=`, `+`, `-` or `@` is saved with a `'` in front, so a spreadsheet shows it as text
  instead of calculating it. You only see the `'` if you open the file in a text editor.

## Good to know

- Your tasks are saved on this computer and are still there when you come back.
- **Several tabs:** if you have the list open in more than one tab or window, a change made in one shows up in the
  others by itself, within about a second. What you're typing, searching or filtering there stays. If you were typing a
  tag for a task that gets deleted in another tab, you'll see a message saying that the task no longer exists.
