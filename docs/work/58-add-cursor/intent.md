# Intent: The Add button has no pointer cursor (#58)

Status: unattended, to be approved with the PR
Issue: [#58](https://github.com/pozyx/AI-SDLC/issues/58)

## Problem
Hovering over the **Add** button shows the normal arrow instead of the hand that the app's other buttons show (a task's
✕, the tag filter buttons, "Sort by priority"). So it looks less clickable than the rest. Found by reading the code
while testing the review prompt, not yet seen in a browser: the change for due dates
([#3](https://github.com/pozyx/AI-SDLC/issues/3)) split the style that gave both the Add button and the ✕ the hand, and
only the ✕ kept it.

## Who it's for
Anyone adding a task with the mouse.

## Success criteria
- Hovering over **Add** shows the hand cursor.
- The add form and the task rows otherwise look and behave as they do today: same layout, sizes and colours, and the ✕
  still shows the hand.

## Out of scope
- A general review of cursors or button styles elsewhere in the app.
- Any change to what **Add** does.
