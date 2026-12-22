# Process log

Open process ideas: something in the process that got in the way, or an idea to improve it, noticed during any work.
One dated line each, with where it was seen. Don't stop the work to fix it; `/retro` handles the lines later and moves
each one to its record in `docs/retros/`. Fix it at once only if it blocks the work or is unsafe. A line a retro finds
too big for itself stays here, marked "needs its own design", until it gets one.

Format: `- <date>: <what happened or the idea> (<where: issue, PR, file>)`

## Open

- 2026-12-09: `claude-review` doesn't review commits pushed after its first review on a PR (the plugin skips PRs it has
  already commented on); needs its own design. Planned for Pass 5. (PR #30, pass-4-notes)
- 2026-12-21: The review gate wants a recorded `sdlc:code-reviewer` review even on a branch that only changes the
  review-free paths (`review_gate.py` `check()`: no record = deny), though the instructions say a review covers
  "everything outside the review-free paths". A docs-only PR still costs a reviewer run. Let a branch whose own
  commits are all review-free pass without a record, with a hook test. (pass4/notes-team-review)
- 2026-12-21: Fixing every reviewer suggestion on plugin prose took 26 fresh `sdlc:code-reviewer` rounds before one
  found nothing (pass4/trial2-steps: setup's ruleset order). No bugs after round 3; each round found new, smaller edge
  cases. The process has no stopping rule for suggestion-only rounds; Martin chose to fix all to see where it goes.
  (pass4/trial2-steps)
- 2026-12-21: The ruleset template and setup 9.4 don't know `require_extra_approval_for_unattributed_changes` (GitHub's
  Copilot setting, on by default). This repo's file now sets it, but a fill from the template would drop it.
  (sdlc-setup)
- 2026-12-21: `/sdlc:verify`'s "not built yet" check only looks for commits under `paths.code`, so a work item whose fix
  is only in `tests/` (a package reference in the test project) reads as not built. It could look at `paths.tests` too.
  (#44 verify)
- 2026-12-22: A change to one XML comment, asked for by the human reviewer, went through the full loop twice: all verify
  rows, a new approval of `verify.md` and a fresh `sdlc:code-reviewer` each time, because the second review suggested more
  wording. A lighter path for changes that can't affect behaviour might be enough. (#44 review, PR #50)
- 2026-12-22: The session title shows a stage that has a file (intent, spec, plan, verify, review; not the build) only
  once that file is saved: during plan mode it still says `[spec ✓]`. Agreed with Martin: starting a stage's skill
  moves the title to that stage at once, but only forward to the stage that is due next; where the files disagree, the
  files win. The status line uses the same logic (`phase.py`). To check first: does one hook see both a typed command
  and a skill Claude starts? (#44 trial, `phase_title.py`)
- 2026-12-22: In team mode the title stays at `[approval]` after the merge. The merge is visible only once `main` is
  pulled, and on `main` the hook finds no work item, so `[done]` is never set in the main checkout. The hook could
  remember the session's last work item. (#44 trial, `phase_title.py`)
- 2026-12-22: `/sdlc:setup` run to go back to solo found nothing to do, since the profile already answered the
  question. When nothing is missing, it should list the settings one may want to change and what to type; the argument
  hint shows only `[check]`, and the skill doesn't say that other text is a requested change that wins over the
  profile. (#44 trial, setup skill)
