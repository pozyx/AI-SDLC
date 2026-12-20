# Spec: Export tasks to CSV (#6)

Status: approved by Martin on 2026-12-20 (in chat)
Intent: [intent.md](intent.md)

## Behaviour
- **Export CSV button:** next to "Sort by priority", above the list. Clicking it downloads a file named
  `tasks-<today>.csv`, e.g. `tasks-2026-12-20.csv` (today by the server's local time, as for overdue). The page stays
  where it is; nothing on it changes.
- **What's in it:** every saved task, done or not, as the database holds it at the moment of the click. The search,
  the tag filter and the sort order on screen make no difference. Tasks added or deleted in another tab are included
  or left out accordingly, even if this tab doesn't show that yet.
- **Rows:** a header row, then one row per task in the default order (the order the tasks were added, oldest first).
- **Columns**, in this order, with this header: `Title,Done,Due date,Tags,Priority`
  - **Title:** exactly as stored, leading and trailing spaces included.
  - **Done:** `Yes` or `No`.
  - **Due date:** `YYYY-MM-DD`, e.g. `2026-12-24`; empty when the task has none.
  - **Tags:** the task's tags in alphabetical order, separated by a comma and a space (`garden, home`), all in one
    cell; empty when it has none.
  - **Priority:** `Low`, `Normal` or `High`.
- **Format:** standard CSV with commas between columns. A value that contains a comma, a double quote or a line
  break is wrapped in double quotes, and each double quote inside it is doubled (`Say "hi"` → `"Say ""hi"""`). Other
  values are written as they are. Each row ends with a line break.
- **Letters:** the file is written so that non-English letters (č, ř, ü, emoji) show as typed in Excel, LibreOffice
  Calc and Google Sheets.
- **Text that looks like a formula:** a title or tags cell that starts with `=`, `+`, `-` or `@` gets a `'` in front
  (`=1+1` → `'=1+1`), so a spreadsheet shows it as text instead of calculating it. Only the first character counts:
  `a=b` and ` =1` (with a leading space) are written as they are.
- **Opening it:** LibreOffice Calc, Google Sheets, and Excel with English regional settings put each value in its
  own column. Excel set to a language that uses a decimal comma (e.g. Czech) needs Data → From Text/CSV instead of a
  double-click; this is known and accepted.
- Exporting saves nothing and changes nothing: tasks, the list on screen, search, tag filter, sort order, the
  message line and the "N remaining" counter stay as they were.

## Edge cases
- No tasks at all: the button still shows and the file holds only the header row.
- Search matching nothing, or a tag filter on: the file still holds every task.
- Sort by priority on: the file is still in the default order.
- A title with a comma, a double quote, or both: quoted as above and opens as one cell with the exact title.
- A title with accented and other non-ASCII letters (`Koupit čaj`, `Grüße 🎄`): shows as typed.
- A title starting with `=`, `+`, `-` or `@` (`=SUM(A1)`, `+420 123`, `-5 kg`, `@home`): gets the `'` prefix. The
  same for a tags cell whose first tag starts with one (`-urgent`, `@work`).
- A title with leading or trailing spaces (`  milk  `): kept as is.
- A title of the maximum 200 characters: written in full.
- A done task that is overdue: `Yes` and its date; overdue itself isn't a column.
- Tasks from before due dates, tags and priorities existed: empty due date, empty tags, `Normal`.
- A task deleted in another tab and still shown here: not in the file. A task added in another tab and not yet shown
  here: in the file.
- Clicking Export twice: two identical files (the browser names the second one as it usually does).
- A message on the message line (e.g. "Title is required."): stays after exporting.

## Acceptance criteria
Tasks are added in the order they're listed. File content is shown line by line; every line, the last included,
ends with a line break.

1. **AC1:** Given the tasks "Buy milk" (not done, due 2026-12-24, tags home and shop, High) and "Call mum" (done, no
   due date, no tags, Normal), when the user clicks **Export CSV** on 2026-12-20, then a file `tasks-2026-12-20.csv`
   downloads with exactly:
   ```
   Title,Done,Due date,Tags,Priority
   Buy milk,No,2026-12-24,"home, shop",High
   Call mum,Yes,,,Normal
   ```
2. **AC2:** Given no tasks, when the user clicks **Export CSV**, then the file holds exactly the line
   `Title,Done,Due date,Tags,Priority`.
3. **AC3:** Given the tasks "Walk dog" (tag home), "Buy milk" (tag shop) and "Pay rent" (tag home), the tag filter on
   home and the search "walk", so only "Walk dog" shows, when the user exports, then the file has three task rows,
   Walk dog, Buy milk, Pay rent in that order.
4. **AC4:** Given "Read book" (Low), "Fix sink" (High) and "Pay rent" (Normal, done), with **Sort by priority** on,
   when the user exports, then the task rows are Read book, Fix sink, Pay rent: the order they were added.
5. **AC5:** Given the titles `Eggs, milk`, `Say "hi"` and `"Quoted", too`, when the user exports, then their rows
   start with `"Eggs, milk",`, `"Say ""hi""",` and `"""Quoted"", too",`, and opening the file in LibreOffice Calc or
   Google Sheets shows each title in one cell exactly as typed.
6. **AC6:** Given the titles `Koupit čaj` and `Grüße 🎄`, when the user exports and opens the file in Excel (English
   settings), LibreOffice Calc or Google Sheets, then both titles show exactly as typed, with no garbled letters.
7. **AC7:** Given the titles `=1+1`, `+420 123`, `-5 kg`, `@home` and `a=b`, when the user exports, then the first
   four rows start with `'=1+1,`, `'+420 123,`, `'-5 kg,` and `'@home,`, and the last with `a=b,`; opened in a
   spreadsheet, the first four cells show the titles as text, not a calculated result or an error.
8. **AC8:** Given a task "Garden" with the tags `-urgent` and `home`, when the user exports, then its tags cell is
   `"'-urgent, home"`.
9. **AC9:** Given a task titled `  milk  ` (two spaces before and after), when the user exports, then its row starts
   with `  milk  ,`.
10. **AC10:** Given two tabs on the list, when "Old task" is deleted and "New task" is added in tab B, and the user
    exports in tab A without reloading, then the file has "New task" and not "Old task", and tab A's list still looks
    as it did before the export.
11. **AC11:** Given three tasks, one done, the search "milk", the tag filter on home, Sort by priority on, and the
    message "Title is required." showing, when the user clicks **Export CSV**, then afterwards the list, the search
    text, the active tag, the sort button, the message and "2 remaining" are all unchanged, and a reload shows the
    same three tasks with the same done state, dates, tags and priorities.
12. **AC12:** Given a task from before due dates, tags and priorities existed, when the user exports, then its row is
    `<title>,No,,,Normal` (or `Yes` if done).
13. **AC13:** Adding, ticking, deleting, tagging, searching, filtering and sorting tasks work as they did before this
    change (the existing tests still pass).
