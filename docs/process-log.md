# Process log

Open process ideas: something in the process that got in the way, or an idea to improve it, noticed during any work.
One dated line each, with where it was seen. Don't stop the work to fix it; `/retro` handles the lines later and moves
each one to its record in `docs/retros/`. Fix it at once only if it blocks the work or is unsafe. A line a retro finds
too big for itself stays here, marked "needs its own design", until it gets one.

Format: `- <date>: <what happened or the idea> (<where: issue, PR, file>)`

## Open

- 2026-12-09: `claude-review` doesn't review commits pushed after its first review on a PR (the plugin skips PRs it has
  already commented on); needs its own design. Planned for Pass 5. (PR #30, pass-4-notes)
- 2026-12-20: Team setups: setup should ask how many human approvals a PR needs (the ruleset template fixes
  `required_approving_review_count` at 0; GitHub never counts the author's own). With 1 or more, review-work requests
  reviewers and waits instead of asking the author for "Approve for merge", and the approval can't be recorded by
  pushing to the branch afterwards (stale-review dismissal or last-push approval would undo it); `phase.py` needs a
  "done" that isn't such a push. Needs its own design: next, on its own branch, before trial pass 2 (retro
  2026-12-20, Martin). (#6 trial)
