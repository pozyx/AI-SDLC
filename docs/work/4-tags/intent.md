# Intent: Tags, and filtering the list by tag (#4)

Status: approved by Martin on 2026-12-07 (in chat)
Issue: [#4](https://github.com/pozyx/AI-SDLC/issues/4)

## Problem
All tasks sit in one flat list. Someone with tasks from several areas of life (home, work, ...) has to
scan past everything else to find the tasks for the area they're working on right now.

## Who it's for
A user with many tasks spread across a few areas, who wants to focus on one area at a time.

## Success criteria
- A task can have several tags, or none. Tasks without tags work exactly as now.
- The user can add tags to a task and remove them again, both on new and existing tasks.
- The user can see a task's tags in the list.
- The user can pick one tag and see only the tasks that have it; clearing the filter shows all tasks again.
- The same tag typed slightly differently (e.g. `Home` vs `home`, extra spaces) counts as one tag, not two.
- Existing tasks and data keep working after the change.

## Out of scope
- Filtering by more than one tag at once (AND / OR combinations).
- Renaming or deleting a tag across all tasks at once; tags are managed per task.
- Tag colours, icons or a separate tag management page.
- Remembering the chosen filter across page reloads.
- How the tag filter combines with search (F3, #5, built in parallel); that is settled when both are merged.
