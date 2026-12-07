# Spec: Can add a task with a blank title (#2)

Status: approved by Martin on 2026-12-07 (in chat)
Intent: [intent.md](intent.md)

## Behaviour
- A title counts as blank when it's empty or contains only whitespace (spaces, tabs, line breaks).
- Adding a blank title is refused exactly like an empty box is today: no task is created, the error
  "Title is required." is shown, and the list and the "remaining" counter don't change.
- A title with at least one visible character is added as before, stored exactly as typed.

## Edge cases
- One space, many spaces, a tab or a line break on its own: all blank, all refused.
- Real text with spaces around it (`"  milk  "`): accepted and stored as typed, not trimmed (out of scope).
- A refused add leaves what's in the box as it is, as the empty-box case already does; the next valid add
  clears the error.
- A blank title is refused whether or not a due date is picked.
- The length limit (200 characters) is unchanged; a long string of only spaces is refused as blank.

## Acceptance criteria
1. **AC1 (the reported bug):** Given the list, when I add a title of only spaces, then no task is added,
   the error "Title is required." is shown and the "remaining" counter is unchanged.
2. **AC2:** Given any title made only of whitespace (one space, several spaces, a tab, a line break, a mix),
   when it's added through the service, then it's rejected the same way as an empty title and nothing is
   stored.
3. **AC3:** Given a title of only spaces and a due date, when I add it, then it's refused as in AC1.
4. **AC4:** Given a title with real text and spaces around it, when I add it, then the task is added with
   the title exactly as typed.
5. **AC5:** Given a refused blank title, when I then add a valid title, then the task is added and the
   error disappears.
