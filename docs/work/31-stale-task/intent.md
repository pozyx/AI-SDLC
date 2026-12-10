# Intent: Changing a task that was deleted in another tab breaks the page (#31)

Status: approved by Martin on 2026-12-10 (in chat)
Issue: [#31](https://github.com/pozyx/AI-SDLC/issues/31)

## Problem
With the app open in two tabs, a task deleted in one tab still shows in the other. Ticking it there,
changing its due date or priority, or adding a tag to it fails, and the failure isn't handled: the page
stops responding until it's reloaded, and nothing tells the user why. Found by reading the code during
the review of #7; not yet reproduced in a browser.

## Who it's for
Anyone who keeps the app open in more than one tab or window and deletes a task in one of them,
then acts on that task in another tab before reloading it.

## Success criteria
- Following the issue's steps (two tabs, delete a task in tab 1, tick it in tab 2), the page in tab 2 keeps
  working: further actions there succeed without a reload.
- Tab 2 tells the user that the task no longer exists.
- After that, tab 2's list no longer shows the deleted task, and it shows the list as it currently is,
  including other changes made in other tabs up to that moment.
- Ticking or unticking, changing the due date, changing the priority and adding a tag all behave the same way
  when the task is gone.
- What keeps working as it does now: these four actions on a task that still exists; deleting a task that's
  already gone and removing a tag from it (neither fails today); the existing message for an invalid tag.

## Out of scope
- Live sync between tabs: other tabs don't update on their own while nobody acts in them. It's wanted
  (every open tab or window always current, even side by side) but goes in a separate issue.
- Conflicts where a task was changed, not deleted, in another tab: the last change still wins silently.
- Several users or devices; this stays a single-user app.
- Other places that might fail the same way, beyond these four row actions.
