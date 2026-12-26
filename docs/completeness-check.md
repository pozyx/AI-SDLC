# Completeness check of the sdlc plugin (2026-12-24)

Step 2 of "The road to the end" in [SDLC-PRACTICE-PLAN.md](SDLC-PRACTICE-PLAN.md), on sdlc 0.7.0. Nothing was changed. **Decided** (Martin,
2026-12-24): everything in A to D is fixed, E is tried, X is left out.

"Proof" says how it's known: **tried** (run here, in throwaway folders), **read** (in the plugin's files), **docs** (Claude Code's docs, partly through a
summary), **others** (what public workflows offer). 

## A. Mistakes

| # | Finding | Proof | Suggestion |
|---|---|---|---|
| A1 | **The plugin acts in projects that don't use it.** Installed for all projects (the default), it blocks every `gh pr create` and adds its instructions in each repo, also without a profile | tried, docs | Without a profile: no process text and no review gate, only one line pointing to `/sdlc:setup`. README: install per project |
| A2 | **The guard lets dangerous commands through in ordinary spellings:** `git -C <dir> push --force`, `git -c … push -f`, `git -C <dir> reset --hard`, `/bin/rm -rf`, `if …; then rm -rf …`, `git clean --force`, `push --mirror`. The README says "in any spelling or chain" | tried | Fix these, add tests, correct the sentence |
| A3 | **Red tests can end a turn when their output isn't UTF-8:** the Stop hook crashes. It also crashes in a folder without git | tried | Read the output tolerantly; without git say so |
| A4 | **Tests that take over 5 minutes aren't enforced:** the hook is stopped by its own limit, and the turn ends without a word | read, docs | A quick test command of its own for the Stop hook, the full one in verify; a clear message at the limit |
| A5 | **Without `python3`, or when a guard runs out of time, the guards are silently off,** although the README says they fail closed | tried (exit 127), docs | Use Claude Code's `onFailure: "block"` where it fits, and have setup check for it |
| A6 | **Sealed paths can be found by a search from above:** `grep -r x data` or the Grep tool on the parent folder isn't stopped by the hooks. Setup says every tool is blocked. The deny rules that setup writes may cover the Grep tool, not shell commands | tried (hooks only) | Deny a search that would run into a sealed path, and say plainly what stays possible |
| A7 | **Three skills read an issue without its text** (`gh issue view --comments` prints only the comments) | tried (process log) | `--json title,body,comments` |
| A8 | **Without a GitHub remote the work-item skills can't work:** the branch search fails and the intent needs an issue. The README asks for GitHub only "for the PR stages" | tried | Correct the README: GitHub is required. Setup says so at once |
| A9 | **In a repo with the plugin at its root, the guard asks about any write to a path with "bin" in it,** and 8 hook tests fail | tried | Keep the plugin in a subfolder of its new repo, and fix the match anyway |
| A10 | The README and setup say teammates are "offered" the plugin through the committed settings; the docs say each one installs it once per clone | docs; tried in step 3: on a fresh clone `claude plugin install` fails until the marketplace is added by hand | Correct it: two commands per clone, `marketplace add` and `install` |

## B. Missing for other people

| # | Finding | Proof | Suggestion |
|---|---|---|---|
| B1 | **No way to start from an idea:** without an issue number the intent stops and asks for one | read, others (5 of 6) | `/sdlc:intent <idea>` drafts the issue, creates it after a yes, and goes on. A vague idea: first a few directions to choose from |
| B2 | **No short way for small changes:** a typo has the same stages as a feature, and nothing says when to skip them | read, others | A small lane with clear limits: issue, test, fix, review, PR, one approval. Bugs with an obvious cause fit too |
| B3 | **No rule for an urgent fix** | read | The small lane, plus what may be done afterwards |
| B4 | **Nothing on undoing a merged change** | read | A short rule: revert by PR, what happens to the item's files and product docs |
| B5 | **Nothing on dropping or pausing an item** | read | A status "dropped", with the reason; what happens to branch, PR and issue |
| B6 | **Nothing on an item too big for one PR** | read, others | Intent and plan notice it and suggest a split into issues, in order |
| B7 | **Updating and removing the plugin aren't described.** After removal, settings, workflows and the status line stay behind | read | README sections, and `/sdlc:setup remove` that lists what to take out |
| B8 | **Changing the plugin to one's own needs isn't described,** and the retro can't write to a plugin source outside the project | read, others | The two paths agreed in step 1, plus how a project's own rules add to the plugin's |
| B9 | **The browser check doesn't say what to install.** The README says only "browser tools" | read | Setup asks if it's a web app, then offers Chrome's tool; everything else works without |
| B10 | **The README is a reference, not an introduction:** no quick start, no walk through one item, no diagram, no versions needed, no costs, no list of what the plugin runs and contacts, no troubleshooting, nothing on working in parallel or on what is supported (Linux, macOS, WSL; GitHub only) | read | An extensive README on the front page of the plugin's repo (Martin, 2026-12-24): what it's for, requirements, install, quick start, one item from start to finish with a diagram, every command, settings with examples, solo and team, `@claude`, costs, what it runs and contacts, updating, removing, adapting, troubleshooting. Only long reference details go on pages of their own. The README that's there since step 3 is a placeholder |
| B11 | **What it costs isn't said.** Known from here: review on GitHub $0.43 to $0.83 a push, an unattended item about $1.60, the maintenance check about $0.20 to $0.80 | notes | Give these as examples, and say what can be switched off |
| B12 | No licence, icon, changelog, notes for contributors or issue template | tried (`claude plugin validate`) | Add them in the new repo |
| B13 | A repo with several projects has one profile and one test command | read | Say so as a limit, with what works (one command that runs all tests); try it once |
| B14 | **The process ends at the merge and doesn't know how a merge reaches users** (Martin, 2026-12-26). After an urgent fix users may still have the bug, and with release branches the fix has to start from another branch than `main` | read | Small, before the trials: setup asks how a merge reaches users and writes the answer into the project's CLAUDE.md; after a merge Claude says what is still needed; urgent fixes follow the answer (starting branch, carrying the fix over to the default branch); the README says that releasing and deploying stay with the project's own tools |

## C. Safety

| # | Finding | Proof | Suggestion |
|---|---|---|---|
| C1 | **The workflows load the newest state of the plugin with a token that can write to the repo.** A mistake pushed to the plugin's repo would run in everyone's project at once | read | Releases with tags; setup pins the workflows to a release |
| C2 | The `@claude` workflow may run any `git branch` command, deleting included | read | Allow only what it needs |
| C3 | The profile's commands run by themselves (tests, formatter), so a stranger's repo can bring its own | read | Say so in the README, as for any project with hooks |

## D. Personal or tied to this project

| # | Finding | Proof | Suggestion |
|---|---|---|---|
| D1 | Course references in about 15 places in hooks, skills and rules ("Pass 4b", PR numbers) | tried (search) | Keep the reason, drop the reference |
| D2 | The hook tests hold one "Martin", names from the to-do app, course references; one trigger test says "the last pass" | tried (search) | Neutral names |
| D3 | The README's profile example is this repo's .NET one | read | A neutral example, more stacks beside it |
| D4 | The reviewer's eval needs the to-do app's code | read | It stays in the playground and is linked from the plugin's repo |

## E. Never tried for real

To be covered by the trials in step 5, unless noted. The full list, with everything that was fixed since, is in [plugin-trial.md](plugin-trial.md).

| # | What | Suggestion |
|---|---|---|
| E1 | Setup in a new project **with GitHub**, the `@claude` and maintenance workflows included (only a small Python project without GitHub was tried) | Trial |
| E2 | A whole item in another technology, and an update from one version to the next | Trial |
| E3 | macOS. In containers: Python 3.9 and 3.11 fine (2 test cases fail there only because the copy wasn't in a git repo), 3.8 not; bash 3.2 without `timeout` fine | Run the hook tests on GitHub's Mac machines too; Python 3.9 as the stated minimum |
| E4 | A retro that sends a change to a plugin source elsewhere | Trial |

## Left out of 1.0 (all confirmed by Martin)

| # | What | Decision |
|---|---|---|
| X1 | **Windows without WSL** | **Dropped** (Martin, 2026-12-24). The README says what is supported: Linux, macOS, or Windows with WSL, with Python as a prerequisite. Without WSL it's untested: people may try it, but the guards watch only the Bash tool, not PowerShell. Setup warns, but doesn't stop |
| X2 | **Other trackers than GitHub** (Jira, Linear) | **Dropped** (Martin, 2026-12-24): the plugin is built on Claude and GitHub on purpose, and shouldn't become too general. The README says so |
| X3 | **A brainstorming command** | **Dropped** (Martin, 2026-12-24). B1 covers it: for a vague idea the intent first suggests a few directions |
| X4 | **One command that builds several items in parallel** | **Dropped** (Martin, 2026-12-24): the approvals are the limit, not the building. The README describes the two ways that exist: a session per worktree, and `@claude` on several small issues |
| X5 | **A release or deploy command** (`/sdlc:release`) | **Left out of 1.0** (Martin, 2026-12-26). Deploying differs in every project, needs powerful access, and good tools exist. B14 covers what the process itself has to know |

## Since the check (step 3, 2026-12-24)

- **Fixed already, before the new repo's first commit:** D1 and D2 (leftovers), the example of D3 (more stacks still to come), the licence of B12, A9's subfolder (the match in
  the guard is still to fix).
- **E3, macOS:** the hook tests run on GitHub's Mac machines with Python 3.9 and 3.13. One real difference found: `sdlc-pr-status` relied on `timeout`, which macOS
  doesn't have. Fixed in the new repo (`c870689`) and green on a Mac with Python 3.9. A Mac job can wait
  10 minutes or more, and GitHub cancels it after about 15, so ordinary PRs don't wait for Macs.
  A PR with a new version does (since 0.10.0), because its merge is the release.
- **A10 confirmed:** on a fresh clone, `claude plugin install` fails until the marketplace is added by hand.
- **New, to fix with the rest:** the open lines of `docs/process-log.md` (a review from another folder than the branch's isn't recorded; a false alarm on
  `~/.claude/plugins/data/`; how the skills read an issue, which is A7).

## Fine as it is

- **Agreed changes:** all 29 decisions from the four retros that were looked up are still in the plugin.
- **Large projects:** with 30,000 files the hooks add about 0.4 s to a shell command, 0.2 s in a tiny repo.
- **Always-on text:** about 6,500 of 10,000 characters.
- **Product docs, bugs with a control run, worktrees, team approvals:** covered, and at least as far as the others go.
- **Several stacks in setup:** .NET is one of six; none is favoured.
