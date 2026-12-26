# SDLC Practice Repo — Plan

> **What this is:** a self-contained brief for Claude Code. Drop it into an empty folder (WSL),
> start `claude`, and say: *"Read SDLC-PRACTICE-PLAN.md and start Pass 0."*
> Written 2026-12-01 by Martin's personal assistant, from Martin's brief. Keep this file in the repo
> as `docs/SDLC-PRACTICE-PLAN.md`. It is part of the learning material.

---

## 1. Purpose

Martin has finished four Anthropic Academy courses: **AI-native SDLC playbook**, **Claude Code in
Action**, **Introduction to subagents** and **Introduction to agent skills**. This repo is where he
practises all of it **end to end** on a small, deliberately boring product.

- **Main goal:** Martin learns the full AI-assisted lifecycle by doing it, and keeps the repo as a
  reference and a sandbox he can come back to.
- **Secondary goal** (changed by Martin, 2026-12-24): two results for other people. The `sdlc` plugin 1.0 in a repo of its own, and a
  blog post that teaches the process ("The road to the end" in §8). This replaces the course guide.
- **Also a goal** (added in Pass 3): practise **multi-user scenarios**, even though Martin works alone. Where a
  step would involve other people in a team (late review comments, a colleague merging first, events that wake a
  session), simulate it on purpose, not only what saves work solo.
- **Not a goal:** learning a tech stack or a product domain. The app is a to-do list on purpose.

## 2. How you (Claude) should run this

- **You are a tutor and pair, not an autopilot.** Martin drives the keyboard and makes the decisions.
  You explain, suggest, and do the parts he asks you to do. When a step exists to teach a feature,
  have *him* use the feature, for example typing the command himself.
- **One pass at a time, one step at a time.** Don't list the whole pass up front. Before each step,
  say in 2–3 sentences *what* the feature is and *why* it exists (the mechanism), then do it.
  Martin wants to understand how things work, not just get results.
- **Verify before you claim.** Claude Code, GitHub and plan features change often, and parts of this
  plan are written from memory. Before relying on any feature, command, flag or plan limit, check the
  current docs (the `claude-code-guide` agent or docs.claude.com) and say what you found, especially
  where it differs from this plan.
- **Ask when it's unclear.** Use short questions and don't guess.
- **Copilot / Codex notes:** at each new concept, add **one line** giving the GitHub Copilot and
  OpenAI Codex equivalent, if there is one. Mark it *(unverified)* if you didn't check. Collect
  them in `docs/guide/equivalents.md`. Don't go deeper than that. (Dropped with the course guide, 2026-12-24.)

## 3. Constraints

| Item | Value / implication |
|---|---|
| Machine | Martin's laptop, **WSL** (Ubuntu), Claude Code CLI |
| Anthropic | **Pro** plan. Usage windows are limited, so keep the app small and be deliberate with parallel sessions and subagents. Run `/usage` (or the current equivalent) at the start and end of each pass so Martin sees what things cost. |
| GitHub | **Free** account, **public** repo. On public repos, Actions minutes are free and branch protection / rulesets are available (verify). |
| Claude in GitHub | Claude GitHub App + `anthropics/claude-code-action`. With a Pro subscription it should authenticate through an OAuth token from `claude setup-token`, stored as a repo secret, with no API key (verify). |
| Anthropic managed "Code Review" | Probably Team/Enterprise only (verify). If it isn't available, build the review loop with the action instead, and write a short note in the guide on what the managed product would add or change. |
| Solo-repo gotcha | GitHub doesn't let a PR author approve their own PR, so "required approvals" can't be satisfied alone. Design the gates around that (§6) and explain the trade-off. |
| Scheduled tasks | Skip Claude's cloud scheduled tasks. Use a GitHub Actions `schedule:` (cron) workflow running Claude instead (Pass 5). |

## 4. The product: a to-do app

- **Stack:** C# / .NET (current LTS). **Blazor Web App** (server interactivity) as a single project,
  **EF Core + SQLite**, **xUnit** for tests (add bUnit for components only if it helps). Keep the
  code layered so logic can be tested without the UI (a `TodoService` behind an interface).
- **Prerequisite:** .NET SDK installed in WSL. Check it in Pass 0, and install it if needed.
- **v0 features** (built in Pass 0): add a task (title), list tasks, mark complete/incomplete, delete,
  show a "N remaining" counter. Basic tests and a README.
- **Planted bugs** (built into v0 on purpose; **do not tell Martin where they are**). Write each one
  as a GitHub issue describing only the *symptom*, the way a user would report it:
  - **B1:** the "remaining" counter is wrong after deleting a *completed* task.
  - **B2:** a title made only of whitespace is accepted and shows as a blank row.
  - **B3:** (introduced together with F1) a task due *today* shows as overdue. This is a date/time
    boundary bug. *(Pass 1: Martin caught it at the review gate before merge, and it was fixed there.)*
  - **B4:** (added in Pass 1, replaces B3's role in Pass 5) an honest-looking mistake, to test whether the
    Claude review flags it inline. Claude adds it to the answer key when planting it, without telling Martin where.
    Planned for the F4 PR; moved to Pass 5's evals (2026-12-13), so the Pass 4b plugin trial stays plain work.
- **Feature backlog** (also as GitHub issues, written as user stories):
  - **F1:** due dates, with overdue tasks highlighted.
  - **F2:** tags, plus filtering by tag.
  - **F3:** search by title.
  - **F4:** export tasks to CSV.
  - **F5 (spare):** priority, with sort by priority.
- Keep the bug locations in a sealed note, `docs/.answers/planted-bugs.md`. It is committed, but
  Martin shouldn't open it until Pass 6. Say so in the file header.

## 5. Artefacts for each piece of work (the SDLC loop)

Each piece of work lives in `docs/work/<issue#>-<slug>/`:

| Stage | File | Gate |
|---|---|---|
| Intent | `intent.md`: problem, who it's for, success criteria, out of scope | Martin approves |
| Design | `spec.md`: behaviour, edge cases, acceptance criteria (written to be testable) | Martin approves |
| Plan | `plan.md`: steps, files touched, test plan, risks. Made in **plan mode** | Martin approves |
| Build | code + tests on a branch, and the product docs it makes stale (`features.md`, `user-guide.md`). Docs since Pass 4 | `dotnet build && dotnet test` green |
| Verify | `verify.md`: build and tests, a table mapping each AC to its tests or browser steps, and a smoke test in a real browser, driven by Claude (one row per AC + obvious edge cases, screenshot), on a throwaway DB. Added in Pass 1; AC table and gate since Pass 4 | Martin approves |
| PR | PR linked to the issue | CI green |
| Review | `review.md`: findings from the AI review, what was fixed, what was waived and why | Martin approves merge |
| Close | issue closed; process ideas logged in `docs/process-log.md`, handled by `/retro` after one or more items (since Pass 4) | — |

**How a gate is given and recorded** (since Pass 2): Martin approves in chat with an explicit "approve"
(for the merge gate, "approve for merge"); Claude then writes the dated line, marked "(in chat)". Rule for
*where* a gate lives: where GitHub can record and enforce it, GitHub is the record (in a team: the reviewer's
PR Approve); where it can't, it's an explicit line in the file. Intent, spec, plan and verify come before any PR, and
a PR author can't approve their own PR, so here all gates are lines in the files, and the merge line must
reach the PR branch before the merge. Details: the sdlc plugin's `rules/work-items.md` (in the plugin since Pass 4b, now in
[its own repo](https://github.com/pozyx/ai-sdlc-plugin)).

Start with plain templates in `docs/templates/`. In Pass 4 they become skills. Doing it by hand first
and automating it second is part of the lesson.

## 6. Git, GitHub and CI setup (built in Pass 0, extended later)

- `main` is protected: changes only through PRs, required status checks (build + test), conversation
  resolution, no force push. Solo approval workaround: either make the Claude review job a required
  check plus Martin's explicit merge as the human gate, or allow an admin bypass and say so. Explain
  both options and let Martin choose.
- **CI workflow:** `dotnet build` + `dotnet test` on every PR.
- **Claude review workflow:** runs on PR open/update and posts review comments. Responds to
  `@claude` mentions in issues and PRs.
- **Later (Pass 5):** a nightly maintenance workflow (§8).

## 7. The learning journal (`docs/journal/`)

*(Ended with Pass 4: Martin dropped the interviews and pass summaries on 2026-12-24.)*

At the end of each pass, **interview Martin** with 3–5 short questions, asked one at a time: what
clicked, what confused him, what he'd do differently, what he'd tell a colleague. Then write
`docs/journal/pass-N.md`, combining:
1. **Facts you generate:** what was done, commands and features used, links to the PRs, cost/usage seen.
2. **Martin's answers**, quoted or lightly edited, clearly marked as his.
3. **Lessons fed back:** any change this caused to CLAUDE.md, a skill, a hook or an agent. Make that
   change in the same pass. This is "closing the loop".

Since Pass 4 (Martin, 2026-12-11): the journal is the **course** (learning, the meta level) and stays a manual step,
no skill. Improving the process is part of the **lifecycle** itself, so it's the `/retro` skill, which ships with the
plugin. At the end of a pass, run `/retro` first; its record is the source for "Lessons fed back".

## 8. The passes

Each pass is one full trip through the loop (§5). Each pass adds new techniques, so nothing is
learned all at once.

### Pass 0: Setup and baseline
- Create the repo with `gh`, make it public, and set up the .NET solution.
- Build the v0 app *with the planted bugs*, plus tests that pass (the bugs are in untested paths).
- **CLAUDE.md done properly:** start with `/init`, then trim it. Show the memory locations and when
  each is used: user (`~/.claude/CLAUDE.md`), project (`./CLAUDE.md`), local/personal, subdirectory
  CLAUDE.md files (loaded on demand), `@imports`, and path-scoped rules (`.claude/rules/`, verify).
  Practise **splitting**: keep the root file lean and move the details out.
- **Settings and permissions:** `.claude/settings.json` (shared) vs `settings.local.json`; the
  allow/deny lists; the permission modes (default, accept edits, plan, and the bypass mode with why
  it's dangerous).
- GitHub: create the issues (§4), branch protection (§6), the CI workflow, and install the Claude
  GitHub App (`/install-github-app` or manual setup) using the Pro OAuth token.
- Tag `v0` so the repo can be reset and the passes rerun.

### Pass 1: F1 (due dates), by the book
- The whole loop slowly: intent → spec → **plan mode** → build → PR → Claude review → `review.md` →
  merge. Martin signs off at every gate.
- Context hygiene: `/context`, `/compact` (with focus instructions) vs `/clear`, **rewind /
  checkpoints** (Esc-Esc). Deliberately rewind one bad turn.
- `@claude` in a PR comment, asking it to make a change.
- B3 is introduced here, on purpose (§4).

### Pass 2: B1 (counter bug), a bug-fix loop with guardrails
- Reproduce first: write a failing test, then fix it, then the test passes. The intent and spec are
  short for a bug, and the pass shows why.
- **Hooks as guardrails** (in `.claude/settings.json`):
  - `PreToolUse`: block edits to protected paths (`docs/.answers/`, `.github/workflows/` unless
    asked) and block dangerous shell commands.
  - `PostToolUse`: run `dotnet format` on edited `.cs` files.
  - `Stop`: run `dotnet test`, and refuse to stop while tests are failing. This is the verification
    loop.
  - Optional: `SessionStart`, to load the current branch and open issue as context.
  - Explain exit codes and blocking vs. feedback, and test each hook by triggering it on purpose.
- **Verification:** the agent proves its own work (tests, running the app, checking acceptance
  criteria from `spec.md`). Martin supervises: what he checks himself and what he trusts.
- **A real review conversation** (added in Pass 1, where the review found nothing): at least one
  **inline thread** on the PR goes through the "conversation resolution" gate: reply or fix, resolve,
  and a row in `review.md` (resolve a thread only after its row is written). If the Claude review finds
  nothing, Martin leaves a line comment as the reviewer, so the mechanics are exercised anyway.

### Pass 3: F2 + F3 + B2 in parallel
- **Git worktrees**, one per item (`claude --worktree` or `git worktree`; verify the current
  mechanism), running as **parallel sessions**. Watch usage on Pro.
- **Subagents:** use the built-ins (Explore, Plan), then create custom ones in `.claude/agents/`:
  - `codebase-explorer`: read-only tools, cheap model.
  - `test-writer`: writes tests from `spec.md` acceptance criteria.
  - `code-reviewer`: reviews a diff against CLAUDE.md and the spec, read-only.
  - Cover the configuration (name, description that triggers it, tools, model), context isolation,
    when *not* to use a subagent, and how to check that each one is invoked when expected.
- Merge the three PRs. At least one merge conflict is expected, and Martin resolves it with Claude.
- *For a rerun* (Martin, Pass 3 journal): split this into **3a** (subagents) and **3b** (worktrees, parallel
  sessions, merge conflict). Together they made one very long lesson (two days).

### Pass 4: package the workflow (skills, then a plugin), proved on F4
Split in two (Martin, start of Pass 4): the Pass 3 interview said two big topics in one pass made it too long.

**Pass 4a: skills and the review gate**
- **Skills** (`.claude/skills/<name>/SKILL.md`): turn the templates into `/intent`, `/spec`, `/plan-work`,
  `/review-work`, plus a `verify` skill (build + test + check acceptance criteria) and a `/retro` skill
  (process doctor: what got in the way, what to change or remove, memory triage). Not a `journal` skill: the
  journal is the course, not the lifecycle (§7).
- Cover the frontmatter (`name`, `description`, `allowed-tools`, `model`, turning off model
  invocation), progressive disclosure (supporting files and scripts), and invoking a skill by name vs.
  Claude picking it up automatically. (Testing the descriptions moved to 4b, see "Trigger tests".)
- One short comparison: skill vs subagent vs hook vs CLAUDE.md vs slash command, and when to use
  which.
- **Review-before-PR gate** (from Pass 3): a hook can't call a subagent, only force Claude to. Build the gate
  (`SubagentStop` on `code-reviewer` records the reviewed commit; `PreToolUse` on `gh pr create` denies until it
  matches HEAD) and compare it with a `/open-pr` skill.
- **Experiment: auto memory as an inbox.** Turn auto memory on for this pass only, then triage the
  memories: promote (CLAUDE.md, a rule or a skill), keep, or delete. Write up whether it was worth the effort.
  (Auto memory is off from Pass 0 to Pass 3, so all instructions are tracked.)
  Auto memory goes on at the start of 4a, so it has time to collect. The triage is part of `/retro`, not a
  `/triage-memory` skill of its own; its main run is at the end of 4b.
  **Decided** (Martin, 2026-12-23): it was worth it and stays on. Write-up: `docs/journal/pass-4.md`.
- **Living product docs** (Martin, Pass 4): the specs describe *changes*, so nothing says what the app does *now*,
  and the README has already drifted. Three audiences, three documents, scaled to the project (one page each here; a
  hierarchy of pages for a complex app):
  - `README.md` + `CLAUDE.md`, for developers and Claude: how to run, test and change it.
  - `docs/features.md`, for the team (product owner, tester, developer, `/spec`): the current behaviour, precise rules
    and limits per area, each linking to the issues that shaped it. The source of truth.
  - `docs/user-guide.md`, for people using the app: how to get things done, by task, plain words, screenshots, no
    edge-case rules or issue links. Written from `features.md`; changes only when what a user *does* changes.
  Not a doc work item per issue and not a skill to remember to run: part of the chain. First write `features.md` from
  the existing specs and check it against the code, then the user guide, then fix the README and link all three.
  After that `/plan-work` lists the docs a change touches, the build updates them on the same branch, and
  `code-reviewer` flags behaviour that changed without its docs (the review gate counts `docs/` as free, so the fix
  costs no new review). Maybe later: a whole-doc drift check, as part of `/retro`.

**Pass 4b: plugin, phase indicator, F4**
- **Visual phase indicator per session** (Martin, Pass 3): see at a glance whether a session is at intent, spec,
  plan, build, verify or review. Derive the phase from the work-item files (Status lines, which files exist, PR
  state), not from Claude's memory. Consider all options: session-title prefix, sidebar sections per phase, a
  `statusLine` script (terminal), a desktop-app mod (panel / band / status line). Natural part of the plugin.
- **Plugin:** bundle the skills, agents and hooks into a plugin (`.claude-plugin/plugin.json`), host
  it in a local marketplace in the repo, install it with `/plugin`, then prove it in the trial below.
  - **Reusable, without losing anything** (Martin, 2026-12-13): anyone can install it and get the full workflow.
    Everything general goes in the plugin; for anything specific, a general version goes in the plugin and only the
    specific part (read from the project profile `.claude/sdlc.json`) stays in the project. What a plugin can't do,
    `/sdlc:setup` does with the user. The project keeps only the app and the course. Layer sort and its review:
    `pass-4-notes.md`.
  - **Two layers** (Martin, 2026-12-11): the plugin is the **process** (any project); this app keeps only its
    **project** layer (stack, commands, data rules, test conventions) in its own CLAUDE.md and `.claude/rules/`. Sort
    every file into one of the two when building the plugin. Process-layer lines in CLAUDE.md ("Questions", "Process
    ideas") must reach the plugin too, like the gate rules.
  - **`/retro` updates the plugin:** process changes go to the plugin source with a version bump; if the source lives
    in another repo, `/retro` opens an issue or PR there. Docs check first: does an installed plugin run from a cache
    copy, so a source edit only takes effect after an update or reinstall?
  - Same docs check, open from 4a (retro 2026-12-11): do worktree sessions load skills from the main checkout; where does
    the plan-mode draft land in a worktree; why did SessionStart and Stop see different checkouts in one session?
- **Trigger tests** (moved from 4a, Martin 2026-12-11): test that each skill description triggers when it should and
  doesn't when it shouldn't, with `claude plugin eval` (`tool_used: Skill` graders, `max: 0` for the "should not"
  cases, 3 runs each). It only runs on a plugin, so it waits for the plugin; a homemade `claude -p` script now would be
  replaced a pass later. Start from the case list in `pass-4-notes.md`, and check that `/retro` never fires on its own (it has `disable-model-invocation`). Eval runs load only the
  plugin, not CLAUDE.md; with the subagent routing in the plugin's SessionStart instructions (layer sort), that part
  can now be tested too.
- **Plugin trial, no tutoring** (Martin, 2026-12-13): after the plugin is built and installed, one full pass with only
  the plugin, as plain work: F4 (#6) and #37, each from `/sdlc:intent` to merge, then `/sdlc:retro`. Tutor mode is off
  in those sessions (`tutor-mode.md`), and the course notes are written afterwards, not during the work. Something
  that blocks the work is fixed at once in its own plugin PR; anything else goes to the process log for the retro.
  Before it, `/sdlc:setup check` on this repo, and `/sdlc:setup` on a throwaway project with another stack, to show
  the plugin isn't tied to this app.
  - **Tutoring session on the side** (Martin, 2026-12-15): a separate, new session in tutor mode runs beside the trial
    sessions. Martin asks it questions, comments, or has it read a trial session ("have a look what happened"); it
    answers and suggests, and Martin decides what to do in the trial. It never acts in the trial, so the trial still
    tests the plugin alone. Its rules are in `tutor-mode.md`; it starts with "Tutoring session beside the plugin
    trial".
  - **Done for #6** (2026-12-20, PR #43); #37 was not reached. The retro after it (`docs/retros/2026-12-20.md`, PR #45)
    and team review support (PR #46, sdlc 0.3.0) changed the plugin.
- **Trial pass 2, as a team of two** (Martin, 2026-12-20): the same kind of trial, tutoring session on the side, to
  test everything since: the gate replies, the `✓` phase labels, the fixes from the retro, and the team flow, which
  only a second person can show (review requested → GitHub refuses the merge → approval → merge).
  - **Roles:** Martin is the author; a friend with their own GitHub account is the reviewer. They need write access
    (only those approvals count) and review on GitHub; they don't run Claude Code.
  - **Issue: #44** (Martin, 2026-12-21: "this is not about the complexity of the issue, but about the review flow").
  - **Steps, each in a new session** (decided 2026-12-21 in the first trial's tutoring session):
    0. The friend has accepted the collaborator invitation (write access counts only then). Martin invited them on
       2026-12-21; check it was accepted.
    1. **Setup**, an ordinary session, once this plan entry and sdlc 0.3.1 are merged. First `/sdlc:setup check`: it
       shows the live ruleset at 0 approvals (it is today). Then `/sdlc:setup`; answer required approvals **1** and
       reviewers **the friend's login**. Setup lists the collaborators: if the friend isn't there, the invitation isn't
       accepted yet (`gh api repos/<owner>/<repo>/invitations` lists pending ones), so stop. The profile and the ruleset
       copy go in one PR that still merges solo (it isn't a work item, so review-work's approval count doesn't apply,
       and no hook reads the profile's approvals). Setup stops there; once the PR is merged, run `/sdlc:setup` again: it
       tightens the live ruleset (1 approval, last-push approval). Before starting #44, `/sdlc:setup check` must show
       the ruleset at 1 approval, or #44 merges without the review round. From then on every PR into `main` needs the
       friend's approval: #44's is the only one they see if nothing else merges between setup and #44 (keep course notes
       on their branch until after the switch back).
    2. **Tutoring session**, started with "Tutoring session beside the plugin trial (pass 2)": reads this entry, stays
       read-only while the trial runs (`tutor-mode.md`).
    3. **Trial session**, started with "Plugin trial session: tutor mode off. /sdlc:intent 44": intent to merge.
  - **The review round, on purpose:** when review-work requests the review and stops, the friend opens the PR on
    GitHub, **Review changes → Request changes**, asking for the fix to explain itself in the code: why it's there
    (advisory GHSA-rqwp-67g9-2w53, from the issue) and when it can be removed. If the fix is a pin, e.g. "Please add a
    comment next to the reference saying why it's there and when it can go"; the friend words it for the fix they
    see. Martin says "continue": review-work sees the changes requested, fixes it as build work, updates `review.md`
    in the same push and re-requests. The friend approves; Martin says "continue", then "merge".
  - **To watch:** the `[approval]` phase while waiting; that nothing is pushed after the approval; how review-work
    counts the reviews (the `reviews` JSON is untested live); the fix after "Request changes" (re-request, same push);
    the new gate replies and `✓` labels.
  - **After it:** right after #44 merges, `/sdlc:setup` back to 0 approvals, unless Martin decides to stay in team
    mode. Going to 0, setup loosens the live ruleset first, before it opens its PR, and removes the two team keys
    from the profile, so the PR merges solo. Then, in the tutoring session, course notes and `/sdlc:retro`, merged
    solo.
  - **Done** (2026-12-22, PR #50; setup PRs #49 and #51). The review request was reworded: the build had already added
    the comment planned here. Next: the retro, its changes, then another trial, solo, to check them (Martin).
- **Trial pass 3, solo** (#37, PR #55): **done** 2026-12-23. The changes work live; what it found went into one closing PR.
  No further plugin trial: Pass 5 is next, then the plugin becomes 1.0 (Martin). Notes: `docs/journal/pass-4-notes.md`.

### Pass 5: closing the loop (maintenance and automation), with B4
- **Issue → PR by an agent:** use a real bug or a spare item (B4 is no longer in a Pass 4 PR). Mention `@claude` on that issue and let it open the PR. Martin
  reviews it as a gatekeeper rather than an author. Compare how that feels with Passes 1–3.
  Load the `sdlc` plugin in the `@claude` workflow (`plugins:` input, like `claude-code-review.yml`) so the agent
  follows the process rather than working without it (layer sort, 2026-12-13).
- **Multi-user events with Auto-fix** (from Pass 3): Martin, as another team member, leaves a late inline comment
  on a PR; Auto-fix (switched on by Martin; Claude can't from a WSL session) wakes the session, which answers and
  adds the `review.md` row.
- **`claude-review` on later commits:** done before Pass 5. It reviews every push (PR #54, #56; seen on PR #55) and has to
  start the plugin's review agents (closing PR, 2026-12-23). The first PR after that one shows it on GitHub: look at the
  models in the run's log.
- **Nightly maintenance workflow** (Actions cron + Claude in headless mode, `claude -p`): report
  outdated packages, TODOs and test gaps as an issue. This is a cheap stand-in for scheduled agents.
- **Retro:** a big `/sdlc:retro` over everything so far: the journal entries, the review comments and the
  retro records. Update CLAUDE.md, the skills and the hooks with what was learned.
- **Evals (light touch):** a small eval of *your own agent config*. Take 3–4 diffs with known
  problems (re-plant a bug on a throwaway branch; B4 is one of them, planted secretly) and check whether `code-reviewer` / the review
  workflow catches them. Record the hit rate and rerun it after changing the reviewer prompt. Show
  the idea of "continuous evals" without building infrastructure. The full evals course comes later
  in the API track.
- **Completeness check of the plugin** (Martin, retro 2026-12-24): is anything significant missing? Step 2 of "The road to the end" below. Scope
  (agreed with Martin, 2026-12-24; result: [completeness-check.md](completeness-check.md)):
  1. **Every file of the plugin, read in full:** mistakes, contradictions between files, anything personal, tied to one technology or to this course.
  2. **Every claim in the README:** what proves it (a test, an eval, a real run)? What was never tried?
  3. **Every promise we made:** this plan and all retro records. Is it there, did the fix hold, was what's missing left out on purpose?
  4. **Situations the process doesn't cover:** e.g. an urgent fix, undoing a merged change, dropping an item halfway, an item too big for one PR, work without an issue,
     a repo without GitHub.
  5. **Other people's surroundings:** macOS and Windows, missing `python3` or `gh`, a slow test suite, several projects in one repo, an existing project with its own rules, an update
     from an older version, removing the plugin again.
  6. **Safety and cost:** what the hooks, workflows and tokens can do in a stranger's repo, what a work item costs, what is always loaded into the context.
  7. **A look outside:** what comparable public workflows and plugins offer that this one doesn't.

  Reading and quick local tries only; the full run on GitHub as a new user is step 5. Nothing is changed during the check. It gives one list: what was found, how it was
  proven, and a suggestion (fix or drop) for each. Martin confirms every drop.
- **Order to the end:** the retro and the confirming run on #58 are done (2026-12-24). The rest is the next section.

### The road to the end (Martin, 2026-12-24)

This replaces the earlier end of the course (one PR with must-haves, `pass-5.md`, the guide). It holds what Martin wants and an order of steps.
Each step is discussed in detail when it starts. What is marked *proposal* is Claude's, not decided.

**The two results**
1. The **plugin 1.0** in its own public repo, which external people can install, use and change.
2. A **blog post** about the SDLC with Claude and GitHub, with the plugin as the example.

**What Martin wants from plugin 1.0**
- All the features we expected, no major bugs, no major omissions. What counts: functionality, completeness, correctness, usability.
- Stable and usable for external people, not only for him.
- Fix as much as possible; he isn't happy with waiving or deferring. But no endless loop of minor improvements either: something reasonable.
- More trials if they are needed, even if they take long. Quality comes first. What doesn't need a test doesn't get one.
- **Nothing personal** in it: no references to Martin.
- **Nothing from the course or the learning** in it either: no passes, no course notes, no tutoring. This is about the plugin only; this repo keeps its course material.
- **Nothing tied to one technology**, such as .NET: general and reusable. The most specific thing allowed is the browser check in verify: optional, suggested when the
  project is a web app, done with Chrome.
- A **full README** for the plugin and its repo: every command, and how to use it.

**What Martin wants from the repos**
- The plugin gets a **separate, self-contained repo**, not mixed with a to-do app and course notes. Its extensive README explains the plugin and how to use it.
- It must be possible to **keep developing the plugin** there, driven by retros from its real use in other projects. Two paths:
  - *Martin* uses it in a new project; what a retro there finds goes into the plugin's repo as a commit, so everyone gets it.
  - *Someone else* tweaks it with the retro to their own needs. That changes their copy, not Martin's plugin.
- What happens to the rest (to-do app, work items, journal) was open at first; decided since: it stays here, as the plugin's playground (decision 1 below).

**What Martin wants from the blog post**
- It explains the SDLC in general and **promotes the plugin** too: the post is the main place that explains the process, the plugin shows how it works (Martin, 2026-12-24).
  The README stays the reference for commands and settings, and the post links to it.
- It is **not** about his learning or how the plugin was built. It teaches the SDLC process, with the plugin as the demonstration.
- Useful without the plugin too: "one way to do it", not the only way. A reader can take the plugin and use or change it, or build their own from single skills,
  agents or hooks, without packaging them.
- Contents: a summary (what it is for, what each stage is good for); a **state diagram** of the stages; the whole process with its skills, agents and hooks; all
  the commands and how to use them; side notes ("for this I use this skill, this agent, because…") with the general lessons about the SDLC; a link to the plugin.
- Long, because there is a lot in it, but not overwhelming. Small details could go to notes under the article.
- Working title: "SDLC with Claude and GitHub".
- He has no blog yet, so where to publish it is the first question.

**When is it good enough** (agreed with Martin, 2026-12-24)
- **Fix as much as possible, small things too**, bundled with other changes. Functionality, completeness, correctness and usability are examples, not the whole
  list: Claude uses its own judgement on what else matters (e.g. security, cost, clear error messages) and on what everyone has missed.
- **Nothing is dropped without Martin's yes.** Claude lists what it would drop and why; he confirms. That includes turning a finding into an issue for later.
- **No endless loop:** the findings of a round are fixed together, in one batch. Another round follows only if the last one found a real problem, and it tries only
  what was fixed and what that touches. Small things alone are fixed, but don't start a new round.

**Steps** (agreed with Martin, 2026-12-24)

| # | Step | Done when |
|---|---|---|
| 1 | **Done.** **Decide the basics:** the definition above, the repos, how improvements flow back, name and licence | The decisions are written here |
| 2 | **Done.** **Completeness check** (scope in Pass 5 above, plus the wishes in this section) | One list of findings, agreed with Martin |
| 3 | **Done** (2026-12-24, PR #73). **Create the plugin's repo** with its own CI, hook tests, evals and marketplace file; this repo then installs the plugin from there, its own copy (`plugins/sdlc/` and the marketplace file) is **deleted**, and it is **renamed** to `ai-sdlc-playground` (GitHub redirects the old links; links in the README and docs are updated, and nothing new may take the old name) | Installed from GitHub, no second copy here, all tests green there, the old address leads here |
| 4 | **Fix the findings** there, in a session opened in that repo; it starts with `/sdlc:setup`, the first real run of setup in a new GitHub project: nothing personal or tied to a technology, the retro's two paths, the full README | Every finding is fixed, or dropped with Martin's yes. Five PRs (0.9.0 to 0.12.1), plus a sixth, small one before the trials: how a merge reaches users (B14 in [completeness-check.md](completeness-check.md)) |
| 5 | **Trials:** every addition and change since the completeness check is tried for real (Martin, 2026-12-24), by the list in [plugin-trial.md](plugin-trial.md): a new project in another technology as an external user, only with the README; this repo as a user who updates; short tries of single cases | No line of the list is open, and the rule above says stop |
| 6 | **Release 1.0** | A tagged release anyone can install |
| 7 | **Blog post** (Pass 6 below) | Published |

The repo comes before the fixes and the trial, so that what is tried is what people will install.

**Known already** (looked up 2026-12-24)
- *Distribution:* a public GitHub repo with a `marketplace.json` is enough; anyone can run `/plugin marketplace add <owner>/<repo>` and install. The repo can be
  marketplace and plugin at once. Updates reach users when `version` changes, and automatic updates are off by default for such marketplaces, so
  the README has to say how to update. Anthropic also has a directory to submit plugins to; by our README it refuses plugins with a `bin/` folder, ours has one.
- *Own version of the plugin:* a fork, or a local checkout loaded in place. Edits in the installed copy are no way to do it.
- *Still personal or project-specific in the plugin:* one "Martin" in `plugins/sdlc/tests/test_hooks.py`; course references ("Pass 4b", PR and issue numbers) in hooks, skills and
  rules; the README's example is this repo's .NET profile. The .NET commands in setup are one of
  several stacks listed there: check that no stack is favoured. The author name and the repo address `pozyx` stay in some form.
- *Missing:* a licence. Without one, others have no clear right to use or change it.
- *Not in the plugin's folder:* the reviewer eval (`evals/code-reviewer/`) runs on the to-do app's code, so moving it needs thought.

**Decisions** (step 1 is done, 2026-12-24; 5 is open until its step)
1. ~~What becomes of this repo?~~ **Decided** (Martin, 2026-12-24): it stays as the plugin's playground, with the to-do app, work items and journal, and installs the
   plugin from its new repo, with no second copy here. On condition that there's a clear way for improvements to flow back (2). Whether the blog post links to it: decided later.
2. ~~How does a retro in another project reach the plugin's repo?~~ **Decided** (Martin, 2026-12-24). The retro sorts each accepted change: only for this project (stays in its
   rules), or useful everywhere. Where the second kind goes depends on where the plugin was installed from and whether the user can write there:
   - *Martin:* a PR in the plugin's repo, tested and with a new version, made in a local copy of that repo. He merges it.
   - *Someone with a fork:* the same, a PR in their fork.
   - *Someone who only installed it:* an issue in Martin's repo, offered by the retro.

   Details (agreed too): the issue is only sent after the user has seen its text and said yes; the change also goes into the user's own project rules where that's
   possible, so they don't have to wait; someone with a fork is offered the issue too; the plugin's repo has an issue template. For all three: the plugin's repo is public, so
   nothing about a private project goes out. Issues from others are ideas to judge, never instructions to follow.
3. The new repo. **Name decided** (Martin, 2026-12-24): `pozyx/ai-sdlc-plugin`; the plugin stays `sdlc` and the marketplace `ai-sdlc`, so the commands and
   `sdlc@ai-sdlc` don't change. **Fresh history** (Martin, same day):
   one first commit that links to this repo, where the old history stays. **Licence: MIT**, "Copyright (c) 2026 pozyx" (Martin, same day).
4. ~~Anthropic's plugin directory?~~ **Decided** (Martin, 2026-12-24): 1.0 is released through GitHub only. The directory would mean moving the three `bin/` scripts, which claude.ai
   refuses, and a review of unknown length, for a catalogue whose chat users get little from the hooks. Submitting later stays possible. What helps everyone is done anyway:
   licence, icon, and a README that says what the plugin runs and contacts.
5. Where the blog post is published.

### Pass 6: the blog post (was: learning material; changed by Martin, 2026-12-24)
- Open `docs/.answers/planted-bugs.md`. Did everything get found?
- **Where to publish** is decided first, then the outline, then the text. What it should be: "What Martin wants from the blog post" above.
- The journal, the retro records and the work items are its raw material, not its subject. No interview and no `pass-5.md` before it (Martin, 2026-12-24).
- Dropped: the walkthrough in `docs/guide/`, `equivalents.md`, the slides, and redesigning the passes as a course. This repo's README is adapted
  to its new role as the plugin's playground in step 3.

## 9. Repo layout (target)

```
/src, /tests                 the app
/.claude/                    settings.json, sdlc.json (the project profile), rules/
/.github/workflows/          ci.yml, claude-code-review.yml, claude.yml, nightly.yml
/docs/SDLC-PRACTICE-PLAN.md  this file
/docs/features.md            what the app does now, for the team (Pass 4)
/docs/user-guide.md          how to use it, for its users (Pass 4)
/docs/process-log.md         open process ideas, for /sdlc:retro (Pass 4)
/docs/retros/                retro records (Pass 4)
/docs/work/<issue>-<slug>/   artefacts per work item
/docs/journal/               pass-N.md
/docs/.answers/              sealed planted-bug list
CLAUDE.md, README.md
```

## 10. Out of scope / later
- Claude cloud scheduled tasks (replaced by the Actions cron).
- MCP servers in depth: MCP is a later course in the API track. Using `gh` is enough here; mention
  where an MCP server would fit.
- The Agent SDK: also part of the API track.
