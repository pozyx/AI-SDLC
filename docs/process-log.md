# Process log

Open process ideas: something in the process that got in the way, or an idea to improve it, noticed during any work.
One dated line each, with where it was seen. Don't stop the work to fix it; `/retro` handles the lines later and moves
each one to its record in `docs/retros/`. Fix it at once only if it blocks the work or is unsafe. A line a retro finds
too big for itself stays here, marked "needs its own design", until it gets one.

Format: `- <date>: <what happened or the idea> (<where: issue, PR, file>)`

## Open

- 2026-12-09: `claude-review` doesn't review commits pushed after its first review on a PR (the plugin skips PRs it has
  already commented on); needs its own design. Planned for Pass 5. (PR #30, pass-4-notes)
- 2026-12-15: Hook-test gaps from the second review of the plugin: the Stop hook's edge cases (no test command, no
  failureLines, a bad regex, the 4000-character cut), session start (PR line, stub rewrite, no CLAUDE_PLUGIN_DATA,
  resume), `plugin_rules.prune`, MultiEdit in protect_paths, the formatter's first match and a bad regex,
  `sdlc-pr-status` arguments, the templates' placeholders. (pass4/plugin PR review)
- 2026-12-15: Trigger-eval gaps: setup never fires on its own ("set up sdlc for this project"); spec and plan-work on
  an item without the earlier approval. (pass4/plugin PR review)
- 2026-12-15: The journal convention (how `docs/journal/pass-N.md` is written: facts, the user's answers marked as
  theirs, lessons) was in the old `.claude/rules/work-items.md` and is now written down nowhere; course-only, so decide
  whether it belongs in CLAUDE.md. (pass4/plugin PR review)
- 2026-12-15: Setup skill nits from the last review of pass4/plugin: the allow-rule note should say git refuses `-D`
  with `--no-merged` (tested: exit 129, nothing deleted) rather than imply only `-a *` is unsafe; a check-mode line
  splits the inline code `gh api`; no hook-test case yet for "Status:" followed by "approved" on the next line.
- 2026-12-20: Re-verify after a review fix: say in the verify skill / work-items rule that `verify.md`'s status line keeps its standard form (`Status: approved by … (in chat)`) and the re-approval for the new commit goes in the re-verification section (#6 review).
