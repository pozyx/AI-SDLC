# Process log

Open process ideas: something in the process that got in the way, or an idea to improve it, noticed during any work.
One dated line each, with where it was seen. Don't stop the work to fix it; `/sdlc:retro` handles the lines later and moves
each one to its record in `docs/retros/`. Fix it at once only if it blocks the work or is unsafe. A line a retro finds
too big for itself stays here, marked "needs its own design", until it gets one.

Format: `- <date>: <what happened or the idea> (<where: issue, PR, file>)`

## Open

- 2026-12-23: an unattended run put intent, spec, plan and red tests in one commit, though `plugins/sdlc/unattended.md` says to
  commit and push after every stage and the build rules want the red tests on their own (#57, PR #62)
- 2026-12-23: the same run changed the tests and the spec in the commit with the fix, so the new rows were never seen red; it
  said so, but nothing asks for a red run of tests that change after the first one (#57, PR #62)
- 2026-12-23: its spec describes a method, not what the user sees, although the spec skill forbids that; so nobody noticed that
  no test covers the open page (#57, PR #62)
- 2026-12-23: `sdlc:code-reviewer` found nothing in PR #62, but the spec contradicted its own ACs, and `verify.md` named page
  tests that don't exist. Should it check the claims in the stage files too? (#57, PR #62)
- 2026-12-23: idea (Martin): unattended mode in a local session, e.g. for work that needs something only this machine has. It would
  need its own worktree, a push without a question, and the merge approval in chat, because the PR would be the user's own (Pass 5)
- 2026-12-23: (Martin) a file path in chat became a link that opened "Couldn't find this file": the file was only on the PR's branch,
  which isn't checked out here. "Naming files" should say: link to GitHub, on that branch, for a file that isn't in the
  checkout (PR #62)
