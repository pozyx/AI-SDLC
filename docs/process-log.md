# Process log

Open process ideas: something in the process that got in the way, or an idea to improve it, noticed during any work.
One dated line each, with where it was seen. Don't stop the work to fix it; `/sdlc:retro` handles the lines later and moves
each one to its record in `docs/retros/`. Fix it at once only if it blocks the work or is unsafe. A line a retro finds
too big for itself stays here, marked "needs its own design", until it gets one.

Format: `- <date>: <what happened or the idea> (<where: issue, PR, file>)`

## Open

- 2026-12-24: the intent, spec and plan-work skills read an issue with `gh issue view <n> --comments`. When Claude runs it, that prints
  only the comments, not the issue's text (nothing at all for #58). Use `--json title,body,comments` (seen on #58; an unattended
  run gets the text from the action, so it isn't affected)
- 2026-12-24: a review isn't recorded for the gate when the session's folder isn't the reviewed branch's checkout (branch in a worktree, session in the main checkout); it had to be repeated from the worktree (`plugin-own-repo`).
- 2026-12-24: false alarm of `guard_bash.py`: a command that copies *from* `~/.claude/plugins/data/` to a scratch folder, among other commands, was denied as a write into
  an installed plugin. That folder holds a plugin's data, not its installed copy.
- 2026-12-24: the phase takes any branch with a number in its name for a work item: `step-3-done` was shown as `[verify] #3 due-dates` (`hooks/phase.py`).
