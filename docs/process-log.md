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
- 2026-12-23: after Claude pushed to its open PR, `sdlc-pr-status` said only "no checks reported", though GitHub held them
  (`action_required`). It should say so and give the PR's link and the button's name, "Approve workflows to run"; Martin looked for it
  for a while and took the review form's Approve for it (PR #62)
- 2026-12-23: `verify.md` was merged with AC7 and AC8 still "Not run, open until CI is green". CI ran them, but in an unattended item
  nobody closes such a line afterwards (#57, PR #62)
- 2026-12-23: (Martin) how do you see that an unattended run is stuck? Its comment shows finished or failed, but a run that hangs just
  looks busy until the 90-minute limit; only the Actions page shows it (#57)
- 2026-12-23: `/sdlc:setup` offers the `@claude` workflow since 0.5.1, but nobody has run setup with it yet; only the filled-in
  template was checked (PR #64)
- 2026-12-23: (Martin) "I learn about the feature, but then I stop using it because I forget about it." For Auto-fix it's solved (the plugin
  now always asks after opening a PR, his choice). Which other features should the process offer at the right moment, instead of relying
  on memory? (PR #65)
- 2026-12-23: Auto-fix also wakes the session for "No issues found" from `claude-review`, i.e. after every push. Harmless, but it costs a
  turn each time (PR #65)
- 2026-12-23: `plugins/sdlc/rules/github.md` says `claude-review` skips itself on a PR that changes a workflow file. It ran in full on
  PR #64 and #65, which changed other workflows; probably only a change to its own file counts. Check and correct
- 2026-12-23: the instructions an unattended session gets are close to the 10,000-character limit of a hook's output (about 9,700). The next
  addition needs something removed, or the unattended part moved elsewhere (PR #65)
- 2026-12-24: the same maintenance check gives very different depth: 8 turns on GitHub against 13 to 16 in rehearsals, with three known
  test gaps missed and major updates listed as "small". Say in the report how deep it looked, ask for more, or use Opus? (issue #66)
- 2026-12-24: eval of `sdlc:code-reviewer`: 15 of 15 mistakes in code found, but of the two false claims in a spec, one 1 of 3 (tests that don't exist) (`evals/code-reviewer/README.md`).
  Fix: a check of its own that every test a stage file names exists and does what the file says. Then run the eval again
- 2026-12-24: the reviewer found nothing in the real run of #57 and something in 3 of 3 eval runs on the same commit. Should the
  prompt it gets be fixed (one neutral sentence), instead of whatever Claude writes?
- 2026-12-24: nothing reminds the maintainer to rerun an eval. Decided by Martin: when a retro changes something that has an eval (now
  `sdlc:code-reviewer`), `/sdlc:retro` should suggest running it, also when its model
  changes. It asks, because a full run takes minutes and costs about $3
