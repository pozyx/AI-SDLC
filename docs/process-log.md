# Process log

Open process ideas: something in the process that got in the way, or an idea to improve it, noticed during any work.
One dated line each, with where it was seen. Don't stop the work to fix it; `/retro` handles the lines later and moves
each one to its record in `docs/retros/`. Fix it at once only if it blocks the work or is unsafe. A line a retro finds
too big for itself stays here, marked "needs its own design", until it gets one.

Format: `- <date>: <what happened or the idea> (<where: issue, PR, file>)`

## Open

- 2026-12-09: `claude-review` doesn't review commits pushed after its first review on a PR (the plugin skips PRs it has
  already commented on); needs its own design. Planned for Pass 5. (PR #30, pass-4-notes)
