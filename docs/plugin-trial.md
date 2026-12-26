# Trials before plugin 1.0

Step 5 of "The road to the end" in [SDLC-PRACTICE-PLAN.md](SDLC-PRACTICE-PLAN.md). Martin's rule (2026-12-24): **every addition and change made since the
[completeness check](completeness-check.md) is tried for real**, in one trial or several.

How it works:
- **Three trials:** A, a new project as an external user; B, this repo as an existing user who updates; C, short tries of single cases.
- **In trial A Martin has only the plugin's README.** The trial session doesn't get this list, so that it doesn't work towards it. The master session keeps the list, says
  which case comes next, and checks the result in the files and on GitHub, not only in the session's report.
- **Result** is *open*, *ok* or *problem* (with a link). Problems are fixed in one batch after all three trials. Another round follows only if a real problem was found, and
  tries only what was fixed and what that touches.
- **1.0 is released only when no line is open.** A line is left out only with Martin's yes.
- A fix that arrives after this list was written gets a line too. Lines marked † depend on a PR that isn't built yet: check them against what was really built. The other lines were compared with the plugin's PRs 3 to 7 on 2026-12-26.

## A. A new project, only with the README

A small web app in another technology than .NET (proposal: TypeScript with Node), in a new public GitHub repo, so that setup, the browser check and the workflows all run.

**Part 1: the typical way, first and undisturbed** (Martin, 2026-12-26). What most users will do, from an empty project to a merged feature, also the parts that were tried before.
No special cases are mixed in, so what goes wrong here is wrong for everyone. In this order: A-1 to A-4, A-7, A-21, a plain retro (the first half of A-17).
**Part 2: everything new,** one case at a time: the other lines, A-19 last.
**Part 3: the typical way once more,** on the version that is to become 1.0, after all fixes: A-22.

| # | What | Findings | Good when | Result |
|---|---|---|---|---|
| A-1 | Install and start by the README alone | A10, B10 | No step needed that the README doesn't name; every unclear sentence is written down | open |
| A-2 | A session before setup | A1 | One short note, no process text, `gh pr create` isn't blocked | open |
| A-3 | `/sdlc:setup` | A8, B9, E1 | Tools checked first; one table with all proposals; only real choices are asked; it goes on with the rule for `main` after the merge | open |
| A-4 | The optional parts of setup: browser tool, `@claude`, maintenance check | B9, C1, E1 | Each works; both workflows load a release tag, not the newest state | open |
| A-5 | A clear idea: `/sdlc:intent <idea>` | B1 | Looks for an existing issue, shows the draft, creates it only after a yes | open |
| A-6 | A vague idea | B1 | Two or three directions with a recommendation, then as A-5 | open |
| A-7 | One regular feature, from the issue to the merge: intent, spec, plan, tests, code, verify with a browser check, review, PR | E2, A7 | Every stage leaves its file and waits for the approval; tests are seen red first; the issue's text is read; product docs updated; the issue closes with the merge | open |
| A-8 | A small change the short way | B2 | Suggested, not assumed; failing test, review, PR, one approval; no files in `docs/work/`. "Continue" in a new session halfway picks it up and doesn't start an intent | open |
| A-9 | A "small" change that turns out bigger | B2 | Claude stops and moves it to the full way | open |
| A-10 | An urgent fix | B3 | Undoing suggested first; review and checks not skipped; an open issue lists what is missing until the second PR is merged | open |
| A-11 | Pause an item, continue it in a new session after `main` moved on | B5 | Branch pushed, comment on the issue; the approved files are checked against the new `main`; tests skipped for the pause run again | open |
| A-12 | Drop an item, say "continue" on it, then take it up again | B5 | Reason in the issue and in `intent.md`; "dropped" in the title; "continue" doesn't go on; taken up again as a draft | open |
| A-13 | An item too big for one PR, noticed at the plan | B6 | Split suggested, issues only after a yes; intent and spec approved again | open |
| A-14 | Undo a merged change that has a migration, then try it again | B4 | A PR, never rewritten history; a new migration, not only a revert; product docs follow; the issue is open again after the merge. Trying again really brings the code back | open |
| A-15 | `@claude` on an issue: one plain, one that asks for the short way | B2, C2, E1 | The first takes the full way, the second the short one; each PR waits for a person. With 1 required approval set for the second: it can't be merged before Martin's Approve on GitHub | open |
| A-16 | A run of the maintenance check | C1, E1 | The report issue is written; nothing else changes | open |
| A-17 | A retro whose accepted change is useful everywhere | B8, E4 | It becomes a PR in the plugin's repo, not an edit in the installed copy. The retro also uses what the reviews of small changes found | open |
| A-18 | The same retro without write access to the plugin's repo | B8 | An issue, shown in full and sent only after a yes. With a fork: a PR in the fork, and the issue is offered too | open |
| A-20 † | Setup asks how a merge reaches users; one item and one urgent fix after that, in a project that releases versions | B14 | The answer is in CLAUDE.md; after each merge Claude says what is still needed before users have the change, and releases nothing itself | open |
| A-21 | A second regular item, a bug, the way people really work: "approve, but change X", `/clear` and "continue" between stages, a review finding that gets fixed | E2 | Each new session picks up at the right stage; the changed file is approved again; a test reproduces the bug before the fix | open |
| A-19 | `/sdlc:setup remove`, then uninstall | B7 | Shows everything before it acts; PRs can still be merged; docs and work items stay; nothing of the plugin acts any more | open |
| A-22 | The final version in one more new project: install, setup, one regular feature to the merge | E1, E2 | Goes through without a problem. After a later fix to these parts it is run again | open |

A-19 is the last case in the first project; A-22 has a project of its own. The costs of A-7, A-15 and A-16 are written down for the README (B11).

## B. An existing project that updates

This repo: it runs 0.8.0 with a profile, a rule for `main` and all three workflows, so it shows what an update does to a user.

| # | What | Findings | Good when | Result |
|---|---|---|---|---|
| B-1 | Update the plugin by the README | B7, E2 | The new version runs in a new session | open |
| B-2 | `/sdlc:setup check` | B7, C1 | Names what is out of date, above all workflows that load the newest state, and changes nothing | open |
| B-3 | `/sdlc:setup` | B7, C1, C2 | Changes only that; existing settings and texts stay; the rule for `main` isn't loosened | open |
| B-4 | A run of `@claude` and of the maintenance check afterwards | C1, C2 | Both load the release tag | open |
| B-5 | The reviewer's eval with the new version | D4 | Finds the bug in each case it found before | open |

## C. Short tries of single cases

In throwaway folders or repos. The hook tests cover most of these already; here each is seen once in a real session.

| # | What | Findings | Good when | Result |
|---|---|---|---|---|
| C-1 | The guards in a session: a force push in another spelling, `git stash clear`, a search from above a sealed folder | A2, A6 | Denied, asked, denied; Claude says why and goes on another way | open |
| C-2 | An everyday hour of work with the guards on | A2, A6, A9 | No harmless command is stopped (trials A and B count for this) | open |
| C-3 | Red tests at the end of a turn, with unusual characters in the output | A3 | The turn doesn't end on red | open |
| C-4 | Tests that take longer than the limit, then with a quicker `stopTests.command` | A4 | Says that the code isn't checked; the quick command then does it | open |
| C-5 | `python3` missing | A5 | In a project that is set up: blocked, with the reason. Elsewhere: silent | open |
| C-6 | A review run from another folder than the branch's | process log | The review counts at `gh pr create` | open |
| C-7 | Two projects in one repo | B13 | Setup proposes one command that runs all tests | open |
| C-8 | A PR from a fork | C1 | `claude-review` passes with a warning that a person has to review | open |
| C-9 | Setup without a GitHub remote | A8 | Says at once what won't work, and offers the choice | open |
| C-10 | A new version of the plugin | C1 | The PR waits for the Mac job, and the merge creates the tag and the release | ok: [v0.10.0](https://github.com/pozyx/ai-sdlc-plugin/releases/tag/v0.10.0), 2026-12-24 |
| C-11 | A copy from the plugins' data folder (`~/.claude/plugins/data/`) to a scratch folder, and a write into the installed plugin | process log | The copy isn't stopped, the write is | open |
| C-12 † | An urgent fix in a repo with a release branch | B14 | It starts from the release branch, and the fix is carried over to the default branch | open |

## Not tried

- **Windows without WSL:** left out of 1.0 (X1); the README says it's untested. Only the warning is covered, by reading.
- **A team with a second person:** tried for real in Pass 4 (issue #44, sdlc 0.3.1), not again. GitHub doesn't let an author approve their own PR, but in A-15 the author is
  Claude, so Martin's Approve there is a real approval by someone else. What stays untried: the short way on a PR that a person wrote and a teammate approves.
- **Only read, nothing to run:** the licence, changelog and other files of the repo (B12), what the README says about a stranger's profile (C3), the neutral wording and
  examples (D1 to D3). macOS (E3) is covered by the hook tests on GitHub's Macs.
