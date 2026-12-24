# Spec: The Add button has no pointer cursor (#58)

Status: unattended, to be approved with the PR
Intent: [intent.md](intent.md)

## Behaviour
When the mouse is over the **Add** button of the add form, the cursor is the hand (pointer), like over a task's ✕, the
tag filter buttons and "Sort by priority". Nothing else on the page changes: the add form's boxes and button keep their
place, size and look, and every row looks as today.

Today (checked in `src/TodoApp/wwwroot/app.css`): the ✕, the filter buttons, "Sort by priority", "Export" and the ✕ in
a tag already show the hand; only **Add** doesn't. `docs/features.md` doesn't describe cursors, so it doesn't change.

## Edge cases
- The ✕ of a task still shows the hand.
- A narrow window, where the form wraps: the button keeps its place and size as today.
- The form after a refused add (message shown): Add still shows the hand.

## Acceptance criteria
1. **AC1:** Given the page with any tasks, when the mouse is over **Add**, then the cursor is the hand (computed
   `cursor: pointer`).
2. **AC2:** Given the page with a task "milk", when the mouse is over its ✕, then the cursor is still the hand.
3. **AC3:** Given the page at 1280 px and at 360 px wide, the **Add** button's position and size, and its text's
   alignment, are the same as before the change (within 1 px), and the boxes of the add form don't move.
4. **AC4:** Given the page with tasks and tags, the controls that show the hand today keep it: "Sort by priority",
   "Export CSV", the tag filter buttons (including "Show all") and the ✕ in a tag (`app.css` gives `.todo-sort`,
   `.todo-export`, `.todo-filter button` and `.todo-tag button` `cursor: pointer`). Added on the PR at pozyx's request:
   a guard only, `app.css` doesn't change for it.
