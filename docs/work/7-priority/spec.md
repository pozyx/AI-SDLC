# Spec: Task priority, and sorting by priority (#7)

Status: approved by Martin on 2026-12-09 (in chat)
Intent: [intent.md](intent.md)

## Behaviour
- **Priority:** every task has exactly one priority: Low, Normal or High.
- **Adding a task:** the add form has a priority dropdown with Low, Normal and High, set to Normal. After a
  successful add it goes back to Normal, as the other boxes are emptied.
- **Each row** has a dropdown showing the task's priority. Choosing another one saves it straight away. Finished
  tasks have it too, and it can be changed there as well.
- **High stands out:** on an unfinished high task the dropdown is bold and coloured. Low, normal and all finished
  tasks have a plain dropdown. The word is always shown, so it doesn't rely on colour alone.
- **Today's order** is the order in which tasks were added, oldest first, finished or not. The page opens in this order.
- **"Sort by priority" button:** above the list. Clicking it switches to priority order and marks the button as
  active; clicking it again goes back to today's order.
- **Priority order:** all unfinished tasks first, then all finished ones. Within each of the two groups: high, then
  normal, then low. Tasks in the same group with the same priority keep today's order.
- **Rows move straight away:** in priority order, adding, ticking or unticking a task or changing its priority puts it in
  its right place without a reload. In today's order, none of these moves existing rows, and a new task goes last.
- **Search and the tag filter** decide which tasks show; the button decides only their order. Using one doesn't reset
  the other.
- Due dates, overdue highlighting and the "N remaining" counter work as before. Being overdue doesn't change a task's
  priority or its place in the list.
- The chosen order isn't remembered: a page reload opens in today's order.

## Edge cases
- No tasks, or no task matching the search: the same messages as today, in either order. The button still shows and works.
- All tasks have the same priority and none is finished: both orders look the same.
- Unticking a finished task in priority order moves it back up among the unfinished tasks, to the place its priority
  gives it.
- Changing a finished task's priority in priority order moves it only among the finished tasks.
- Adding or removing a tag, or changing a due date, in priority order: the order stays and no row moves.
- Adding a task that clears the tag filter (as today, when it doesn't have the chosen tag) leaves the order as it is.
- A refused add (blank title, too-long tag) keeps the chosen priority in the form, as it keeps the other boxes.
- Tasks created before this change are normal priority and keep their title, due date, tags and finished state.

## Acceptance criteria
"A, B, C" below means the rows from top to bottom. Tasks are added in the order they're listed.

### Setting and showing priority
1. **AC1:** Given the add form, when I add "Buy milk" without touching the priority dropdown, then its row shows
   Normal, also after a page reload.
2. **AC2:** Given the add form, when I choose High and add "Pay rent", then its row shows High, also after a page
   reload, and the form's dropdown is back to Normal.
3. **AC3:** Given a normal task "Sort photos", when I choose Low in its row, then it shows Low, also after a page reload.
4. **AC4:** Given the add form with High chosen and a title of only spaces, when I click Add, then no task is added,
   "Title is required." shows and the dropdown still says High.
5. **AC5:** Given an unfinished high, normal and low task and a finished high task, then only the unfinished high task's
   dropdown is highlighted, and each dropdown shows its task's priority as a word.

### Order
6. **AC6:** Given "Photos" (low), "Milk" (normal) and "Rent" (high), when I open the page, then the list shows Photos,
   Milk, Rent and the "Sort by priority" button isn't active.
7. **AC7:** Given the tasks from AC6, when I click "Sort by priority", then the list shows Rent, Milk, Photos and the
   button is active.
8. **AC8:** Given the list from AC7, when I click "Sort by priority" again, then the list shows Photos, Milk, Rent and the
   button isn't active.
9. **AC9:** Given "Milk" (normal), "Rent" (high), "Bread" (normal) and "Tax" (high), when I sort by priority, then the
   list shows Rent, Tax, Milk, Bread.
10. **AC10:** Given "Old low" (low, finished), "Old high" (high, finished), "Photos" (low) and "Milk" (normal), when I
    sort by priority, then the list shows Milk, Photos, Old high, Old low.
11. **AC11:** Given priority order is on, when I reload the page, then the list is in today's order and the button isn't active.

### Changes while sorted by priority
Each starts from "Milk" (normal), "Rent" (high) and "Photos" (low), sorted by priority: Rent, Milk, Photos. The results
show without a reload.

12. **AC12:** When I add "Tax" with priority High, then the list shows Rent, Tax, Milk, Photos.
13. **AC13:** When I tick Rent, then the list shows Milk, Photos, Rent.
14. **AC14:** Given Rent is ticked, when I untick it, then the list shows Rent, Milk, Photos.
15. **AC15:** When I change Photos to High, then the list shows Rent, Photos, Milk.
16. **AC16:** When I add the tag `home` to Photos and set its due date to yesterday, then the list still shows Rent,
    Milk, Photos, and Photos shows as overdue.

### Together with existing features
17. **AC17:** Given "Buy milk" (low), "Call mum" (high) and "Buy bread" (high), when I search "buy" and sort by priority,
    then the list shows Buy bread, Buy milk; when I turn the sorting off, then it shows Buy milk, Buy bread and the
    search still says "buy".
18. **AC18:** Given "Paint" (low, tag `home`), "Report" (high, tag `work`) and "Roof" (high, tag `home`), when I choose
    the tag `home` and sort by priority, then the list shows Roof, Paint; when I choose "Show all", then it shows
    Report, Roof, Paint.
19. **AC19:** Given three unfinished tasks and one finished one, when I sort by priority and change a task's priority,
    then the counter says "3 remaining" throughout.
20. **AC20:** Given today's order and "Milk", "Rent" and "Photos" (all normal), when I change Photos to High and tick Milk,
    then the list still shows Milk, Rent, Photos.
21. **AC21:** Given a database from before this change with a finished task that has a due date and a tag, when the app
    starts, then that task is normal priority and still has its title, due date, tag and finished state.
