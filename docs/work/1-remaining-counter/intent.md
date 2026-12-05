# Intent: "Remaining" counter goes wrong after deleting a finished task (#1)

Status: approved by Martin on 2026-12-05
Issue: [#1](https://github.com/pozyx/AI-SDLC/issues/1)

## Problem
Deleting a task that is already done lowers the "remaining" counter, although the number of unfinished
tasks hasn't changed. Repeated, the counter can go negative. A page reload shows the right number again,
so the stored data is fine; what the page shows is wrong.

## Who it's for
Anyone using the list: they rely on the counter to know how much is left.

## Success criteria
- The counter always equals the number of unfinished tasks on the list, after any add, tick, untick or
  delete, without a reload.
- It never goes negative.

## Out of scope
- Any other change to the counter (wording, placement, counting done tasks).
