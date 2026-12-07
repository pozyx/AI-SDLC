# Spec: Search tasks by title (#5)

Status: approved by Martin on 2026-12-07 (in chat)
Intent: [intent.md](intent.md)

## Behaviour
- **Search box:** above the list there's a search box ("Search tasks"). It's empty when the page opens.
- **Filtering as you type:** the list shows only the tasks whose title contains the search text anywhere
  (start, middle or end). The list updates while typing; there's no Search button.
- **Case:** upper and lower case are treated as the same, including letters such as Č/č.
  Accents are not ignored: "cesta" does not match "česta".
- **Literal text:** the search text is matched as typed. Characters such as `%`, `_`, `*`, `?` or `.`
  have no special meaning.
- **Spaces:** spaces at the start or end of the search text are ignored. A search made only of spaces
  counts as empty. Spaces inside the text count ("buy m" matches "Buy milk", not "Buymilk").
- **Empty search:** shows every task, exactly as today.
- **Clearing:** emptying the search box shows every task again.
- **No matches:** when there are tasks but none matches, the list area says
  `No tasks match "<search text>".` instead of "Nothing to do. Add a task above."
- **Done and open tasks** are both searched; the search doesn't care about completion or due date.
- **Rows behave as usual:** a shown row can be ticked, have its due date changed or be deleted,
  and the search stays in place.
- **Adding while searching:** the new task is saved and the search stays in place. It shows if its
  title matches the search, otherwise it stays hidden until the search is cleared.
- **Counter:** "N remaining" keeps counting all open tasks, not only the ones shown.
- The search is not saved; reloading the page starts with an empty search.

## Edge cases
- No tasks at all, with or without search text: "Nothing to do. Add a task above." (not the no-match message).
- The search text is longer than any title: no matches, no error.
- Deleting the last matching task while searching: the no-match message appears.
- Ticking a task done while searching doesn't hide it (it still matches).
- Search text with characters like `%` or `_` only matches titles that contain those characters.

## Acceptance criteria
1. **AC1:** Given tasks "Buy milk", "Call mum" and "Pay bills", when I search "il", then only "Buy milk" and "Pay bills" are shown.
2. **AC2:** Given a task "Buy milk", when I search "MILK" or "bUy", then it's shown.
3. **AC3:** Given a task "Čistit okna", when I search "čist", then it's shown.
4. **AC4:** Given tasks "Buy milk" and "Pay bills", when I search "  milk  ", then only "Buy milk" is shown.
5. **AC5:** Given some tasks, when the search is empty or only spaces, then every task is shown.
6. **AC6:** Given a search that hides some tasks, when I clear the search box, then every task is shown again.
7. **AC7:** Given tasks "100% done" and "Buy milk", when I search "%", then only "100% done" is shown; when I search "_", then no task is shown.
8. **AC8:** Given tasks but none containing "xyz", when I search "xyz", then the list shows `No tasks match "xyz".` and no rows.
9. **AC9:** Given no tasks, when I search anything, then the list shows "Nothing to do. Add a task above.".
10. **AC10:** Given a done task "Buy milk" and an open task "Buy bread", when I search "buy", then both are shown.
11. **AC11:** Given 3 open tasks of which 1 matches the search, then the counter still says "3 remaining".
12. **AC12:** Given the search "milk", when I add "Oat milk", then it's shown; when I add "Call mum", then it's saved but not shown until the search is cleared.
13. **AC13:** Given a search showing some tasks, when I tick, re-date or delete a shown task, then the change is saved and the search text and filtering stay.
14. **AC14:** Given any search, then no task is changed or deleted by searching, and after a page reload the search is empty and every task is shown.
