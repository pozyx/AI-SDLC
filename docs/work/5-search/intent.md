# Intent: Search tasks by title (#5)

Status: approved by Martin on 2026-12-07 (in chat)
Issue: [#5](https://github.com/pozyx/AI-SDLC/issues/5)

## Problem
Once the list gets long, finding one task means scrolling and reading every row.
There's no way to narrow the list down to the task you're thinking of.

## Who it's for
A user with a long list who remembers part of a task's title and wants to get to it quickly.

## Success criteria
- The user can type part of a title and the list shows only the tasks whose title contains that text.
- Matching ignores upper/lower case.
- Clearing the search shows every task again.
- An empty search (nothing typed) shows every task, exactly as today.
- When nothing matches, the user can tell the list is empty because of the search, not because there are no tasks.
- Searching only changes what is shown; it never changes or deletes tasks.

## Out of scope
- Searching anything other than the title (tags, due dates). Tags arrive in parallel with F2 (#4); combining
  search with the tag filter is left for whichever of the two merges second.
- Fuzzy matching, typo tolerance, ignoring accents, or highlighting the matched text.
- Remembering the search across page reloads or in the URL.
- Changing what the "remaining" counter counts.
