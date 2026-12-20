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
- 2026-12-20: The phase title jumps to `[spec]` as soon as the intent is approved, before the spec starts; show
  "next: <stage>" until that stage's file exists (`phase.py`, `phase_of()`). Same for plan, and build → verify. (#6 trial)
- 2026-12-20: Gates: Martin prefers two replies, **Approve** and **Approve and start <next stage>**, so going on takes
  one click and pausing stays possible (may still be reconsidered). Changes the gate rule ("the same two replies every
  time") and each skill's "don't start it in the same turn". (#6 trial)
- 2026-12-20: "A gate is a good place to `/compact` or `/clear` when `/context` is high" never fired (about 650 messages
  by the review gate): Claude can't see its own context use. Say it at every gate from verify on, or show context use
  in the status line. (#6 trial)
- 2026-12-20: Verify sent the file for Martin to check only as an attachment card, and he missed it ("where is the
  spreadsheet?"). When asking the user to open a file, put its path in the message, and the Windows path under WSL.
  (#6 verify)
- 2026-12-20: `phase.py` only matches `Status: approved`, so a `Status: re-approved by …` line kept the title and the
  status line at `[verify]` during review (the rule part is the line above about re-verify). Also accept
  `re-approved`, with a hook test. (#6 review)
- 2026-12-20: Team setups: setup should ask how many human approvals a PR needs (the ruleset template fixes
  `required_approving_review_count` at 0; GitHub never counts the author's own). With 1 or more, review-work requests
  reviewers and waits instead of asking the author for "Approve for merge", and the approval can't be recorded by
  pushing to the branch afterwards (stale-review dismissal or last-push approval would undo it). Martin: build it at
  the retro, then test in a new trial pass with a second GitHub account; needs its own design. (#6 trial)
- 2026-12-20: `sdlc-pr-status 43` in waiting mode exited 8 ("checks still running") right after the approval commit was
  pushed, though its header says 8 comes only with `--now`. Likely a race: just after a push `gh pr checks` still
  lists finished checks, so the "checks listed" loop ends and `--watch` returns at once. Wait for checks on the current
  head commit, or keep watching on 8 while time is left; add a fake-gh test. The trial session started a second
  watcher. (PR #43)
- 2026-12-20: Spec questions: the first one didn't say "1 of 2"; only the second did. (#6 spec)
- 2026-12-20: Build warning NU1903: test dependency `Microsoft.Extensions.Validation` 10.0.13 has a known
  high-severity vulnerability; not from #6. Candidate for an issue of its own. (#6 verify.md)
