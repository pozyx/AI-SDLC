# Pass 5: raw notes (input for pass-5.md)

## Start (2026-12-23)

- `claude-review` with its agents works on GitHub: on PR #60 Sonnet, Haiku and Opus all ran (95 s, $0.82 at API prices).
  Closes the open item from pass-4.md.
- Order: issue → PR by `@claude`, late comment with Auto-fix, nightly workflow, evals, and the big retro **last**, so that it
  covers the other steps too (the plan has it before the evals).

## Issue → PR by `@claude`: design

- Martin asked what it is for: is it part of normal development, or optional? Answer: an extra way in, for small and clear
  items; new features and unclear work stay with a person driving.
- Decision (Martin): **one gate, the PR**; `@claude` runs every stage in one go. The agent opens the PR itself, because
  GitHub doesn't let an author approve their own PR, but Martin can approve Claude's.
- His question "what if something is unclear?": small doubts become assumptions listed in the PR; with a real one it asks
  on the issue and stops, and the answer (a new mention) starts a new run.
- So the plugin gets an **unattended mode** (0.5.0): `plugins/sdlc/unattended.md`, added by the SessionStart hook only when
  `SDLC_UNATTENDED=1`, which only the workflow sets.

## Docs and the action's source (claude-code-action v1, bbf0250)

- By default `@claude` pushes a branch and links to a prefilled PR page; the docs name no switch for opening the PR.
- A `prompt:` input turns off the answer to a mention (agent mode), so the instructions come through the plugin's hook.
- Every new mention on an issue starts a **new branch** from `main`, and the run can push only to that one. An unattended
  run therefore first merges the branch an earlier run left.
- `plugin_marketplaces` also takes a local path, but on a PR that would run the PR's version of our hooks with the secrets
  there. We use the repo's Git URL, i.e. `main`.
- `claude-review` refuses PRs opened by a bot unless it's in `allowed_bots`: added `claude[bot]`.

## Tried locally before the PR (headless, throwaway clones)

- The hook's text arrives and is understood: status line, no plan mode, PR as the only gate.
- With an issue it couldn't read, it left a draft, wrote its questions and stopped, without guessing.
- Two things a runner would have hit: `permissions.allow` in `.claude/settings.json` is ignored in a folder that isn't trusted,
  and the `sdlc` skills need an allow rule. Both are now in `claude.yml`.
- The first two stages on #58 ran in a row, with the right status line, clear ACs and its assumptions listed.

## Review of the branch (`sdlc:code-reviewer`)

- Fixed: a second run could only fast-forward to the first one's branch, which fails once `main` has moved (now a merge);
  the PR didn't request its reviewer; a later session would have counted 0 needed approvals; a change asked on the PR
  skipped the spec and docs; strangers' comments could start the steps before the action's own check.
- Rejected: "the action makes the full clone shallow again" (its source keeps a full history).
- Accepted and written down: the run's token could merge without an approval, because the ruleset requires none (solo:
  Martin couldn't approve his own PRs otherwise). The run is told not to, and `gh pr merge` is off.

## The first run: #57 → PR #62 (2026-12-23)

- PR #61 (unattended mode) merged; issue #57 got a "Decided" section first (whose midnight, a midnight that doesn't exist,
  what the tests must show), because nobody can ask halfway.
- Martin's comment "@claude please take this issue through the whole process and open a PR" was enough. Run
  51355964283: 6 min, $0.62 at API prices, Sonnet with a little Haiku. Stage files, tests, fix, PR with his review requested.
- Checks ran without "Approve and run". `claude-review`: no issues; 65 s, $0.57, its Opus agents ran.
- The new tests on the old code, in a throwaway copy: 4 of 11 fail.
- Martin asked how he'd know that a run is stuck: the comment says finished or error, but not "stuck"; the Actions page does.
- **Decision (Martin):** the main model of `@claude` runs is Opus, like the local sessions. It was Sonnet only because the
  workflow named none. The plugin's agents keep their models (Sonnet, Haiku), as they do locally.

## Martin as gatekeeper on PR #62

- Martin found nothing apparent and asked for a thorough review. Claude's: the fix is right (every hour of 2026 in 419 time
  zones), but the stage files weren't: a spec edge case contradicts AC1 and AC2; "existing page tests cover the refresh" is false (with
  the wait broken to 7 days no page test failed); a midnight that happens twice can be tested (Azores, 2026-10-25).
- Both automated reviews had passed it. Lesson: check what a PR claims about itself, don't only read it.
- Four process findings are in `docs/process-log.md` for the retro.
- PR #63 (Opus) merged first, so that the fixes on PR #62 show Opus's time and cost.
- **Planned (Martin):** after the retro, one more unattended run to confirm its fixes, on #58 (the last open bug; the cursor on
  Add). It passes if: a commit per stage, red tests on their own (or it says why no test can show it), a spec about what the
  user sees, and no claim in `verify.md` that isn't true. One run; what is still wrong then is fixed or dropped, no series of trials.
  It also has to show two fixes that GitHub hasn't proved yet: Claude uses the browser there, and, after one change asked on its PR,
  it builds and tests on that PR.

## A browser for the GitHub run

- Martin asked whether unattended mode could also run locally, mainly for the browser check. It could (noted in the process
  log), but the browser is easier to add on GitHub, and #58 (a cursor) can't be proved without one.
- Tried on a runner first, without Claude (throwaway branch): Chrome is preinstalled, `chrome-devtools-mcp` works headless. Limited to
  `http://localhost`, it also blocked Blazor's WebSocket, so the page showed but wouldn't have reacted; `ws://localhost` had to
  be allowed too. Then a typed task was added, and example.com stayed blocked.
- `sdlc:code-reviewer` doubted that the run may start and stop the app and make the control copy. Rehearsed headless in auto mode with the
  workflow's own arguments: app and control started, both driven in the browser, stopped and removed, no call denied.

## Changes asked on PR #62: the second run

- Martin's comment with three points → run 51379835307 on Opus: 8.5 min, $1.41 (first run on Sonnet: 6 min, $0.62, a whole item).
  All three fixed on the same branch, no second PR, a fresh `sdlc:code-reviewer` without a hook asking for it, `review.md` updated.
- It couldn't build or test, and said so first thing: AC7 and AC8 are "Not run" in `verify.md`. Cause: the action blocks commands that
  run code on PRs whose author has no write access, and it counts bots as such. Now off for PRs by `claude[bot]` only (PR #64).
- The PR's checks wait for "Approve and run" (`action_required`) on the pushes to an open PR, not when Claude opened it.
- Checked here: 238 tests pass. The new page test fails with the old code and with a 7-day wait; the Azores test fails when the
  second midnight is picked.
- Martin: whoever installs the plugin needs this security choice too, not only this repo. So `/sdlc:setup` now offers the `@claude`
  workflow (template) and asks about the loosened setting on its own; the README explains it.
- PR #64 merged (80bab2f): browser, tests on Claude's own PRs, `@claude` in `/sdlc:setup`. Martin first asked who can start `@claude`
  (only people with write access, but Claude reads what strangers wrote on the issue), then kept the exception.
- "Approve and run" was hard to find: GitHub calls it **Approve workflows to run**, under "Awaiting approval" in the PR's upper right
  corner. It starts the checks; the review form's **Approve** is the verdict.
- PR #62: checks green after that click, Martin approved on GitHub, merged (8931fb6), #57 closed. `main`: 238 tests pass.
- Checked before going on (Martin's request): every shortcoming so far is either fixed or a line in `docs/process-log.md`. The retro
  also gets these notes: `/sdlc:retro docs/journal/pass-5-notes.md`.

## Scheduled maintenance check

- Order changed (Martin): the maintenance workflow before Auto-fix, so that Auto-fix has a real PR to work on.
- He asked for its purpose first. **Decision (Martin):** weekly instead of nightly, and configurable in the plugin's setup, along with
  the scope. So it's a skill (`/sdlc:maintenance`), a workflow template and two setup questions, not a prompt in this repo's workflow.
- Design: one report issue with the label `maintenance`; a ticked line is settled and never reported again; nothing new, no change.
  The run gets the job's own token (read code, write issues), not the Claude app's, so "changes no code" is a lock, not a request.
- GitHub: schedules run only from the default branch, in UTC, may be late or skipped on the hour, and stop after 60 days without
  activity in a public repo. Dependabot does the packages part without AI.
- Rehearsed locally with a stand-in for `gh` (Sonnet): 101 s, $0.55, seven findings. Two checked by breaking the code: with
  `/export.csv` gone, or the midnight timer not set again, all 238 tests still pass. One line number was wrong (`Program.cs:264` of 52
  lines). Second run with one line ticked: 63 s, $0.56, issue untouched, and it noticed the wrong line number itself.
- `sdlc:code-reviewer`: the token lock holds and strangers can't influence it, but six gaps in keeping the report (any issue with the label
  counted as the report, a tick set during a run was lost, a check that couldn't run looked clean, a report closed by hand was undefined).
  All fixed. Third rehearsal, with a closed report and an unrelated issue under the same label: right in both, 72 s, $0.57.

## Auto-fix on PR #65

- Docs: it reacts to failed checks, merge conflicts, and comments by **someone other than the PR's owner** who has push access or is a GitHub App.
  So Martin can't play the commenting teammate from his own account; he played one who pushes a wrong change instead.
- Martin asked whether it replaces our waiting script (it goes further: the whole life of the PR, not one push) and how to use it later
  (switched on per PR; worth it when a PR stays open or others review it). Line for the retro.
- First wake-up: `claude-review`'s "No issues found"; nothing to do.
- Second: Martin's commit 7a89f8d ("Simplify the priority sorting", Low before High) turned `build-and-test` red. The app woke the session,
  which found the commit, checked `docs/features.md` for the right order, restored it, ran all 238 tests and pushed, with no question asked.
- Third, without planning it: `claude-review` (its own account, `claude[bot]`) left an inline comment on the same line, with the right cause and
  a suggested fix. The app passed it on; the fix was already pushed, so the answer was a reply in the thread, which is now resolved. So
  one mistake was caught twice, by the tests and by the review.
- **Decision (Martin):** after opening a PR the plugin always asks whether to switch Auto-fix on. The other options were always on, and only when it
  makes sense. Built at once (0.6.0), with a gap found on the way: Auto-fix never reports green checks, so the waiting
  script now runs with Auto-fix on too (before, the plugin skipped it, and nothing would have led to the merge question).
- PR #65 merged (a8bc8ee), Auto-fix on until then.

## The first maintenance run on GitHub

- Run 51458713025, by hand right after the merge: 76 s, $0.21, Sonnet, nothing denied, one issue (#66, by `github-actions`). The limited token was enough.
- Checked against the code. Right: EF Core 11 belongs with .NET 11, no vulnerable package, no TODOs. New and real: the CSV export doesn't
  protect a title that starts with a tab, and titles aren't trimmed ("live formula" isn't proved, and the line number is one off).
- Weaker than the rehearsals: three test gaps found there are missing (two of them proved by breaking the code: `/export.csv`, second
  midnight), so are the small updates to 10.0.16 and the legacy `xunit`; and major updates stand under "Small updates". It took 8 turns, the
  rehearsals 13 to 16. A report shows some of what is there, never all of it.

## Evals: does the code reviewer find known mistakes?

- Eight cases, three runs each (`evals/code-reviewer/`, results in its README): five real ones from the history, three written for it; two of the eight have no mistake. Claude Code's
  safety check first blocked writing changes with deliberate mistakes; Martin allowed that one command.
- Two rounds of three. Mistakes in the code: 15 of 15 both times. False claims in the documents: the contradiction in the spec 2 of 3, then 3 of 3;
  the tests that don't exist 1 of 3 both times. No invented bug.
- Two leaks found while building it: the temporary folder had the case's name, and the old course plan described the "due today" mistake (one
  reviewer said so itself). Both closed, the case rerun: again 3 of 3. The review of the eval
  then found a third: the path to this checkout. No run is known to have used it; closed too, and everything run again (the second round). Lesson: an eval has to be checked for hints before its numbers count.
- Side result: it reported #57 and #58 in the original change of #3, long before anyone noticed them.
- Also reported in all six runs on PR #62's commit, and still in `main`: `TimeUntilNextDay` reads the clock twice; if midnight falls between
  the two, that night's refresh is skipped. A tiny window. Claude's thorough review had missed it.

## Retro, and the confirming run on #58

- Retro 2026-12-24 (PR #69, sdlc 0.7.0): 18 lines handled, none put off. Record: `docs/retros/2026-12-24.md`.
- #58 checked before the run: the text matches the code (`.todo-add button` stands in the `display: flex` rule and has no
  `cursor: pointer`), and what to do is clear. Deliberately nothing added about commits, tests or the browser: the run has to follow the
  process by itself.
- **First run** (51560055375, Opus): 6 min, $1.60, PR #70. Seven commits, each pushed before the next. Checked here: the red commit fails with
  exactly the new test, the head passes 240; old and new version side by side in a browser give the same numbers as `verify.md`
  at 1280 and 360 px. The spec says what the user sees. The browser was used on GitHub, with the version before the fix as control. No untrue claim found.
- Martin asked whether this needs two sessions: no, the run has its own on GitHub.
- **Change asked on the PR** (an inline comment by Martin: extend the stylesheet test to the other controls with the hand) → run 51562215363:
  2 min, $0.57, no command denied. Spec and plan first, then the test, `dotnet build && dotnet test` on its own PR (244 passed; not
  possible on PR #62), a fresh review, `verify.md` and `review.md`. The new cases were green from the start, so it saw them red in a scratch copy, as the new
  rule from the retro asks.
- GitHub held the checks after that push, and `sdlc-pr-status` said so at once, with the PR's link and the button's name: its first real use.
- **All criteria met**, so the retro's fixes hold and no further trial is needed.
- Martin approved PR #70 on GitHub (on its last commit) and gave the go-ahead: merged as `282bad2`.

## Does the review on GitHub find anything? (2026-12-24)

- Martin asked whether it ever caught an error, worried about a hidden bug. The record: one catch in nearly 50 PRs (PR #65, his own reversed sort,
  which the tests caught too). Until PR #59 (23 December) the main model skipped the review agents, mostly about $0.05 a run; since then
  all 8 sampled runs used them, Opus included, at $0.43 to $0.83.
- **Test:** throwaway PR #71, a "tidy-up" with three mistakes that all 238 tests miss: `ITodoService` as a singleton (live tabs stop), the add form keeps the due date, the
  tag retry never gives up. A first version of the third was caught by a test and replaced.
- **Result:** the GitHub review found **3 of 3**, one inline comment each, right cause and fix, nothing invented (92 s, $0.79). Our own `sdlc:code-reviewer`, asked neutrally,
  also 3 of 3 (28 s). Closed without merging.
- **Limits:** one run, three mistakes in a small diff. Both reviewers found the same ones, so this doesn't show that the second adds anything over the first.
- The `claude-review` check is green even when it finds bugs. What holds the merge is the ruleset: every review comment has to be resolved.

## The end of the project, changed (Martin, 2026-12-24)

- Before the completeness check started, Martin changed what comes out at the end: the plugin 1.0 in its own repo, for external people, and a blog post about the
  process instead of a course guide. Fix as much as possible, more trials if needed, but no endless loop. All of it, with steps and open decisions, is in
  `docs/SDLC-PRACTICE-PLAN.md`, "The road to the end". It also answers who 1.0 is for: external people, not only him.
