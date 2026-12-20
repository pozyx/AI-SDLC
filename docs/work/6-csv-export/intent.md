# Intent: Export tasks to CSV (#6)

Status: approved by Martin on 2026-12-20 (in chat)
Issue: [#6](https://github.com/pozyx/AI-SDLC/issues/6)

## Problem
The user's tasks live only inside the app. They can't open them in a spreadsheet to sort, count or share them in a
different way, and they can't keep a copy of the list outside the app.

## Who it's for
A user who wants their tasks in a spreadsheet, or who wants to keep a backup copy of the list, for example before a
big clean-up.

## Success criteria
- From the page, the user can download a CSV file of their tasks in one step.
- The file holds every task, done or not, whatever the search, tag filter or sort order on screen at that moment.
- The file has a header row, then exactly one row per task.
- Each row carries everything the app knows about the task that the user sees: title, done or not, due date, tags
  and priority.
- The file opens correctly in a common spreadsheet program (e.g. Excel, LibreOffice Calc, Google Sheets): every task
  is on its own row and every value is in its own column, also when a title contains commas, quotes or non-English
  letters such as č or ř.
- With no tasks, the download still works and the file holds just the header row.
- Exporting changes nothing: the tasks, the list on screen, the search, the filter, the order and the remaining
  counter stay as they were.
- Everything else in the app keeps working as it does today.

## Out of scope
- Importing a CSV file, or restoring tasks from an exported one.
- Exporting only the tasks shown by the search or tag filter (could be a later issue).
- Other formats (Excel, JSON, PDF) or choosing which columns to export.
- Exporting automatically or on a schedule, or sending the file anywhere other than the user's downloads.
