# Intent: Can add a task with a blank title (#2)

Status: approved by Martin on 2026-12-07 (in chat)
Issue: [#2](https://github.com/pozyx/AI-SDLC/issues/2)

## Problem
Typing only spaces (no letters) in the new-task box and pressing Add creates a row with no visible text.
It counts towards "remaining" and can be ticked or deleted, but it's confusing. A completely empty box is
already refused; a box with only spaces should be treated the same.

## Who it's for
Anyone adding tasks, especially after an accidental Add with stray spaces in the box.

## Success criteria
- Adding a title that is empty once spaces are ignored is refused the same way an empty box is: no new
  row, the same error message, and the "remaining" counter doesn't change.
- Titles with real text are still added as before.

## Out of scope
- Cleaning up blank tasks that already exist in someone's list.
- Any other title rules (length limit, duplicates, trimming spaces around real text).
- Other kinds of invisible characters beyond ordinary whitespace (spaces, tabs, line breaks).
