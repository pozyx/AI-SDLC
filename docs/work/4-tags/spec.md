# Spec: Tags, and filtering the list by tag (#4)

Status: approved by Martin on 2026-12-07 (in chat)
Intent: [intent.md](intent.md)

## Behaviour
- **What a tag is:** a short word or phrase, such as `home` or `side project`. A tag is saved in a
  normal form: spaces at the start and end are removed, runs of spaces inside become one space,
  and it's lower-cased. `  Home `, `HOME` and `home` are all the tag `home`. A tag can be up to
  30 characters long (after normalising) and can't contain a comma.
- **Adding a task:** the add form has an optional "Tags" box next to the date box. You type
  tags separated by commas (`home, garden`). An empty box adds the task with no tags, exactly as
  today. Empty entries (`home,,garden` or a trailing comma) are ignored, and a tag typed twice is
  saved once.
- **Each row** shows the task's tags as small chips, sorted alphabetically, each with a ✕ that
  removes that tag from the task straight away. Next to the chips is a small "add tag" box: you type
  a tag and press Enter to add it to that task. Adding a tag the task already has changes nothing.
- **Filter bar:** above the list, one button for each tag used by at least one task, sorted
  alphabetically. Clicking a tag shows only the tasks that have it (done and not done). The chosen
  tag's button is marked as active, and a "Show all" button clears the filter. With no tags in use,
  there's no filter bar at all.
- The list keeps its current order, filtered or not. The "N remaining" counter always counts all
  open tasks, not just the shown ones.
- The filter isn't remembered: a page reload shows all tasks.

## Edge cases
- A tag that's empty after normalising (only spaces) is ignored, not an error.
- A tag longer than 30 characters: nothing is saved (neither the task nor any of its tags), and an
  error message says so, the same way a too-long title does today.
- A comma in the row's "add tag" box splits it into several tags, as in the add form.
- When the active filter's tag is no longer on any task (its tag removed from the last task, or
  the last task with it deleted), the filter clears and all tasks show.
- Adding a task while a filter is active: if the new task doesn't have the active tag, the filter
  clears so the new task is visible.
- Deleting a task removes its tags with it. A tag that no task uses anymore disappears from the filter bar.
- Tasks created before this change have no tags and behave exactly as before.
- Adding a task with an invalid title fails as today, whatever is in the Tags box.

## Acceptance criteria
1. **AC1:** Given the add form, when I add a task with a title and an empty Tags box, then it's saved with no tags.
2. **AC2:** Given the add form, when I add a task with tags `home, garden`, then it's saved with the tags `garden` and `home`.
3. **AC3:** Given the add form, when I enter tags `  Home `, `HOME`, `big   job`, then the task's tags are `big job` and `home`.
4. **AC4:** Given the add form, when I enter tags `home,, ,`, then the task has only the tag `home`.
5. **AC5:** Given the add form, when I enter a tag longer than 30 characters, then no task is added and an error message is shown.
6. **AC6:** Given a task, when I add a tag to it, then it has that tag after a page reload.
7. **AC7:** Given a task with the tag `home`, when I add `Home` to it, then it still has `home` once.
8. **AC8:** Given a task with tags, when I remove one, then it no longer has that tag after a page reload, and keeps the others.
9. **AC9:** Given tasks tagged `home`, `work`, and one with no tags, when I look at the filter bar, then it shows `home` and `work`, in that order.
10. **AC10:** Given tasks tagged `home` (one done, one open) and a task tagged `work`, when I choose `home`, then only the two `home` tasks show.
11. **AC11:** Given the `home` filter is active, when I choose "Show all", then all tasks show.
12. **AC12:** Given the `home` filter is active and one task tagged `home`, when I remove `home` from it, then the filter clears, all tasks show, and `home` is gone from the filter bar.
13. **AC13:** Given the `home` filter is active and one task tagged `home`, when I delete that task, then the filter clears and `home` is gone from the filter bar.
14. **AC14:** Given the `home` filter is active, when I add a task without the tag `home`, then the filter clears and the new task shows.
15. **AC15:** Given the `home` filter is active, when I add a task with the tag `home`, then the filter stays and the new task shows.
16. **AC16:** Given the `home` filter is active, then the "N remaining" counter still counts all open tasks.
17. **AC17:** Given no task has a tag, then there's no filter bar.
18. **AC18:** Given a database created before this change, when the app starts, then existing tasks load with no tags.
