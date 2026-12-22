# Process log

Open process ideas: something in the process that got in the way, or an idea to improve it, noticed during any work.
One dated line each, with where it was seen. Don't stop the work to fix it; `/sdlc:retro` handles the lines later and moves
each one to its record in `docs/retros/`. Fix it at once only if it blocks the work or is unsafe. A line a retro finds
too big for itself stays here, marked "needs its own design", until it gets one.

Format: `- <date>: <what happened or the idea> (<where: issue, PR, file>)`

## Open

- 2026-12-09: `claude-review` doesn't review commits pushed after its first review on a PR (the plugin skips PRs it has
  already commented on). Seen again on PR #50 (2026-12-22): the later passes were green without a review. Fixed on
  2026-12-22, before trial pass 3 (Martin: every push is reviewed): the prompt asks for a review after every push, and
  the check counts only comments posted during its own run. Closed once a second push to a PR gets its own review; the
  PR with the fix can't show it. (PR #30, PR #50, pass-4-notes)
- 2026-12-22: The hooks docs list a `sessionTitle` output for UserPromptSubmit and SessionStart. If the desktop app
  honours it, the title could change there without asking Claude to set it; try it live. (`phase_title.py`, retro
  2026-12-22)
