# Spec: "Remaining" counter goes wrong after deleting a finished task (#1)

Status: approved by Martin on 2026-12-05
Intent: [intent.md](intent.md)

## Behaviour
- The "N remaining" counter shows the number of tasks on the list that aren't done. That's the only rule;
  it's the same number a page reload shows.
- It's right after every change on the page (add, tick, untick, delete), without a reload.

## Edge cases
- Deleting a done task leaves the counter unchanged; deleting an open task lowers it by one.
- An empty list, or a list where every task is done, shows 0, never a negative number.
- A failed change (e.g. adding an invalid title) leaves the counter unchanged.

## Acceptance criteria
1. **AC1 (the reported bug):** Given three open tasks, when I tick one and then delete that same task,
   then the counter shows 2.
2. **AC2:** Given an open task among others, when I delete it, then the counter drops by one.
3. **AC3:** Given tasks that are all done, when I delete them one by one, then the counter stays at 0.
4. **AC4:** After any sequence of adds, ticks, unticks and deletes, the counter equals the number of open
   tasks, and equals what a page reload shows.
