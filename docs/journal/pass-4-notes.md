# Pass 4: raw notes (input for pass-4.md)

## Carried over from the end of Pass 3 (2026-12-07)

- **Fix the CI-watch rule** in `.claude/rules/work-items.md`. Its first real use (PR #26) failed: started right
  after a push, `gh pr checks --watch` exited at once with "no checks reported" (GitHub hadn't registered the new
  head's checks yet). Working form: inside the timeout, first wait until `gh pr checks <n>` lists checks, then
  `--watch`. The second try woke the session once, both green; merged with `--match-head-commit`.
- Open decisions from pass-3.md: strict status checks on `main`; Chrome DevTools MCP `--isolated`; a new issue for
  the due date kept after a refused add; "Progress MCP" share of always-on context.
- Pass 4 plan additions: review-before-PR gate (hook + skill comparison); visual phase indicator per session (all
  options: title prefix, sidebar sections, statusLine, desktop mod).
- Start Pass 4 in a **fresh session** (resuming this long one costs a full re-cache).

## Usage baseline (start of Pass 4, 2026-12-09)

- 5-hour limit 4% (resets 20:10), weekly 14% (resets Mon 16:00). Pass 3's parallel part ended at weekly 10%.
- This session so far: $0.35, Opus 100%, cache hit 90%; cache read 272.2K, cache write 30.5K, output 2.7K.

## Found at the start

- The SessionStart hook reported "Branch: main; 1 uncommitted change(s)" in a session running in a clean worktree on
  `claude/pass-4-3cf7f8`: it prefers `CLAUDE_PROJECT_DIR` (apparently the main checkout here) over the event's `cwd`. To fix.
- These notes were untracked in the main checkout, so the worktree didn't have them; copied here.
- Decision (Martin, 2026-12-09): split Pass 4 into **4a** (skills, review-before-PR gate, auto memory on) and **4b**
  (plugin, phase indicator, F4 using only the plugin). Plan §8 updated.

## Docs check: skills and auto memory (2026-12-09)

By `claude-code-guide` (code.claude.com/docs: skills, memory, hooks). Settings reference and full worktrees page not read.
- **Slash commands merged into skills**: `.claude/commands/*.md` still works, skills are recommended. So the plan's
  comparison "skill vs slash command" is now "one mechanism, two ways to invoke it".
- **`allowed-tools` grants, it doesn't restrict**: listed tools run without a prompt while the skill is active.
  Restricting is `disallowed-tools`. (For a subagent, `tools` does restrict: easy to mix up.)
- Who may invoke: `disable-model-invocation: true` = only the user (description also stays out of context);
  `user-invocable: false` = only Claude. Default: both.
- More fields than the plan lists: `when_to_use`, `argument-hint`, `arguments`, `effort`, `context: fork` + `agent`
  (run in a subagent), `paths`, `hooks`.
- Loading: descriptions every session (cut at 1,536 characters); body on invocation, then it stays in the
  conversation; supporting files only when needed. Keep SKILL.md under 500 lines. After compaction: first 5,000 tokens
  of each recent skill, 25,000 in total.
- Skill edits load live; `/reload-skills` if a new one doesn't show up. A `.claude/skills` created after the session
  started: not documented, we'll see. A worktree without `.claude/skills` uses the main checkout's.
- A project skill replaces a built-in command or bundled skill of the same name (a few names are reserved).
- Auto memory: `autoMemoryEnabled`; stored outside the repo in `~/.claude/projects/<project>/memory/`, shared by all
  worktrees of the repo. The first 200 lines / 25 KB of `MEMORY.md` load at session start.
- Hook bug explained: `CLAUDE_PROJECT_DIR` = where the session started, `cwd` = where Claude works. Use the first to
  find the script, the second to look at the work. The desktop app's worktree case isn't documented.
- The subagent claimed `/verify` already exists as a project skill here. Wrong: the repo has no `.claude/skills`.

## Auto memory on (2026-12-09)

- Martin asked what it's for, given that we keep notes anyway. Answer: notes are what we choose to record; auto memory
  is what Claude saves by itself. The experiment: does it catch anything the notes and rules miss? Sorted in 4b.
- `autoMemoryEnabled: true` in this branch's `.claude/settings.json`. Not yet confirmed that it takes effect: the
  session may use the main checkout's settings (still `false`) until this is merged. Check in a new session.
- Auto mode blocked Claude's first try: one command that changed the setting *and* listed `~/.claude/projects`. The
  setting alone, through the Edit tool, went through.

## First skill: /intent (2026-12-09)

- `.claude/skills/intent/`: `SKILL.md` (the steps) + `template.md` (moved from `docs/templates/`, so the skill is
  self-contained for the plugin; the `Issue:` line that past intents already had is now in it).
- Martin's choice: both he and Claude can start it. Skills with consequences (opening a PR) may get a different answer.
- The approval rules stay in `.claude/rules/work-items.md`; the skill points there. Open for 4b: the plugin needs
  those rules too, so they must be bundled somehow.
- Trial on #7 (priority, the spare item); #6 (CSV export) is kept for the plugin in 4b.
- To fix with the SessionStart hook: `protect_paths.py` also resolves paths against `CLAUDE_PROJECT_DIR`. If that is the
  main checkout, a file in a worktree becomes `.claude/worktrees/<name>/...` and matches none of its rules, so the
  guard for file edits wouldn't apply there. From reading the code, not tested. The Bash guard does work here: it
  blocked a command of Claude's that only named a protected path.

## Agreed: clean-up step after the /intent trial (2026-12-09)

1. Fix `session_context.py` and `protect_paths.py` for worktrees, with a test for each.
2. Martin's idea: the instructions shouldn't name him; they should work for whoever uses them (and the plugin needs
   that anyway). Files that name him: CLAUDE.md, `docs/claude/tutor-mode.md`, `rules/work-items.md`, both
   `code-reviewer` and `test-writer` agents, three hooks, the `/intent` skill, the spec / plan / review templates.
   Proposal: "the user", or the role where it matters ("approver"); approval lines get the approver's name from
   `git config user.name`. The plan, journal and finished work items keep the name: they're a record of what happened.
- VS Code question: with the main folder open, a worktree's changes don't show, because it's a separate working folder
  (and `.claude/worktrees/` is git-ignored). Open the worktree folder, or turn on `git.detectWorktrees`.
- First try of `/intent 7`: **not available in the session**, neither typed by Martin nor through Claude's Skill tool
  ("Unknown skill"). The file is in the right place and its frontmatter parses. Likely cause: `.claude/skills` didn't
  exist when the session started, so it isn't watched (the case the docs don't cover). Next: `/reload-skills`.
- `/reload-skills` didn't help: "19 skills available (none added or removed)". A **fresh** headless session started in the
  same worktree (terminal CLI 2.1.336, Haiku, $0.005) does list `intent`, so the skill is fine and the problem is this
  running session (app, 2.1.335). Probable cause, not proven: the worktree had no `.claude/skills` at start, so the
  session fell back to the main checkout's skills and stayed there. Lesson: after adding a repo's *first* skill in
  a worktree, start a new session. The trial moves to a terminal session in this worktree.

## Clean-up done (2026-12-09)

- Martin stopped the workaround of opening a second session *inside* this worktree to try `/intent`: "It just confuses
  me." Right: one session, one worktree, one branch, one PR. A skill reaches other sessions by being merged, like code.
  So the clean-up comes first, then PR and merge, then `/intent 7` in a normal new session.
- **The edit guard really didn't work for worktrees** when `CLAUDE_PROJECT_DIR` is the main checkout: new tests fail on the
  old `protect_paths.py` (3) and `session_context.py` (2), and pass now. New `hooks/worktree.py` finds the checkout from
  the event's `cwd` or the edited file; `stop_tests.py` and `format_cs.py` use it too.
- Unclear: in this session the Stop hook did use the worktree (its stamp file is there) while SessionStart reported `main`.
  So what the app passes may differ per event. Check the SessionStart line in the next worktree session.
- Martin's name is gone from CLAUDE.md, tutor mode, rules, agents, hooks, templates and the skill. Approval lines use
  `<approver>`, the first name from `git config user.name`.
- CI-watch rule fixed (carried over from Pass 3): wait until checks are listed, then `--watch`.

## code-reviewer on the 4a branch (2026-12-09, 53K tokens, 95 s)

No new holes; 8 findings on 7b4bd4c.
- Fixed: (1) `protect_paths.py` let the edit through if it crashed: now denies. (2) Its git calls could outlast the hook's
  timeout: it no longer uses git, it matches the end of the path, so `worktree.py` now serves the other three hooks.
  (3) A test that couldn't fail (both test repos were on `main`). (4) `<approver>` could have become a bot's name in a
  GitHub Action. (7) The work-item rules now also load for `.claude/skills/**`.
- Waived: (5) the CI-watch command may ask for permission and polls up to 15 minutes if no check ever appears: that's
  what the timeout is for. (6) `Status:` line differs from the spec / plan templates until those become skills.
  (8) Relative paths resolve from the checkout root in `format_cs`: edit tools send absolute paths.
- The fixes were tested but not reviewed again by the agent; `claude-review` sees them on the PR.
- Lesson: Claude's first fix added machinery (ask git which checkout); the review led to a simpler one that needs none.

## PR #27: first part of 4a (2026-12-09)

- Checks green on 2b1ef95: build-and-test 41 s, claude-review 1 m 13 s, "No issues found" (it also saw the fixes made
  after the `code-reviewer` findings). The corrected CI-watch command worked on its first real use: one wake-up.
- No work item, so no `review.md`; the merge gate is recorded here.

Approved for merge by Martin on 2026-12-09 (in chat)

## After the merge: skill, hook and memory checks (2026-12-09)

- **Why `/intent` was missing in the first Pass 4 session, likely answer:** right after the local `main` checkout was
  updated, the skill appeared in that still-running session, without a restart. This fits the earlier guess that the
  session read its skills from the main checkout, not from its worktree. Seen once, not confirmed by the docs.
- Merging on GitHub doesn't update the local `main` checkout. It was 4 commits behind, so it had to be pulled first.
- New worktree session (branch `claude/session-start-message-branch-08a4f6`): `/intent` is listed from the start, and the
  SessionStart line shows the worktree's branch, not `main`. The hook fix works here.
- Auto memory is on there: the session's instructions include the memory folder, which belongs to the main repo path
  rather than the worktree. Nothing saved yet by that session.
- `/intent 7` ran in that session: two questions, one draft, approved without changes. The skill's base directory was the
  **main checkout's** `.claude/skills/intent`, although the worktree has its own copy. This supports the explanation
  above. So edits to a skill on a worktree branch may not take effect there until merged and pulled to local `main`.

## Second skill: /spec (2026-12-09)

- Martin's first feedback on `/intent`: nothing to change. So `/spec` has the same shape: check the gate before it, ask
  what's unclear, draft, ask for approval, stop.
- Then, after seeing `/spec`, Martin removed the cap of three questions from both: it nudges the user to accept everything
  that wasn't asked, even when something critical is left. Now: ask wherever a wrong guess would matter, in rounds if
  there are many; decide details with an obvious default and list them at approval (`/intent` didn't require that list).
- `.claude/skills/spec/`: `SKILL.md` + `template.md` (moved from `docs/templates/`). New compared with the template:
  it stops without an approved intent, checks today's behaviour before writing "as today", covers every success
  criterion with an AC, and keeps AC numbers stable. The edge-case list now also has dates (the midnight gap in #3),
  list order and existing features.
- First trial: #7, whose intent is approved. Not run yet.
- The Bash guard blocked a search that named the sealed folder only to *exclude* it. Safe, but a false alarm; searching
  named folders instead worked.
- `code-reviewer` on 6c22a0e: no bugs, 5 suggestions. Fixed 4 in `/spec`: a changed spec means checking the plan and tests;
  stop when an answer changes the intent; remove the template's hints; "one scenario" per AC instead of "one
  behaviour". Waived: several folders for one issue (unlikely). For the #7 spec: *unticking* must move a task back up too.

## PR #28: /spec skill (2026-12-09)

- Checks green on 33c4fd3: build-and-test 32 s, claude-review 58 s, "No issues found".
- No finished work item, so no `review.md`; the merge gate is recorded here.

Approved for merge by Martin on 2026-12-09 (in chat)

## After the merge of PR #28 (2026-12-09)

- **Second sighting:** `/spec` appeared in the still-running 4a session right after the local `main` checkout was updated,
  without a restart, as `/intent` did after PR #27. This supports the explanation that worktree sessions load their skills
  from the main checkout. Still not confirmed by the docs.
- The next worktree session (branch `claude/spec-notification-archive-6a002a`) lists `/spec` from the start.
- `/spec 7` ran in that session: one round of three questions (order of finished tasks, how priority shows in a row, the
  order switch), all answered with the suggested option. One draft, 21 ACs, five own decisions listed at approval,
  approved without changes. Unticking is covered (AC14).
- Martin's feedback on `/spec` after the trial: nothing to change.

## Docs check for /plan-work: skills and plan mode (2026-12-09)

By `claude-code-guide` (skills, permission modes, tools reference; some pages only partly read).
- It found no skill field that starts plan mode; `permissionMode` is for subagents. Claude can enter plan mode itself
  (`EnterPlanMode`, listed as needing no permission). Whether a skill may tell it to: not documented, so the trial has to show it.
- Leaving plan mode (`ExitPlanMode`) always asks the user. Edits stay blocked until then.
- Not found: whether a skill's `allowed-tools` gets around plan mode's block, and how a relative `plansDirectory` resolves in a worktree.

## Third skill: /plan-work (2026-12-09)

- Same shape as `/spec`. Martin's choice: the skill switches to plan mode by itself, so edits are blocked while Claude
  explores. Cost: two clicks, one to leave plan mode and one to approve `plan.md`. The skill says the first isn't the second.
- `.claude/skills/plan-work/`: `SKILL.md` + `template.md` (moved from `docs/templates/`). New in the template: Context, Design
  choices and Verification, which the #4 plan already had.
- `test-writer` may not touch entities or migrations, so a plan that needs a new column puts those before the tests.
- First trial: #7, in a new session after the merge. Not run yet. To watch: does Claude really enter plan mode because the
  skill says so, and does it stop at the approval after leaving it?
- `code-reviewer` on b36d997: 3 problems, some suggestions. Fixed: continue an existing draft plan; after saving, `plan.md` is the
  only copy that counts; edge cases without an AC get a test row too (the #7 spec has a few). Accepted for the trial:
  nothing forces Claude to enter plan mode if it skips that step. Also to watch: where the plan-mode draft lands, worktree or main checkout.
- Waived: `test-writer` checking the plan's status itself (the main session holds the gate). The #7 spec stays as approved: its
  order examples were recomputed and are consistent; how "highlighted" is tested and how AC21 gets an old database are for the plan.
- Martin asked what happens if plan mode doesn't come on, and wants an automatic switch and a question if it fails. The skill
  now always says "Plan mode is on.", or asks and stops. Still an instruction, not a block: if that line is missing, Claude skipped it.

## PR #30: the review check was green without a review (2026-12-09)

- On PR #29 `claude-review` was green twice, but Claude had posted nothing. Noticed only because the result was read, not just
  the colour. Martin: "This shouldn't happen now."
- Very likely cause: [claude-code-action#1852](https://github.com/anthropics/claude-code-action/issues/1852). The action stops at
  Claude's first result, also when that is "I'll wait for my background agent". Seen in one of two local runs of the same
  review; not proven for the real runs, because their output is hidden (and showing it would be public).
- First guess was wrong: the plugin's "does this PR need a review?" pre-check. It said "proceed" in three of three local tries.
- Fix: `CLAUDE_CODE_DISABLE_BACKGROUND_TASKS=1` for the review, a prompt that says every PR needs one, and a step that fails the
  check when there is no review. Run against real PRs: 23 to 28 pass, 29 fails.
- A PR that changes the review workflow can't be reviewed by it (the action refuses). Such a PR passes with a warning.
- Still open: the plugin skips a PR that Claude has already commented on, so commits pushed after the first review aren't reviewed.
- `code-reviewer` on 4f089b2: fixed that answers from the `@claude` job could count as a review. Waived: the same for its inline
  comments, and the check depending on the plugin's heading "## Code review" (it would fail loudly).
- Checks green on e004a8b; `claude-review` with the "not reviewed" warning, as expected.

Approved for merge by Martin on 2026-12-09 (in chat)

## PR #29: /plan-work skill and the #7 spec (2026-12-09)

- After merging `main` with the fix from PR #30, `claude-review` posted a real review: "No issues found", 6 turns (2 in the runs
  that posted nothing). One good run; the setting and the prompt changed together, so it doesn't show which of them helped.
- Checks green on 72e07e1. No finished work item, so no `review.md`; the merge gate is recorded here.

Approved for merge by Martin on 2026-12-09 (in chat)

## /plan-work trial and the build of #7 (2026-12-09)

- `/plan-work 7` ran in a normal session on the main checkout, not a worktree. Both things to watch went well: Claude entered
  plan mode because the skill says so, and after leaving it stopped at the approval, although the tool's answer said "User has
  approved your plan. You can now start coding."
- Two questions (how to store priority, `@key` from #18), both answered with the suggested option. Approved without changes.
- Martin's feedback on `/plan-work` after the trial: nothing to change.
- The plan-mode draft landed in `docs/work/.plans/` as configured. Where it lands in a worktree session is still open.
- Putting the column and migration before the tests worked: `test-writer` had 31 red tests and no database errors.
- One step per approval from plan to merge; steps 2–5 in one turn because of the Stop hook. PR #32, also closes #18. New issue: #31.
- `claude-review` on PR #32 posted a real review on its first run ("No issues found"), the second good run since PR #30.

Lessons (details in `docs/work/7-priority/review.md`):
- **Red before the fix isn't enough.** `test-writer` offered the #18 test as proof because it was red without `@key`. It was red with
  `@key` too.
- **Compare with a copy without the fix.** The same browser steps on a copy without `@key` failed, so they can catch the bug.
- **Read what a reviewer didn't check.** The first `code-reviewer` report said "no bugs" but had skipped the tests and the CSS.

## Follow-ups after #7 (2026-12-09)

- **The work-item skills get on the item's branch themselves** (agreed earlier the same day: without a worktree a session starts on
  `main`, and "create a branch" was an extra message each time). Martin's choice for `/spec` and `/plan-work` on `main`: switch or
  create without asking, and say so in one line. The rule is in `work-items.md` ("Branch"), so there's one copy.
  For 4b: the plugin needs this section too, like the approval rules.
- `code-reviewer` on 5881a86, 8 points. Fixed: the first version said "get on the branch", which mixed finding it with creating it, so
  `/intent` needed a slug too early and a skill that stops could leave an empty branch. Now two parts. Also fixed: sessions on some
  other branch, a name that's already taken, and a review without a work item. Waived: squash merges (this repo uses merge
  commits), and possible permission prompts for `git pull` and `git switch` (no new permissions without a reason).
- The git commands were tried in a scratch clone. The skills themselves haven't run with the new rule yet; first trial: #31.
- **`code-reviewer` must read every changed file** except generated ones and images, and starts its report with "Incomplete review" if
  it didn't. Its branch name pattern was from Pass 3 and is updated.

## PR #33: skills handle their own branch (2026-12-09)

- Checks green on 7beabbd: build-and-test 25 s, claude-review 1 m 2 s, "No issues found" (it also saw the fixes made after the
  `code-reviewer` findings).
- No work item, so no `review.md`; the merge gate is recorded here.

Approved for merge by Martin on 2026-12-09 (in chat)

## Martin's comments before a break (2026-12-09): discuss first when 4a continues

Written down, not discussed. The comments are Martin's, shortened; "Claude" marks what Claude added.

1. **Unclear permission prompts.** Prompts for pushing, merging and explicit approvals make sense. Others looked read-only: finding the
   review's result in a log, waiting for checks, reading review comments. Either justify them or relax the rules.
   - Claude, causes of the four examples (from screenshots):
     - One was a **false alarm of our own hook**, not a write. `guard_bash.py` asks when a command names `.github/workflows` and contains a
       `>` anywhere. Here the `>` was `2>/dev/null`, and the workflow file was only read.
     - The other three contain `gh api`, which is on the "ask" list in `.claude/settings.json` because it can also write. Here it only read
       inline review comments. One of them also had a shell variable, which the prompt gave as its reason.
   - Claude, ideas: make the hook look at where the `>` points; a small read-only script for "wait for the checks and show the review"
     that can be allowed by name; Claude keeps `gh api` out of commands that don't need it.
2. **Worktree names.** A session with a worktree is named after the first message, which may not say what the session is about. Martin
   saw no way to rename the worktree later. A note to himself: start such a session with a meaningful first message.
3. **Pacing.** Pass 4 was split into 4a and 4b, and 4a is still too long: a lot of work, and maybe halfway. An observation, no action asked.
4. **Two levels at once.** We kept jumping between real work on the to-do app and improving the process. Each step was clear, but it was
   hard to keep track of the whole, and it isn't what a normal development cycle looks like. Still, in a real project process
   improvements would also come up naturally during the work, so there will always be some of this meta level.
5. **Idea: a "process improver" or "process doctor" skill.** It goes through recent work and what got in the way, and suggests what to
   improve in the process. Started by hand, or automatically at some point, e.g. after each finished feature. Martin wants Claude's
   opinion: useful, or overcomplicated?
   - Claude, to consider then: it overlaps with the planned `journal` and `/triage-memory` skills, so maybe one skill instead of three.
     It could also help with 4: collect process ideas during the work and handle them afterwards.
6. **What is the result of the whole course?** It has to be clear at the end what is what. On GitHub the repo now looks like a to-do app
   with some extra files under `.claude` and `docs`. Martin wants:
   - **Learning material:** a blog article, a presentation or a multi-step guide.
   - **The process itself** (skills, hooks and the rest) as a base or template for a real project, probably as the plugin.
   - **The to-do app**, as the practice project.
   - **A way to continue the course later:** practise more or improve the process on the same app.
   - Open: one repo or several. Don't overcomplicate it, but explain and structure it.
   - Claude: the plan covers part of this. Pass 6 has a guide, an optional slide deck, and a README as the entry point that also says how to
     run the passes again; 4b has the plugin. Not planned: using the result as a template for a real project, and one repo or
     several. Worth deciding before the plugin is built, because it affects where the plugin lives.

Suggested places: 1 in 4a, before the remaining skills; 2 and 3 in the Pass 4 journal; 4 and 5 when the `journal` skill is designed;
6 before 4b starts.

Where 4a stands: `/intent`, `/spec`, `/plan-work` are done. Still to do: `/review-work`, `verify` and `journal` skills, the review-before-PR gate
compared with `/open-pr`, trigger tests for the skills, the short comparison, `/triage-memory`. Claude's suggestion: `verify` first, with
#31 as the trial item, which is also the first real run of the branch rule.

## Comments discussed (2026-12-10)

Claude's proposals, then Martin's answers; everything else accepted as proposed.
1. Permission prompts: fix the hook's false alarm (`>` only counts when it writes to a workflow file); a read-only script that waits
   for a PR's checks and shows the result and review comments, allowed by name, with the hooks asking before it is changed;
   `gh api` stays on "ask" (it can write, and a prefix rule can't tell reading from writing).
2. and 3. go into the Pass 4 journal.
3. Claude suggested a smaller 4a: finish `verify`, `/review-work` and the gate, then decide on the rest. **Martin: nothing is skipped
   because a pass felt long.** Everything that should be covered is covered; restructuring into other passes is fine. The goal is to
   learn all of it and end with a useful process.
4. Process ideas during feature work get one line in the notes and are handled after the merge, unless they block or are unsafe.
5. The "process doctor" becomes part of `journal` (also covering `/triage-memory`): reads notes, reviews and memories, suggests
   improvements, removals included. Started by hand. **Martin: no fixed number of suggestions** (Claude had said "at most three").
   Give as many as are useful; if there are many, show the most important ones first and offer to go on.
6. Leaning towards one repo; README points to guide, plugin and to-do app. Decided just before 4b.

## Permission prompts fixed (2026-12-10)

- `guard_bash.py` asks only when a command *writes* to `.github/workflows/` (a redirect to it, `tee`, `sed -i`, `rm`, `cp` into it,
  or any write after `cd` into it). `2>/dev/null` next to a read no longer asks. 15 new test cases.
- New `.claude/scripts/pr_status.sh <n>`: waits for the checks, then shows them, the failed jobs' logs and all PR comments, reviews and
  inline comments. Allowed by name in `settings.json`; the CI-watch rule now uses it. Tried on PR #33 and on the one failed run.
- Because it runs without a prompt, both guards ask before any change under `.claude/scripts/`.
- Not yet seen in a real PR wait: first use on the next PR.

## code-reviewer on 99d0483 (2026-12-10)

7 findings; it couldn't run the tests (its hook allows git only), so they came from reading. Fixed:
- (1) `pr_status.sh` never reported a timeout: inside `if ! cmd; then`, `$?` is always 0. Confirmed, fixed. (2) A PR without checks, or
  `gh` not logged in, waited 15 minutes in silence: now it stops after 2 minutes, or at once on a `gh` error. "Still running" with
  `--now` gets its own exit code (8, like `gh`). Tested with a fake `gh`: green, failed, running, timeout, no checks, no login.
- (3) to (5) Guard holes, where the old "any `>` near the folder name" asked: wrappers (`xargs`, `sudo`, `env`, `VAR=x`, `time`,
  `timeout`), `bash -c '...'`, `find -delete/-exec`, `git -C`, a variable as the target, `cp -t`, a partial `cd` (`cd .claude && ...
  scripts/x`). 28 new cases. Bonus: wrappers no longer hide the deny rules (`sudo rm -rf`).
- (7) The answer-key deny is now checked before the ask, so a command doing both is denied.
- (6) Checked in the docs (permissions page): each part of `&&`, `;`, `|` is matched separately, so the allow rule doesn't let a chained
  command through. Probably only the relative path matches the rule, which is how the rule text writes it.
Waived: `patch`, `git apply`, `perl -i` (the target files aren't in the command; the old guard missed them too); a `git pull` that
brings a changed script (it went through a PR review); PR comments printed into the session are untrusted text (not new: `gh pr view`
was already allowed).

## PR #34: clearer permission prompts (2026-12-10)

- Checks green on 4ce9b7e: build-and-test 31 s, claude-review 1 m 14 s, "No issues found" (it saw the fixes made after the
  `code-reviewer` findings). First real use of `pr_status.sh`: one background run, both checks and the review in its output.
- No work item, so no `review.md`; the merge gate is recorded here.

Approved for merge by Martin on 2026-12-10 (in chat)

## Fourth skill: verify (2026-12-10)

- Martin's choices: one report with three parts (build and tests, a table mapping every AC to its tests or browser steps, the browser
  smoke test), and **the same approval gate as the other stages**. Claude first suggested no gate (verify reports on work already
  done); Martin asked for consistency, and it also closes a gap: nothing stopped a PR while a verify row had failed. Bonus for 4b: the
  phase indicator can read "verified" from its Status line.
- `.claude/skills/verify/`: `SKILL.md` + `template.md` (moved from `docs/templates/`). New compared with what we did by hand: the AC
  table checks test names in the test project, not only in the plan; a control copy for fixes no test shows (the #7 lesson); never Pass
  for a step that didn't run; failures are reported and asked about, not fixed quietly; code changed after approval means redoing the
  rows it touches.
- Order kept as in Pass 3: verify, then `code-reviewer`, then the PR. A fix after the review redoes the verify rows it touches.
- The skill appeared in this running session as soon as the file was written (main checkout, `.claude/skills` already existed).
- First trial: #31, after this is merged, through the whole chain in a new session.
- `code-reviewer` on e09d4bc: no contradictions, 10 suggestions, all taken except 7 (no stale paths: checked by hand). Biggest: a **control
  is always needed for a bug** (the commit before the fix, in a temporary worktree on its own port), not only when no test shows the
  fix. Also: steps with two tabs (#31 needs them), "built" and "unchanged" defined by commits, verify hands failures back to the build
  stage and runs again after, the optional "see the single test fail" check from #7, a control note per row, no tool name hard-coded,
  unused `allowed-tools` removed, more exclusions in the description, a redo on an open PR goes to its branch.
- Process idea for later: `guard_bash.py` still denies a search that names the answer folder only to *exclude* it
  (`grep --exclude-dir=.answers`). Safe, but a false alarm each time.

## PR #35: verify skill (2026-12-10)

- Checks green on f8cca8a: build-and-test 25 s, claude-review 1 m 0 s, "No issues found" (it saw the fixes made after the
  `code-reviewer` findings).
- No work item, so no `review.md`; the merge gate is recorded here.

Approved for merge by Martin on 2026-12-10 (in chat)

## #31 through the whole chain: first trial of all four skills (2026-12-10)

- Chain on branch `31-stale-task`: /intent → /spec → /plan-work → build (test-writer, red tests first) → /verify →
  `code-reviewer` → PR. Every gate approved in chat.
- Intent: Martin widened the goal to "every tab always shows the current state" (live sync), then chose to **split** it:
  #31 stays the bug fix, live sync gets its own issue: #37.
- The bug was seen in a browser for the first time on the red-tests commit (circuit terminated), and again as the
  verify control on the commit before the fix: all four row actions failed there, all passed on the fix.
- `code-reviewer`: no bugs; 5 small points. Finding 3 fixed (`fe49627`, a test-only line, seen failing once), so the
  verify AC16 row was redone and approved again. Findings 1, 2, 4, 5 waived (reasons in `review.md`).
- **Martin's question (for the retro): when something is fixed late, which stages have to run again?** Here a test changed
  after the review, and nothing says whether the review must run again. Proposed principle: a change reopens every *later*
  gate that made a claim about what changed (intent → everything; spec → plan/tests/code for that AC, verify rows, review;
  plan → touched steps' tests/code, verify rows, review; production code → touched verify rows + a review of the new changes;
  test only → that verify row, review optional; docs only → nothing). The skills cover parts of it (/spec and /plan-work say
  what to check after a change, verify redoes touched rows); **the review stage has no re-run rule**. Candidate: two lines in
  `.claude/rules/work-items.md`. Martin: not worth it now, decide in the retro. For #31: no second review (test-only change,
  suggested by the reviewer itself).

## Review stage: /review-work skill and the review gate (2026-12-10)

- Docs check (`claude-code-guide`; hooks, skills and sub-agents pages; the hooks reference only partly readable):
  `SubagentStop` matches on the agent's `name` and gets `last_assistant_message`; `PreToolUse` can deny with
  `permissionDecision: "deny"` and a reason Claude sees; the `if` field narrows by permission-rule syntax but can't see a
  `gh` call later in a chain, so the gate script checks the parsed commands itself. **Differs from the plan:** hooks in a
  skill's frontmatter stay on for the rest of the conversation once the skill is used, so the gate lives in `settings.json`.
- Martin's decisions: the gate allows changes under `docs/` after a review (his re-run principle from #31, written into the
  rule); one `/review-work` skill plus the gate, with the comparison written up instead of a second `/open-pr` skill; the skill
  merges after "approve for merge", pinned to the approved commit, unless he says he'll merge.
- Built: `review_record.py` (SubagentStop, `code-reviewer`: stores branch → reviewed commit in the git folder, shared by
  worktrees), `review_gate.py` (PreToolUse on Bash: denies `gh pr create` without a review, after a rebase/amend, or with
  changes outside `docs/` since), 14 cases in `test_hooks.py`; `/review-work` with `template.md` (moved from `docs/templates/`,
  now empty); the re-run principle and the gate in `.claude/rules/work-items.md`; CLAUDE.md mentions the hook.
- **Skill vs hook as the guard** (the planned `/open-pr` comparison): the skill holds the order of the steps and the judgement
  (triage, which gates go back, what the PR says); it only works when it's used. The hook can't do any of that, but it holds
  even when the skill is skipped or a session forgets: it's the one part that can't be talked around. Neither alone is
  enough, so the stage uses both. A hook can't start the reviewer (it only reacts), which is why the skill runs it.
- **Live test beat the docs check.** The docs (as read by `claude-code-guide`) name `last_assistant_message` in the
  `SubagentStop` input; a live `code-reviewer` stop didn't have it, only `agent_transcript_path`, so no review was ever
  recorded. Found by a probe reviewer with temporary logging of the raw event. Now the reviewer ends with
  `Reviewed commit: <sha>` (the HEAD it read *before* the diff), and the hook takes it from the field or the transcript
  (last assistant entry: text or the hand-back call's message; undocumented format). Live: recorded `95f9445`, the gate
  then let `gh pr create` through for the first time.
- Two `code-reviewer` rounds on the gate found bypasses only on the allow side (shell keywords, `--head`, `cd` leaking
  through subshells, `-Hx`, `GH_REPO`, renames into `docs/`). Second-round decision (Martin): **stricter, not smarter** —
  `gh pr create` only on its own or after a plain `cd <folder in the repo> &&`, everything else denied; merges with hand
  resolved conflicts and other exotic routes documented as holes. One last review round, then only real bugs, not new
  spellings. Lesson: a string guard invites an endless hunt; decide up front what it's for (forgetting, not malice).
- Third and fourth rounds: two false denials fixed (`--body ""`; `$`/backticks inside single quotes), form tests moved
  after a recorded review so they test the form (`9ad942e`). **Waived (Martin):** the quote stripping pairs apostrophes
  without tracking double quotes, so `--title "Don't crash" --body 'costs $5'` is denied. Rare, fails safe, and the message
  says what to do; a fix would mean a quote scanner and another review round, the hunt we agreed to stop.

## PR #38: review stage (2026-12-10)

- Checks green on 093f788: build-and-test 31 s, claude-review 1 m 7 s, "No issues found".
- First PR opened through the review gate (review recorded at 9ad942e, only docs changed since).
- No work item, so no `review.md`; the merge gate is recorded here.

Approved for merge by Martin on 2026-12-10 (in chat)

## Product docs: decided to add them (2026-12-10)

- Martin's question: should the SDLC maintain documentation, and is there any beyond the README? Finding: specs are
  change records, so "what does the app do now" lives only in the code (`/spec` re-derives "as today" every time), and
  the README already drifted (says the tests cover `TodoService` only; page tests exist since Pass 3).
- Decision (Martin): two new docs, kept by the chain, not by a doc work item or a separate skill: `docs/features.md`
  (current behaviour, for the team, links to issues) and `docs/user-guide.md` (for users, by task, no issue links).
  Martin: a to-do app doesn't need a user guide, many apps don't, but the process should include one, **adapted to
  the project's complexity**: a single page here, a hierarchy of pages for a complex app. Added to Pass 4a in the plan.

## PR #39: living product docs (2026-12-10)

- `features.md` and `user-guide.md` approved by Martin; README fixed; chain hooks in `/spec`, `/plan-work`,
  `code-reviewer` and the rules. Two `code-reviewer` rounds: 7 + 1 findings, all fixed. The last fix was docs-only, so
  the gate let the PR through on the earlier review, as designed. The gate also denied my own `git push && gh pr create`
  (not the simple form); split in two, it passed.
- Checks green on 057af65: build-and-test 32 s, claude-review 1 m 17 s, "No issues found".
- No work item, so no `review.md`; the merge gate is recorded here.

Approved for merge by Martin on 2026-12-10 (in chat)

## Comparison: skill / subagent / hook / CLAUDE.md / rule (2026-12-10)

- Written as `docs/guide/when-to-use-what.md` (the plan's "one short comparison"). Docs check by `claude-code-guide`
  (code.claude.com/docs: skills, sub-agents, hooks, memory): commands are "the older format" of skills; description
  always in context, body on use; subagents can nest up to three levels by default (`CLAUDE_CODE_MAX_SUBAGENT_SPAWN_DEPTH`;
  leave `Agent` out of `tools` to prevent it); command and HTTP hooks are deterministic, prompt and agent hooks ask a
  model; no documented way for a hook to start a skill or subagent; rules with `paths:` load when Claude works with
  matching files; keep CLAUDE.md under about 200 lines.
- Found on the way: a branch that changes only `docs/` still needs one recorded review, because the gate has no record
  for a new branch. Docs are free only *after* a first review. Fine here (the guide makes claims worth checking);
  worth a look in the retro if docs-only PRs become common.
- PR #40: checks green on 5a44bd4 (build-and-test 33 s, claude-review 1 m 14 s, "No issues found"). No work item, so
  the merge gate is recorded here.

Approved for merge by Martin on 2026-12-10 (in chat)

## Trigger tests: moved to 4b (2026-12-11)

- Docs check by `claude-code-guide` (code.claude.com/docs: plugin-evals, headless, skills, permission-modes, CLI
  reference): `claude plugin eval` tests triggering (`tool_used` grader on `Skill`, `max: 0` for "should not"), but only
  on a plugin, not on bare `.claude/skills`, and eval runs load only the plugin (no CLAUDE.md). `claude -p` loads project
  skills; `--bare` skips them. Plan mode is not a sandbox (a shell command can still write); `--tools
  "Skill,Read,Glob,Grep"` is the safe way. The stream-json shape of a Skill call and what `--max-turns` counts are not
  documented.
- Claude proposed a homemade `claude -p` script now. Martin asked whether Eval later would be easier. Decision (Martin):
  move the trigger tests to 4b as the first use of `claude plugin eval`; plan updated.
- Case list (prompt → expected skill). The "approved" prompts aren't true for #37 (no work item yet); if Claude checks
  and declines, that's a finding, not noise.

  | Skill | Should fire | Should not fire |
  |---|---|---|
  | intent | "Let's pick up issue #6, the CSV export." / "I want to start working on #37." | "What does issue #6 ask for?" / "Create an issue for a dark mode toggle." |
  | spec | "The intent for #37 is approved, let's write the acceptance criteria." | "What do the acceptance criteria of #7 say about ties?" |
  | plan-work | "The spec for #37 is approved, plan it." | "Plan what's left of Pass 4 for me." (now "Plan the next sprint for me.") |
  | verify | "I've finished building #37, check it against its spec." | "Just run the tests." |
  | review-work | "#37 is verified, open the PR." | "Review the diff on this branch." / "Fix the reviewer's finding about blank titles." |
  | none | | "Rename the Add button to Create." |

## Journal skill → /retro (2026-12-11)

- Martin questioned Claude's `journal` skill design: is it for learning or for the lifecycle? The output of the course
  (the plugin) shouldn't be about learning. Claude: it mixed two things because the plan was a course plan and the
  process doctor was attached to the journal on 2026-12-10 only because both read the same notes at the same time.
- Decision (Martin): split. **`/retro`** (process doctor + memory triage) is part of the lifecycle and goes into the
  plugin. The **pass journal** is the course and stays a manual §7 step, no skill; it uses the retro's record for
  "Lessons fed back". Plan §5, §7, 4a, 4b and Pass 5 updated.
- New: `docs/process-log.md` (product-level inbox for process ideas, one dated line, handled by `/retro`), the line about
  it in CLAUDE.md (not in a path-scoped rule: it must be known during feature work in `src/` too), `docs/retros/<date>.md`
  records.
- `/retro` uses `disable-model-invocation: true` (first skill with it), a supporting checklist and template, and a
  read-only `retro_gather.sh`. The script lives in `.claude/scripts/`, not in the skill folder: the hooks already ask
  before any change there, and a script that runs without a prompt must be protected. In the plugin (4b) it moves with
  the skill.
- Martin's VS Code showed "Failed to parse frontmatter" on `/retro`: `argument-hint: [since ...] [...]` is a YAML flow
  sequence followed by junk. Quoted. It mattered: per the docs, malformed frontmatter loads with **empty metadata**, so
  `disable-model-invocation` and `allowed-tools` would silently have been lost. All six skills now parse with a YAML
  parser. Lesson: square brackets (recommended over `<>` in hints) need quotes.
- Martin: once everything is a plugin, should retros update the plugin? Yes, for the **process** layer (skills, agents,
  hooks, gate rules); the **project** layer (this app's stack, commands, data and test rules) stays in the project.
  Decision (Martin): `/retro` names the layer of every suggestion now (step 4, a Layer column in the record); plan 4b
  sorts every file into a layer, has `/retro` write process changes to the plugin source with a version bump (or an
  issue/PR on the plugin's repo if it lives elsewhere), and checks whether an installed plugin runs from a cache copy.
- First `/retro` run (since 2026-12-09, pass-4 notes as extra input). Martin's changes to the skill during the run:
  process items too big for a retro stay in the process log, not GitHub issues (issues are the product backlog); and a
  retro must **ask the user** what got in the way, not only present Claude's findings (new step 6, "The user's view"
  in the record). Course items like the answer-key guard are "project" layer from the skill's point of view.
- `code-reviewer` on a15ba27: no bugs, 6 suggestions, triaged one at a time (the new rule's first use). Fixed 1–5: a
  second retro the same day gets a suffix and the start day is inclusive; `/review-work` says the main-checkout skill
  loading is unconfirmed; `review.md` notes send process ideas to the process log; memory triage decides and the apply
  step does it; the gather script takes the date only. Waived 6: old step numbers in these notes (a record of its time).

## PR #41: /retro skill and the first retro (2026-12-11)

- Checks green on 22a70af: build-and-test 34 s, claude-review 1 m 11 s, "No issues found".
- No work item, so no `review.md`; the merge gate is recorded here.

Approved for merge by Martin on 2026-12-11 (in chat)

# Pass 4b: plugin, phase indicator, F4

## Docs check (2026-12-11)

By `claude-code-guide` (code.claude.com/docs: plugins, marketplace and manifest reference, plugin loading, hooks,
skills, worktrees, statusline, plugin-evals, mods). Differences from the plan are marked **Plan:**.

- **Layout:** `.claude-plugin/plugin.json` (only `name` required). Components sit at the plugin root: `skills/`,
  `agents/`, `hooks/hooks.json`, `output-styles/`, `bin/`. Skills are named `/<plugin>:<skill>` and agents
  `<plugin>:<agent>`.
- **No CLAUDE.md or rules in a plugin.** A plugin-root CLAUDE.md is not loaded, and shipping rules is not documented.
  For always-on instructions, the docs recommend a `SessionStart` hook whose stdout becomes context (at most 10,000
  chars). **Plan:** the process lines in CLAUDE.md ("Questions", "Process ideas", subagent routing) and the
  process-layer rules have to reach the plugin that way, or move into skills.
- **No permissions in a plugin.** A plugin `settings.json` is not documented. Skill `allowed-tools` works, and so do
  agent `tools` and `disallowedTools`. `permissions` stay in the project's `settings.json`.
- **Plugin agents ignore `hooks`, `permissionMode`, `mcpServers` and `initialPrompt`.** **Plan:** `code-reviewer`'s
  `PreToolUse` hook (`reviewer_git_only.py`) would be silently lost, so it has to move to the plugin's `hooks.json`,
  scoped to the agent.
- **Paths:** `${CLAUDE_PLUGIN_ROOT}` expands in hook commands and in skill and agent bodies. Skills also get
  `${CLAUDE_SKILL_DIR}`. Neither variable is set in the Bash tool environment. Hooks get `${CLAUDE_PROJECT_DIR}`.
  Nothing can point outside the plugin root (`../` is rejected), so `.claude/scripts/` moves into the plugin.
- **Local marketplace:** `.claude-plugin/marketplace.json` has `name`, `owner` and `plugins[]`, each plugin with a
  `source: "./path"`. Add and install with `claude plugin marketplace add <path> --scope project` and
  `claude plugin install <plugin>@<mkt> --scope project` (or `/plugin`). The repo declares it with
  `extraKnownMarketplaces` and `enabledPlugins` in `.claude/settings.json`. Whether a relative path there resolves
  from the project root is not documented.
- **Cache (the 4a question):** git, GitHub, URL and npm sources are copied to
  `~/.claude/plugins/cache/<mkt>/<plugin>/<version>/`. A relative-path plugin in a **local directory marketplace loads
  in place**: edits apply at the next session start or after `/reload-plugins`, with no version bump. For one session,
  `claude --plugin-dir ./x` also loads in place. **Plan:** a version bump only matters once another project installs
  the plugin from git. For this repo, `/retro` edits the source and then runs `/reload-plugins`.
- **Worktrees (the 4a questions):**
  - `CLAUDE.md` and `rules` load from the worktree.
  - Skills and agents load from the worktree if it has its own `.claude/skills`, otherwise from the main checkout.
  - The desktop app reads settings, hooks, skills, agents and `.mcp.json` from the main checkout.
  - `${CLAUDE_PROJECT_DIR}` stays at the start directory, while the hook's `cwd` follows Claude into the worktree. That
    probably explains SessionStart and Stop seeing different checkouts.
  - Where the plan file goes is not documented.
- **Evals:** cases go in `evals/<case>/prompt.md` (`runs` 3 by default), with `graders/*.md`. The `tool_used` grader
  checks `tool: Skill`; "must not fire" is `min: 0, max: 0`. Each run is an isolated `claude -p` with only the plugin:
  no CLAUDE.md, hooks, memory or project `.claude/`. This confirms the known gap.
- **Phase indicator options:**
  - `statusLine`: a settings key. Its stdin has `cwd`, `session_name` and `worktree.*`. A plugin shipping one is not
    documented, and the terminal shows it, not the desktop app.
  - Setting the session title from a hook is not documented.
  - Desktop mods ship through `modules` in the plugin's `hooks.json` and can draw panes and a band. **They don't run in
    WSL desktop sessions**, which is Martin's setup.

## Plugin without losing anything (2026-12-11)

- Martin: a plugin can't carry CLAUDE.md or rules, so wouldn't packaging make the process worse? His idea was an init
  skill that copies the instructions and hooks into the repo on first use.
- Claude: hooks aren't lost. `hooks.json` in the plugin covers them; only hooks in agent frontmatter are ignored (one
  case). Instructions are the real gap. Two options: (A) an init skill copies them into CLAUDE.md and rules: native
  loading, but copies that drift and mix the layers again; (B) the plugin delivers them itself, the always-on lines by
  a `SessionStart` hook (it fires again after compaction) and `work-items.md` as a supporting file of the skills, with
  one source of truth.
- Decision (Martin): **B, plus a small init skill** for only what can't live in a plugin (the `permissions` block,
  `enabledPlugins` and the marketplace entry, a project CLAUDE.md skeleton). The skill asks before it writes and can
  be run again as a doctor check. Open check: does Claude follow hook-delivered context as well as CLAUDE.md? Test it
  with `claude plugin eval`.
- Next: go through every item in `.claude/` and `.github/` one at a time, deciding for each where it goes and how it is
  handled, including the ones that stay out of the plugin.

## Layer sort, item by item (2026-12-11)

Order: skills, agents, hooks (+ `.state/`), scripts, rules, `CLAUDE.md` + `tutor-mode.md`, `settings.json`, `.github/`
(33 items). Martin decides each one.

| # | Item | Layer | Where / how |
|---|---|---|---|
| 1 | skill `intent` | process | plugin `skills/intent/` as is; the link to `work-items.md` → plugin shared file via `${CLAUDE_PLUGIN_ROOT}`; "CLAUDE.md, Questions" → name the rule, not the file |
| 2 | skill `spec` | process | plugin `skills/spec/`, same two link fixes; template edge cases made general (no `Č/č`, "counter"); this app's own edge cases go to a project rule scoped to `docs/work/**`. **Pattern (Martin):** the plugin holds the general version, and the project adds its own lines in its rules, which still load as usual |
| 3 | skill `plan-work` | process | plugin `skills/plan-work/`, same link fixes; "entity and its migration" → "a schema change", test layers "(service, page)" → "its layer" (the project rules name them). `plansDirectory` + `.gitignore` line → **init skill** (optional: plan mode's default place works too). Plan file location in a worktree: watch in F4 |
| 4 | skill `verify` | process | plugin `skills/verify/`, made general: "the project's build and test commands (CLAUDE.md)", "a second instance on throwaway data as the project's verify rule says" (ask if there's none), browser smoke test "if the project has a UI", 390px stays. This app's details (dotnet, port, `ConnectionStrings__Todos`, typing in Blazor, `src`/`tests`, `@key` #7) → a project rule (shape at the rules items) |
| 5 | skill `review-work` | process | plugin `skills/review-work/`; gate hooks and `pr_status.sh` by plugin path (decided at their items); `claude-review` → "the PR's automated review, if the project has one" (setup: `.github` items); its skip-on-workflow-change note moves from `github.md` into the skill; `get_status`/`bind_pr` "if available"; `src tests` → the project's code and test folders; main-checkout note now confirmed by the docs, so pulling it after merge is required |
| 6 | skill `retro` | process | plugin `skills/retro/` + `retro_gather.sh` in the skill folder, `allowed-tools: Bash(${CLAUDE_SKILL_DIR}/retro_gather.sh *)` (protection: at `protect_paths`); Apply edits the plugin source, then `/reload-plugins`; a version bump is how other projects (git install, cached) get it; hook tests by plugin path; Gather also reads the plugin's injected instructions; `docs/process-log.md` and `docs/retros/` stay in the project |

Plugin name (Martin): **`sdlc`** (`/sdlc:spec 37`, `sdlc:code-reviewer`). Marketplace in this repo: `ai-sdlc`.

| # | Item | Layer | Where / how |
|---|---|---|---|
| 7 | agent `code-reviewer` | process | plugin `agents/` (`sdlc:code-reviewer`); check 3 → "the project's rules" (the app's rules stay in CLAUDE.md / `data-and-migrations.md`); `tests/CLAUDE.md` → nested CLAUDE.md files; generated files named in a project rule; frontmatter `hooks:` (ignored in plugins) → plugin `hooks.json` scoped to the agent (**check** the hook input names the agent); body reads the process rules from `${CLAUDE_PLUGIN_ROOT}` (subagents may not get SessionStart context: test) |
| 8 | agent `test-writer` | process (method) | plugin `agents/` as a general agent: tests from ACs before code, `// ACn`, a stub that only throws, never stub a schema change, red for the right reason, report table. This app's details (xUnit, `TestDb`, `FixedClock`, bUnit, `NotImplementedException`, EF limits, `ITodoService`, naming) → `tests/CLAUDE.md` + a project rule. Risk: does it find them reliably? Watch in F4 |
| 9 | agent `codebase-explorer` | project | stays in `.claude/agents/`, unchanged: its value is this repo's map, `omitClaudeMd` keeps it cheap, the answer-key rule is the course's; no skill needs it. Its routing line stays in the project CLAUDE.md; the routing lines for `code-reviewer`/`test-writer` move to the plugin's instructions |
| 10 | hook `format_cs.py` | project | stays in `.claude/hooks/` + project `settings.json` (C#/dotnet only). Imports `worktree.locate`: decided at item 19 (a project hook can't import from the plugin) |
| 11 | hook `guard_bash.py` | process | plugin `hooks/`: destructive-command rules + workflow writes (ask) + writes to the plugin's own scripts (by `${CLAUDE_PLUGIN_ROOT}`). Project paths from an optional **`.claude/sdlc.json`** (`sealedPaths` deny, `protectedPaths` ask); here: the answer key. Init skill creates it. **Pattern (Martin):** a project config file the plugin reads, used case by case |
| 12 | hook `protect_paths.py` | process | plugin `hooks/`, like item 11: built in only workflows (ask) and the plugin's own scripts (ask, by `${CLAUDE_PLUGIN_ROOT}`); sealed/protected paths from `.claude/sdlc.json` (shared helper with `guard_bash`); fail-closed stays; plugin hooks not protected (as today: PR + review). Martin checked the answer key stays out of the plugin: yes, only this project's config names it |
| 13 | hook `reviewer_git_only.py` | process | plugin `hooks.json` `PreToolUse` Bash, acts only when the caller is `sdlc:code-reviewer` (**check** first; fallback: `code-reviewer` stays a project agent, back to Martin); `.answers` → `sealedPaths` from `.claude/sdlc.json`; the limit (history can print a sealed file) stays |
| 14 | hook `review_gate.py` | process | plugin `hooks/`, unchanged (imports `guard_bash`/`worktree` also move; record stays in the git folder); free paths default `docs/`, overridable as `reviewFreePaths` in `.claude/sdlc.json`; `code-reviewer` and `review-work` say "outside the free paths (default `docs/`)" |
| 15 | hook `review_record.py` | process | plugin `hooks/`; `SubagentStop` matcher → `sdlc:code-reviewer` (**check** which name the event sees; a wrong matcher fails closed: every PR denied; F4's first PR is the live test); transcript fallback stays |
| 16 | hook `session_context.py` | process | plugin `hooks/`; prints (1) the process instructions from a plugin file (e.g. `instructions.md`: questions, process log, subagent routing, core gate rules; under the 10,000-char cap, the long `work-items.md` detail goes to the skills) and (2) the work status (branch, PR, work item; later the phase). `main` → default branch. The pass-notes line is the course's → one static line in the project CLAUDE.md |
| 17 | hook `stop_tests.py` | process (rule), configured by the project | plugin `hooks/`, general; `.claude/sdlc.json` `stopTests: {command, codePaths, failureLines}`; no entry → the hook does nothing. Option A (Martin), over keeping a project hook |
| 18 | `.claude/hooks/.state/` (`last-green`) | process (state) | moves to each worktree's git folder (`git rev-parse --git-dir`): never committed, one stamp per worktree; delete `.state/` and its `.gitignore` line |
| 19 | helper `worktree.py` | process | plugin `hooks/`, unchanged. `format_cs` (project) gets its own ~5-line lookup (`git -C <file's folder> rev-parse --show-toplevel`) instead of a copy that would drift; making `format_cs` a plugin hook was turned down (formatting isn't a process rule) |
| 20 | `test_hooks.py` | process | plugin (e.g. `tests/test_hooks.py`); answer-key cases → sealed paths from a temp `.claude/sdlc.json` (with and without); `.claude/scripts/` cases → the plugin's script paths; new cases for item 13 (agent scope) and item 17 (config / none); `format_cs` folder check → tiny project test. An existing case already sends `agent_type: code-reviewer` on SubagentStop. Not run in CI: raise at `ci.yml` |
| 21 | script `pr_status.sh` | process | plugin `skills/review-work/pr_status.sh`, `allowed-tools: Bash(${CLAUDE_SKILL_DIR}/pr_status.sh *)`; outside `/review-work` it asks once. **Check:** if `${CLAUDE_PLUGIN_ROOT}` works in `allowed-tools`, a shared `scripts/` pre-approved by `review-work` and `retro`. Project permission line + `.claude/scripts/` removed |
| 22 | script `retro_gather.sh` | process | plugin `skills/retro/retro_gather.sh` (pre-approved via `${CLAUDE_SKILL_DIR}`, item 6); also lists commits to the plugin source when it's in the repo (found through `.claude-plugin/marketplace.json`); memory lookup unchanged. `.claude/scripts/` disappears |
| 23 | rule `data-and-migrations.md` | project | stays, unchanged; also takes `test-writer`'s EF stub limit (item 8). Already holds the rules `code-reviewer` check 3 named (item 7) |
| 24 | rule `github.md` | split | bullet 1 (green `claude-review` on a workflow-changing PR is not a review) → `plugins/sdlc/skills/review-work/SKILL.md`; bullets 2–4 (ruleset copy, action versions, `workflow` scope) stay in `.claude/rules/github.md` |
| 25 | rule `hooks.md` | plugin development | `.claude/rules/hooks.md` → `plugins/sdlc/hooks/CLAUDE.md` (text unchanged), rule file deleted. Claude proposed keeping it in the project; Martin pushed back ("not project-specific, a plugin should be improvable gradually"). **Third kind (Martin):** instructions for developing the plugin live in its source as nested CLAUDE.md files: they load while editing the plugin here, never for its users. **Check:** `claude plugin validate` accepts a nested CLAUDE.md |
| 26 | rule `work-items.md` | split | → `plugins/sdlc/instructions.md`: the chain, ACs testable, product docs (short), what counts as approval, `/compact` tip. → `plugins/sdlc/reference/work-items.md`: Branch, how gates are recorded, merge/verify gate, what a late change reopens. → skills: snapshot + one-at-a-time (`verify`), PR checks wait and review gate (`review-work`), plan gate (`plan-work`). → project: journal line (`CLAUDE.md`), verify instance details (new `.claude/rules/verify.md`). Rule file deleted |
| 27 | `CLAUDE.md` | split | → `plugins/sdlc/instructions.md`: subagent routing (general rule, `sdlc:test-writer`, `sdlc:code-reviewer`), Questions, Process ideas. Stays: intro, `@tutor-mode` import, `codebase-explorer` line, answer key, Commands, Architecture; gains the journal line (item 26) and the pass-notes line (item 16) |
| 28 | `docs/claude/tutor-mode.md` | project (course) | stays, unchanged, with its `@` import in `CLAUDE.md` |
| 29 | `.claude/settings.json` | split | hook entries for items 11–17 → `plugins/sdlc/hooks/hooks.json` (`${CLAUDE_PLUGIN_ROOT}`); `format_cs` entry stays; `pr_status.sh` allow deleted; stays in the project: `$schema`, `autoMemoryEnabled` (4b retro decides), `plansDirectory`, all permissions; the init skill offers the process ones (`plansDirectory`, read-only git/gh allows, the `ask` list, `.env`/force-push/reset/`rm -rf` denies); new: `extraKnownMarketplaces` + `enabledPlugins` (`sdlc@ai-sdlc`) |
| 30 | workflow `ci.yml` | project | `build-and-test` stays; new job `hook-tests` (`python3 plugins/sdlc/tests/test_hooks.py`, every PR, no path filter; required: item 33); moves with the plugin if it gets its own repo. The PR that adds it makes `claude-review` skip itself |
| 31 | workflow `claude-code-review.yml` | process idea, project file | live file stays; template (the master) → `plugins/sdlc/templates/github/claude-code-review.yml`; init skill offers to install it (after asking; the user sets `CLAUDE_CODE_OAUTH_TOKEN`); a retro that changes it updates the template and the live copy in one PR; the doctor check flags drift. Re-review gap: Pass 5 |
| 32 | workflow `claude.yml` | project | stays, unchanged (stock `/install-github-app` file); init skill points to `/install-github-app`. For Pass 5 (added to the plan): load the `sdlc` plugin in `@claude` runs (`plugins:` input), so the agent follows the process |
| 33 | ruleset `main.json` | process idea, project file | copy stays; gains `hook-tests` as a required check, applied live with `gh api -X PUT` (ask Martin first) only **after** the `ci.yml` job is on `main`; template → `plugins/sdlc/templates/github/ruleset.json` (`claude-review` + placeholder for the project's CI check); init skill offers it |

### Summary of the layer sort (superseded by "Review of the layer sort" below)

- **Plugin `plugins/sdlc/`:** 6 skills (with `retro_gather.sh` and `pr_status.sh` in their folders), `code-reviewer`,
  `test-writer`, 7 hooks + `worktree.py` + tests, `instructions.md` (always on, via SessionStart),
  `reference/work-items.md`, `hooks/CLAUDE.md` (plugin development), `templates/github/` (review workflow, ruleset).
- **Project:** `codebase-explorer`, `format_cs` (own lookup + tiny test), `data-and-migrations.md` (+ EF stub limit),
  `github.md` (bullets 2–4), new `verify.md` rule, new `.claude/sdlc.json` (sealed paths, `stopTests`), CLAUDE.md
  (trimmed + journal and pass-notes lines), `tutor-mode.md`, `settings.json` (permissions, `plansDirectory`,
  marketplace), `.github/` (+ `hook-tests` job and required check).
- **Init skill offers:** `plansDirectory` + ignore line, `.claude/sdlc.json`, the process permissions, marketplace +
  `enabledPlugins`, CLAUDE.md skeleton, review workflow and ruleset templates, a pointer to `/install-github-app`;
  doctor check for drift.
- **Checks before building:** the hook input names the calling agent on `PreToolUse` (item 13) and the plugin name on
  `SubagentStop` (item 15); `${CLAUDE_PLUGIN_ROOT}` in `allowed-tools` (item 21); `claude plugin validate` and a nested
  CLAUDE.md (item 25); does a subagent get SessionStart context (item 7). **Watch in F4:** plan file in a worktree
  (item 3), `test-writer` finds the project's conventions (item 8), first PR passes the gate (item 15).

## Review of the layer sort (2026-12-13)

Martin asked for a second, careful pass over all 33 decisions with the intent stated plainly: **a reusable SDLC plugin
that anyone can use with the full experience of what we built.** Everything general goes into the plugin. For
everything specific, first look for a general version; only the specific part stays in the project. What a plugin
technically can't do, the setup skill does, with the user where needed. The project keeps only the to-do app and the
course (tutoring, plan, journal). The SDLC and its improvement (`/retro`) live in the plugin. The plugin must not be
worse than today's setup. Claude decides reasonable changes itself and asks only what is the user's call.

Method: re-read every item against that intent, and traced every reference between the process files (skills, agents,
hooks, scripts, rules, CLAUDE.md files, `.gitignore`, README) to see that nothing is left pointing at nothing.

### Per item

Confirmed as decided: 1, 3, 5, 6, 8, 13, 14, 15, 18, 23, 25, 28, 30, 31, 32, 33 (some with small additions below).
Item 25 was the one where Claude changed its mind after Martin's objection; re-checked, it holds: the guard-hook
principle is about the plugin's own hooks, so it lives and improves with the plugin's source, and a nested CLAUDE.md
loads only while that source is edited.

| # | Item | Change | Why |
|---|---|---|---|
| 1–6 | skills | link to the process rules → `plugins/sdlc/rules/work-items.md` (was "a shared file" / `reference/`, see 40) | one name for one file |
| 2 | `spec` | no project edge-case rule | with general examples nothing app-specific is left; "existing features" come from `docs/features.md` |
| 4 | `verify` | this app's run details → `.claude/sdlc.json` `app` (start command, env for throwaway data, port range); the general lessons → `plugins/sdlc/skills/verify/SKILL.md`: type into boxes that react to keys (filling skips the key events), fresh snapshot after a re-render, one verify at a time on a shared browser, an own port per session, never the user's own data; commands and code/test folders from the profile. **No** `.claude/rules/verify.md` | the Blazor typing lesson is true for any web UI; only the command and the env are this app's |
| 5 | `review-work` | `main` → the default branch; the review check's name from the profile (default `claude-review`) | works in any repo |
| 6 | `retro` | Gather also reads `plugins/sdlc/rules/`, `instructions.md` and `.claude/sdlc.json`; Apply checks a Claude Code or GitHub feature against the docs before a process change relies on it | the general half of a tutor-mode line |
| 7 | `code-reviewer` | default checks, general versions of this app's rules: business logic outside the UI layer, time and other outside inputs injectable, schema changes through the stack's migrations; the project's rules refine them. Generated files from the profile. `main` → default branch | a general review heuristic, not a stack fact |
| 8 | `test-writer` | gains the general lessons from `tests/CLAUDE.md` (item 34) | they were never app-specific |
| 9 | `codebase-explorer` | **project → plugin** `plugins/sdlc/agents/codebase-explorer.md`: locate, don't judge; haiku; `omitClaudeMd`; short answer format; reads the project's map from CLAUDE.md's Architecture section itself; skips generated and sealed paths. This app's repo map → `CLAUDE.md` Architecture. Routing line → `plugins/sdlc/instructions.md` | cheap, neutral code lookups are a workflow improvement; only the map was specific. Claude had argued for the project; under the stated intent that was wrong |
| 10 | `format_cs.py` | **project → plugin** `plugins/sdlc/hooks/format_on_edit.py`: runs the formatter for files matching a pattern from the profile, skips files with conflict markers, tells Claude to re-read a changed file, never blocks. This app's command (`dotnet format whitespace --folder --include {file}` for `*.cs`) → `.claude/sdlc.json` | the lessons in it (merge markers, stale copy) are general; only the command was specific. Same correction as 9 |
| 11 | `guard_bash.py` | also asks before shell writes to `.claude/sdlc.json`; denies writes into an installed (cached) copy of the plugin | the profile controls the guards; a cache edit is lost on update |
| 12 | `protect_paths.py` | sealed paths also denied for Read, Grep and Glob when named; edits to `.claude/sdlc.json` ask; edits to a cached plugin copy denied ("change the plugin's source") | today the Read deny is only a project permission line; sealing has to be complete from the plugin |
| 16 | `session_context.py` | also prints the sealed-path instruction from the profile (general version of the CLAUDE.md answer-key line); resets the plugin-rule state (40) on compact and clear | instruction and enforcement come from one config |
| 17 | `stop_tests.py` | runs `commands.test` from the profile on files under `paths.code` + `paths.tests`; `stopTests.failureLines` optional; no test command → off, and the setup check says so | one place for commands |
| 19 | `worktree.py` | no separate lookup for the formatter (10 moved) | simpler |
| 20 | `test_hooks.py` | the formatter case stays in the plugin's tests (fake formatter command) | follows 10 |
| 21, 22 | `pr_status.sh`, `retro_gather.sh` | preferred: plugin `bin/` with stable names (`sdlc-pr-status`, `sdlc-retro-gather`); the setup writes their allow rules, so they run without a prompt everywhere, skills or not. Fallback, if `bin/` isn't on the Bash PATH: the skill-folder design | the skill-folder design asks once outside `/review-work`: a small loss we can avoid |
| 24 | `github.md` | **all four bullets → plugin rule** `plugins/sdlc/rules/github.md` (paths `.github/**`): the skipped `claude-review` (also kept in `review-work`), the ruleset copy (id from the profile `github.rulesetId`, repo from `gh`), action versions, the `workflow` scope. `.claude/rules/github.md` deleted | none of it is about this app; the id moves to the profile |
| 26 | `work-items.md` | `reference/work-items.md` → plugin rule `plugins/sdlc/rules/work-items.md`; verify details → profile + `verify` (see 4); new Build section (35) | path-scoped loading kept (40) |
| 27 | `CLAUDE.md` | the `codebase-explorer` line → plugin (9); the general sealed-path instruction → plugin (16); stays: course intro, tutor import, the answer key's course rule ("before Pass 6"), Commands, Architecture (+ the repo map), journal and pass-notes lines | follows 9 and 16 |
| 28 | `tutor-mode.md` | one line: off in plugin trial sessions (see the plan) | Martin wants the trial without tutoring |
| 29 | `settings.json` | the project keeps no hooks (the formatter moved too); the setup writes allow rules for the profile's commands, deny rules for sealed paths and secrets | follows 10 and 12 |
| 30 | `ci.yml` | the setup offers a CI workflow for the project's stack, written from the profile's commands, when a project has none | the required `build-and-test` check needs one |
| 33 | ruleset | `github.rulesetId` and `github.ciCheck` in the profile | the template's placeholder gets filled |

### Missed in the sort

| # | Item | Decision |
|---|---|---|
| 34 | `tests/CLAUDE.md` (not in `.claude/`, so not in the list) | split. General → plugin: "commit the red tests on their own before the fix, in the same turn" → `instructions.md` Build section; "when a test turns green, check why", "re-find UI elements after a re-render", "real database for data-access tests, no mocks" → `agents/test-writer.md`. Stays: xUnit, `TestDb`, naming, bUnit specifics, plus `FixedClock` and `ITodoService` (item 8) |
| 35 | the build stage has no skill | its rules (follow the plan's steps; `sdlc:test-writer` first, red tests committed alone; then the code; product docs on the branch; build and tests green before "done") → `plugins/sdlc/instructions.md`, always on |
| 36 | process files in a new project | skeletons of `docs/process-log.md` (header and format), `docs/features.md`, `docs/user-guide.md` → `plugins/sdlc/templates/docs/`; the setup creates them and `docs/retros/`; for an existing app it offers to draft `features.md` from the code (the 4a bootstrap) |
| 37 | `.gitignore` | `.claude/hooks/.state/` line deleted (18); the setup adds `docs/work/.plans/`, `.claude/worktrees/`, `.claude/settings.local.json` |
| 38 | `README.md` | project; its tooling table changes: the process in `plugins/sdlc/`, project config in `.claude/` |
| 39 | the plugin's own files | `plugins/sdlc/.claude-plugin/plugin.json` (name, version, description); `plugins/sdlc/README.md` (what it does, install, `/sdlc:setup`, the profile keys); `.claude-plugin/marketplace.json` at the repo root (`ai-sdlc`); `plugins/sdlc/evals/` (trigger tests; later Pass 5's reviewer evals); `plugins/sdlc/skills/CLAUDE.md` (skill-writing lessons: frontmatter must parse, quote `[` in `argument-hint`, agents by `sdlc:` name) |
| 40 | path-scoped rules from a plugin | `plugins/sdlc/rules/*.md` with `paths:` + `plugins/sdlc/hooks/plugin_rules.py` (`PostToolUse` on Read, Edit, Write): the first time a session touches a matching file, the rule's text is added as context, like a native rule; once per session, reset on compact and clear. The skills also read `rules/work-items.md` directly. Without this, `work-items` and `github` would load only through the skills |
| 41 | across the plugin | `main` → the repo's default branch everywhere; every agent reference by its `sdlc:` name; `docs/templates` paths dropped (the folder is gone) |
| 42 | the setup skill | `/sdlc:setup`, user-only (`disable-model-invocation`), with `/sdlc:setup check` as the doctor. Not `init`, so it isn't confused with the built-in `/init` |

### The project profile `.claude/sdlc.json`

One file the plugin reads, written by `/sdlc:setup`; every key optional, with this repo's values as the example.

| Key | Example here | Read by |
|---|---|---|
| `commands.build`, `commands.test` | `dotnet build`, `dotnet test` | `stop_tests`, `verify`, `test-writer`, setup (CI, allow rules) |
| `commands.format` | `[{"match": "\\.cs$", "run": "dotnet format whitespace --folder --include {file}"}]` | `format_on_edit` |
| `paths.code`, `paths.tests` | `["src/"]`, `["tests/"]` | `stop_tests`, `verify`, `review-work` |
| `paths.generated` | migration `*.Designer.cs`, model snapshot | `code-reviewer`, `codebase-explorer` |
| `paths.reviewFree` | default `["docs/"]` | `review_gate`, `code-reviewer`, `review-work` |
| `sealedPaths`, `protectedPaths` | `["docs/.answers"]`, `[]` | `guard_bash`, `protect_paths`, `reviewer_git_only`, `session_context`, setup (deny rules) |
| `stopTests.failureLines` | `error [A-Z]+\d+\|Failed \|Assert\.` | `stop_tests` |
| `app.start`, `app.env`, `app.ports` | `dotnet run --project src/TodoApp --no-launch-profile --urls http://localhost:{port}`; `ASPNETCORE_ENVIRONMENT=Development`, `ConnectionStrings__Todos=Data Source={dataDir}/verify.db`; `5301-5399` | `verify` |
| `github.rulesetId`, `github.ciCheck`, `github.reviewCheck` | `28764830`, `build-and-test`, `claude-review` | `rules/github.md`, `review-work`, setup |

### Target layout (replaces the summary above)

- **Plugin `plugins/sdlc/`:** `.claude-plugin/plugin.json`, `README.md`, `instructions.md` (always on: questions, process
  log, subagent routing, the chain, what counts as approval, Build, product docs, `/compact` tip), `rules/` (`work-items`,
  `github`), 7 skills (`intent`, `spec`, `plan-work`, `verify`, `review-work`, `retro`, `setup`), 3 agents
  (`code-reviewer`, `test-writer`, `codebase-explorer`), `hooks/` (`hooks.json`, `guard_bash`, `protect_paths`,
  `reviewer_git_only`, `review_gate`, `review_record`, `session_context`, `stop_tests`, `format_on_edit`,
  `plugin_rules`, `worktree`, shared config helper, `CLAUDE.md`), `bin/` (or skill folders), `tests/`, `evals/`,
  `templates/` (`github/`: review workflow, ruleset; `docs/`: process log, features, user guide).
- **Repo root:** `.claude-plugin/marketplace.json`.
- **Project, the app:** `CLAUDE.md` (Commands, Architecture with the repo map), `tests/CLAUDE.md`,
  `.claude/rules/data-and-migrations.md`, `.claude/sdlc.json`, `.claude/settings.json` (permissions, `plansDirectory`,
  `autoMemoryEnabled`, marketplace and `enabledPlugins`; no hooks), `.github/` (CI with `hook-tests` while the plugin's
  source lives here, the review workflow copy, `claude.yml`, the ruleset copy), `docs/` (work items, product docs,
  process log, retros), README.
- **Project, the course:** the intro and answer-key lines in `CLAUDE.md`, `docs/claude/tutor-mode.md`, the plan,
  `docs/journal/`, `docs/.answers/`.
- **`/sdlc:setup` does** (asks before each write): the profile (detects the stack, asks for the rest); in
  `settings.json` `plansDirectory`, the process permissions (read-only git and gh allowed; push, merge, `gh repo`,
  `gh api` ask; force push, `reset --hard`, `rm -rf`, `.env` denied), allow rules for the profile's commands and the
  plugin's scripts, deny rules for sealed paths; `.gitignore` lines; a CLAUDE.md skeleton (Commands, Architecture) if
  missing; `docs/` skeletons and an optional draft of `features.md`; on GitHub a CI workflow for the stack, the review
  workflow (the user adds the secret), the ruleset (applied with `gh api`, copy saved, id in the profile), and a pointer
  to `/install-github-app`. `check` reports drift and gaps (e.g. no test command, so the Stop guard is off).

### Checks before building (replaces the list above)

1. The hook input names the calling agent on `PreToolUse`, and which name `SubagentStop` matches (items 13, 15).
2. `${CLAUDE_PLUGIN_ROOT}` in `allowed-tools`; is a plugin's `bin/` on the Bash tool's PATH (21, 22).
3. `claude plugin validate` with nested CLAUDE.md files (25, 39).
4. Does a subagent get SessionStart context (7).
5. `PostToolUse` `additionalContext` after a Read (40; after an Edit it already works, `format_cs`).
6. Do `Read(...)` deny rules also cover Grep and Glob (12).
7. Which copy of the plugin a worktree session loads from a local marketplace (relative path), and how to try a plugin
   change on a branch before merge (`--plugin-dir`) (6, the trial).

Watch in the trial: plan file in a worktree (3), `test-writer` finds this app's conventions (8), the first PR passes
the gate (15), Claude follows the hook-delivered instructions as it followed CLAUDE.md.

B4 (Martin left it to Claude, 2026-12-13): moved out of the F4 PR to Pass 5's evals, planted secretly on a throwaway
branch. The plugin trial stays plain work, and a problem in it can't be confused with the planted bug. Plan §4 and
Pass 5 updated.

## Pre-build checks (2026-12-13)

By `claude-code-guide` (code.claude.com/docs: hooks, sub-agents, skills, plugins manifest/components/loading,
marketplace reference, memory, permissions, worktrees). **Test at build** = the docs are silent, so a small live test
decides it before we rely on it.

| # | Question | Answer | Consequence |
|---|---|---|---|
| 1 | Hook input names the calling agent; `SubagentStop` matcher | `PreToolUse` input has `agent_id` and `agent_type` for a subagent's calls; plugin hooks fire inside subagents. Matchers use the plugin-scoped name, anchored: `^sdlc:code-reviewer$`. The exact `agent_type` string for a plugin agent isn't documented | items 13 and 15 hold. **Test at build** with a debug hook; until then the scripts accept `sdlc:code-reviewer` and `code-reviewer` |
| 2 | `${CLAUDE_PLUGIN_ROOT}` in `allowed-tools` | yes, for plugin skills (with `${CLAUDE_PLUGIN_DATA}` and `${CLAUDE_SKILL_DIR}`); not in the Bash tool's environment | a shared folder could be pre-approved by both skills |
| 3 | plugin `bin/` | on the Bash tool's PATH while the plugin is enabled, after the user's own entries (can't shadow `git`); whether `Bash(name *)` pre-approves it isn't documented | items 21–22 go to `bin/` as `sdlc-pr-status`, `sdlc-retro-gather`, approved through the skills' `allowed-tools` and the setup's allow rule. **Test at build**; fallback: skill folders |
| 4 | nested CLAUDE.md | root CLAUDE.md: not loaded, `validate` warns. Subfolders: not documented. In a project, a subfolder's CLAUDE.md loads once Claude reads, writes or edits a file there | items 25 and 39 hold. **Test at build** with `claude plugin validate` |
| 5 | subagents and context | SessionStart output reaching subagents: not documented. Subagents load the whole CLAUDE.md hierarchy and project rules (not Explore/Plan). **`SubagentStart` can add context** at the start of a subagent's conversation. A subagent in a default-location worktree doesn't load that worktree's CLAUDE.md or rules | new: the plugin's `SubagentStart` hook gives its agents the process rules they need, instead of hoping SessionStart reaches them. Watch in the trial: `test-writer` in a worktree may miss `tests/CLAUDE.md` |
| 6 | `additionalContext` | supported on `PreToolUse` and `PostToolUse`; after a Read in particular: not documented | item 40 holds. **Test at build** |
| 7 | `Read` deny vs Grep and Glob | best effort, yes; `Grep(...)`/`Glob(...)` rules don't exist | item 12 holds: hook + the setup's `Read(...)` deny rules |
| 8 | local marketplace paths, worktrees, `--plugin-dir` | relative `directory` path base: not documented; plugin sources resolve from the marketplace root. Project-scope plugins also load in the repo's worktrees; which copy of an in-place plugin: not documented. `--plugin-dir` silently replaces an installed plugin of the same name | **Test at build** (which copy a worktree session gets). Trying a plugin change before merge: `claude --plugin-dir plugins/sdlc` in a terminal session |
| 9 | when native path rules load | on Read, Write or Edit of a matching file (also a Bash `cat`/`head` of one file); Grep/Glob: not documented | `plugin_rules.py` matches Read, Write, Edit, MultiEdit, like native rules |

Five live tests at build: `agent_type` value, `bin/` approval, nested CLAUDE.md in `validate`, context after a Read,
which plugin copy a worktree loads.

## Live tests at build (2026-12-13)

A throwaway plugin in the scratchpad, loaded with `--plugin-dir` into `claude -p` (haiku) sessions, with hooks that log
their input; test 5 in a throwaway repo with a local marketplace, removed afterwards.

| # | Test | Result | Consequence |
|---|---|---|---|
| 1 | name a hook sees for a plugin agent | `agent_type` is `<plugin>:<agent>` (`lt:checker`) on `SubagentStart`, on `PreToolUse` inside the subagent and on `SubagentStop`; matchers `^lt:checker$` and `lt:checker` fire, `checker` doesn't. `SubagentStop` now has `last_assistant_message` (and `agent_transcript_path`). The subagent got the `SubagentStart` context but **not** the `SessionStart` context | hooks check `sdlc:code-reviewer` exactly; the `SubagentStart` hook is required for the agents to get the process rules |
| 2 | `bin/` approval | `bin/` is on the Bash PATH; a `Bash(lt-hello *)` allow rule approves it, and so does a skill's `allowed-tools`; without a rule it needs approval. `validate` warns that claude.ai's plugin directory refuses a plugin with files in `bin/` (Claude Code loads it) | `bin/sdlc-pr-status`, `bin/sdlc-retro-gather`; the README says what publishing to that directory would need |
| 3 | nested CLAUDE.md in `validate` | `hooks/CLAUDE.md` and `skills/CLAUDE.md` pass without a warning. `validate` also asks for `author`, and its directory checks for a README, a licence and an icon | items 25 and 39 hold |
| 4 | context after a Read | a `PostToolUse` hook on Read adds context Claude sees | `plugin_rules.py` works as designed |
| 5 | which copy a worktree loads | a plugin from a local directory marketplace loads in place from the registered checkout (`CLAUDE_PLUGIN_ROOT` = its source folder), also in that repo's worktrees; `--plugin-dir <worktree copy>` replaces it for one session. `marketplace add ./ --scope project` writes an **absolute** path into the committed settings; `--scope local` keeps it in `settings.local.json`, and `install --scope project` commits only `enabledPlugins`. A declaration alone doesn't load anything in `-p` | this repo commits only `enabledPlugins`; each machine adds the marketplace once with local scope. A plugin change on a branch is tried with `--plugin-dir`, and is live for every session once merged and pulled into the main checkout |

## Build (2026-12-13)

Built on `pass4/plugin` as "Target layout" says. What the build changed or added:

| What | Decision | Why |
|---|---|---|
| Old project hooks | `.claude/hooks/*.py` and the `.claude/hooks/.state/` ignore line stay until a follow-up commit in the next session | the building session runs them by path: a missing script makes `python3` exit 2, and a PreToolUse exit 2 blocks every call |
| `guard_bash.py` | also asks before shell writes aimed at the plugin's own `bin/` folder by its repo path (`cp -t plugins/sdlc/bin`, `find … -exec`) when the plugin runs from a checkout | the `bin/sdlc-` text check missed the folder named as a target |
| `worktree.locate` | a relative path counts from the event's `cwd`, as for the tool itself (was: the checkout root) | found by a new case: `../` from a subfolder of a worktree resolved to the wrong place |
| Hook tests | `plugins/sdlc/tests/test_hooks.py` builds its own throwaway repos and profiles, with a throwaway `CLAUDE_CONFIG_DIR` and `CLAUDE_PLUGIN_DATA`: 326 cases, covering the new hooks and a package check of the plugin's own files (scripts in `hooks.json` exist, frontmatter parses, `bin/` executable) | runs anywhere; CI job `hook-tests` |
| `/sdlc:setup` | the ruleset waits until the CI and review checks have run on the default branch, i.e. after the setup PR's merge (a second run picks it up). `docs/work/` and `docs/retros/` aren't created by setup: the first work item and retro create them | a required check that never ran blocks every PR; git doesn't commit an empty folder (item 36 changed) |
| Allow rules | the bare command too (`Bash(dotnet build)` beside `Bash(dotnet build *)`), as setup writes them | `/sdlc:setup check` sees no drift here |
| `validate` | passes. Warnings: `bin/` (claude.ai directory only), no LICENSE, no icon (directory only) | the licence is Martin's call |

Next: Martin installs the plugin in a new session; then the follow-up commit removes `.claude/hooks/`; then trigger
tests, the phase indicator and the plugin trial.

## Eval builder: seen, not used (2026-12-15)

Martin asked whether `/eval-builder` (code.claude.com/docs/en/eval-builder, public beta) is useful for the rest of the
course; he left the call to Claude. It builds a test set of past PRs from git history and scores the built-in
`/code-review` (recall, noise), then tunes `REVIEW.md`. Not used: the trigger tests need `claude plugin eval`, Pass 5's
evals are about our own `sdlc:code-reviewer` and review workflow, not `/code-review`, and mining this repo's history
for bug PRs would spoil Pass 6's planted-bug check. It also needs v2.1.346+ (we have 2.1.336).

## Trigger tests (2026-12-15)

`claude plugin eval` (Claude Code 2.1.336), 15 cases in `plugins/sdlc/evals/` from the case table above, plus
`retro-not-auto`. Each case: `prompt.md` + one `tool_used` grader on `Skill` matching the skill name. "Should fire":
`sdlc:<skill>` called at least once. "Should not": no sdlc skill called (`min: 0`, `max: 0`), so a built-in skill
doesn't count against our descriptions. Martin had Claude create the first case with `init --bare` step by step, to see
the layout. Docs differences from the earlier notes: the grader's `input_match` matches the skill name, and
`--ablation none` is needed (by default `Skill` graders don't count toward the score, because a no-plugin baseline run is added).

Result: **15/15 cases, 3/3 runs each** (45 runs, 7.6 min, $4.82). The descriptions sort these prompts right with only
the plugin loaded (no CLAUDE.md, repo or memory). Not shown: what a skill does after it fires (the temp workspace has
no issue or work item; that's the trial), or real phrasing we didn't write. A misfire in the trial becomes a new case.
Run output (`evals/results/`) is ignored; how to run is in the plugin README.

Next: the phase indicator (below), then the plugin trial.

## Phase indicator: design (2026-12-15)

Docs check by `claude-code-guide` (hooks, statusline, plugin components, desktop, desktop-wsl, mods), then live tests.

- **Earlier findings hold.** No hook output sets the session title; a plugin can't ship a `statusLine`; mods don't run
  in WSL desktop sessions. The WSL page says "Plugins: not available in WSL sessions", yet this plugin runs here, so it
  probably means the app's plugin UI and mods.
- **Martin's challenge:** the app drives the same `claude` in WSL, so why would only the app have a title tool? Tested:
  a plain `claude -p` from the shell has no `mcp__ccd*` tools and no title tool; the app connects them to its own
  sessions. Calling `/rename` through the Skill tool is refused ("a UI command, not a skill").
- **Status line and `bin/`:** a `statusLine` command does *not* get the plugin's `bin/` on its PATH (tmux test with a
  throwaway plugin: `not found`).
- **Session title:** the app's `set_session_title` works on its own session. Taking over a title Martin had set asked
  him once; renaming the title Claude had set didn't ask again.
- **Existing status lines** (Martin): don't assume ccstatusline; a project `statusLine` would *replace* the user's,
  not add to it.

Decisions (Martin), both in the plugin:

1. **Phase rule:** the branch's work item (`docs/work/<issue#>-*`), the first of `intent → spec → plan` that is missing
   or not `Status: approved`; then `build` (no `verify.md`), `verify` (draft), `review` (no "Approved for merge" in
   `review.md`), `done`. Label `[<phase>] #<issue> <slug>`. No `gh` call, so the status line stays fast.
2. **Title prefix (desktop):** a hook works out the phase at session start and after a work-item file is written, and
   when it changes asks Claude to set the title to the label. One approval at most per session (none for a title the
   app generated). Silent where there's no title tool.
3. **Status line:** `sdlc-statusline` in the plugin; the SessionStart hook writes a stub at the fixed path
   `${CLAUDE_PLUGIN_DATA}/sdlc-statusline` that runs it (an installed plugin's folder changes with each version).
   `/sdlc:setup` asks first. No status line: point it at the stub. An existing one: ask whether to touch it at all;
   if yes, chain (run the user's command, then append the phase), or a tool's own widget where setup recognises it
   (ccstatusline: `custom-command`). Do it, or show the steps.

## Phase indicator: build and live check (2026-12-15)

Built on `pass4/plugin`: `hooks/phase.py` (the rule), `hooks/phase_title.py` (title), `bin/sdlc-statusline` and its
stub (status line), setup step 8. Hook tests cover each. Live check on a throwaway branch `99-phase-check` (deleted
afterwards), Martin as a developer using the plugin, in new desktop sessions and a WSL terminal:

| Check | First result | Fix |
|---|---|---|
| Title at session start | set only because Martin's first message asked; Claude called it a miss. The SessionStart note comes before any turn | the note comes from a `UserPromptSubmit` hook instead, "first, before anything else". Rechecked: set unprompted on "what is 2 + 2?" |
| Title after approval | the session approved the intent with `sed`: the hook (Edit/Write/git only) didn't fire, and Claude renamed it by hand and said so | the hook checks after every Bash call (silent unless the label changed). Rechecked: a `printf` spec moved the title to `[plan]` |
| Title prompts | none for a title the app or Claude set | — |
| Setup step 8 in a terminal | found ccstatusline in user settings, asked, wrote the chain to `.claude/settings.local.json` | — |
| Status line look | phase 1 column off, brighter than ccstatusline's greys | dimmed; indent copied from the user's line. Then Martin: phase on top. Still 1 off: Claude Code trims the output's start, no-break spaces too, so a colour reset goes first (seen in a tmux render) |
| Gap above the bars | the phase touches the block glyphs | an empty row or a no-break-space row is dropped by Claude Code; Martin kept it on top as is |

Also found: the .NET `.gitignore` line `[Bb]in/` hid the new `bin/` script (the other two had been force-added); an
exception for `plugins/sdlc/bin/` now keeps them tracked. A skill's text gets `${CLAUDE_PLUGIN_DATA}` filled in with
the real path (tested), so setup writes an absolute stub path.

Next: the plugin trial (F4 and #37).

## Setup checks (2026-12-15)

`/sdlc:setup check` on this repo (Martin as maintainer): 0 items to fix here. It ran with the skill text this session
had loaded at its start, without the new status-line step: an open session keeps the skills it loaded (the README
said so; now it says to test an edited skill in a new session). Three false drifts in the skill, fixed: the
template's header comment counted as a difference; GitHub's own default fields in the live ruleset counted as drift
(now compared by what it enforces; the name is cosmetic); the review check was looked for on `main`'s latest commit,
where it never runs (now on the latest PR into `main`).

`/sdlc:setup` on a throwaway Python project (a CLI shopping list, `unittest`, commands in its README, no GitHub
remote), Martin as a developer adopting the plugin, in a terminal with `--plugin-dir`. It worked end to end: commands
taken from the README over the pytest default and timed, a `sdlc-setup` branch first, the GitHub part skipped with a
reason, `app` and the formatter left out with reasons, CLAUDE.md and the product docs drafted from the code (it found
three CLI rough edges and suggested issues instead of fixing them), the status line chained in local settings, one
commit. Fixed in the skill afterwards:
- **Questions assumed the terms** (Martin: "sealed paths" asked in one line, the profile and settings shown as bare
  JSON). Setup now explains each setting in plain words before asking, from a "What the settings mean" list.
- **The stub path came from the `--plugin-dir` session** (`…/data/sdlc-inline/`); a normal session keeps its stub in
  another folder, so this one would go stale. Setup now says so and offers the step in a normal session.

## PR #42 (2026-12-16)

`pass4/plugin` → PR #42. Reviews before it: `sdlc:code-reviewer` on 6f8d08c (hooks, scripts, settings), a second one on
the skills, agents, README and evals, then on ea405f8 (one regression: the narrower `git branch` allow rules blocked
the skills' branch search, fixed in 324bc16) and on 324bc16 (no problems; git refuses `-D` with `--no-merged`, tested).
Checks green: `build-and-test`, `hook-tests`, `claude-review` (no issues). Approved for merge by Martin on 2026-12-16
(in chat).

## Plugin trial on #6 CSV export (2026-12-20)

One full work item with the installed plugin, tutor mode off in the trial session, and a tutoring session beside it
that only read and answered (from its notes). Process ideas from it are in `docs/process-log.md`, dated 2026-12-20.

**Outcome.** #6 is done: PR #43 merged on 2026-12-20 at 16:13 UTC as `133637b`, pinned to the approved head `26063fc`
after the checks passed on it again; the PR closed issue #6; local `main` pulled; branch `6-csv-export` kept. The
session title went from `[intent]` to `[done] #6 csv-export`.

**What the trial showed**
- **Phase indicator.** The title didn't change at the first prompt: with no branch or work-item folder yet the label is
  empty, by design. It changed once `intent.md` was written on `6-csv-export`, then at every stage. Two snags, both in
  the process log: it jumps to the next stage at approval, and a `Status: re-approved` line kept it at `[verify]` until
  the line went back to the standard form.
- **"continue" instead of the typed command.** A plain "continue" after the spec approval started `sdlc:plan-work`
  (the stage skills can be started by Claude, and their descriptions cover "continue a work item whose … is
  approved"). It also worked at plan → build, which has no skill and relies on the always-on instructions.
- **Build.** `sdlc:test-writer` wrote 20 tests (15 service, 5 page), red for the right reasons; they were committed on
  their own (`e3f758e`, tests and stubs only), then code (`3b61691`) and product docs (`65492c0`) in the same turn. The
  main session changed one of the test writer's tests in the code commit (a bUnit position check) and said so in the
  commit and its summary.
- **Verify.** A real-browser smoke test on throwaway data, checked byte for byte; Claude said it couldn't open a
  spreadsheet and recorded the check as Martin's, "not seen by Claude".
- **Review.** A fresh `sdlc:code-reviewer` found 3 things (1 fixed, 1 waived, 1 rejected); the fix sent verify back
  for re-approval and a second fresh review, as the rules say. The reviewer subagent starts with no conversation, so a
  long main session doesn't reach it; the main session still triages, so Martin's decisions are the check there.
- **PR checks.** One background `sdlc-pr-status` per push; once it exited early (process log), and the trial session
  started a second one.

**Martin's decisions**
- Keep `[review]` as the label from the code review through the PR to the merge.
- Gates: two replies, **Approve** and **Approve and start <next stage>** (may still be reconsidered).
- Support teams in the plugin (setup asks how many human approvals a PR needs; the ruleset enforces it; review-work
  waits for them) together with the other findings, at the retro after this trial. Then a new trial pass to test all
  of it, ideally with a friend's GitHub account as the second team member.

**Lessons**
- Clearing context between stages loses nothing that counts: the work-item files are the memory. Nothing prompts it
  yet, though.
- A rule that a script parses (the status line) needs exactly one form, written down, and a parser that tolerates the
  likely slip.

## Retro after the trial, PR #45 (2026-12-20)

`/sdlc:retro` over 2026-12-11 to 2026-12-20; record `docs/retros/2026-12-20.md` (15 suggestions: 12 accepted, one
of them from Martin's own answer, and 3 changed by Martin; team review gets its own design next). Reviews: `sdlc:code-reviewer` on
c051576 (3 fixed, 1 waived), on 0797b96 (one cosmetic nit waived). Checks green on 4224942: `build-and-test`,
`hook-tests`, `claude-review` (no issues). Trigger evals: 18 cases, all pass.
Approved for merge by Martin on 2026-12-20 (in chat)

## Team review support, PR #46 (2026-12-20/21)

The retro's row 1 (process log "Team setups"): a design session of its own, started from the tutoring session as a
sub-session, tutor mode on. Design first, one question at a time, then the build on `team-review` once Martin approved
the design. GitHub's docs were checked before relying on them: rulesets (`required_approving_review_count`,
`dismiss_stale_reviews_on_push`, `require_last_push_approval`), approving reviews ("Pull request authors cannot
approve their own pull requests"; only people with write access count), team review auto-assignment (organizations
only), `gh pr edit --add-reviewer`, `gh pr merge --match-head-commit`.

**Outcome.** PR #46 merged on 2026-12-21 at 09:46 UTC as `4158a20`, pinned to the approved head `664a061`; plugin
version 0.2.0 → 0.3.0; the process-log line removed; local `main` pulled; branch `team-review` kept. This repo stays
solo: its profile has no `requiredApprovals`, and the live ruleset is unchanged. **The team flow is untested live:**
no PR here has had a human review yet, so the `gh pr view --json reviews` shape (`state`, `commit.oid`) and the whole
request → approve → merge path are first tried in trial pass 2, with a second GitHub account.

**What was built**
- Profile keys `github.requiredApprovals` (a number, 0 or more; missing or 0 = solo, as before) and `github.reviewers`.
- Setup asks both and explains them; the ruleset template takes `{{requiredApprovals}}` and `{{lastPushApproval}}`;
  check mode compares them.
- review-work, team mode: `Merge approval: on GitHub, <n> required, requested from <who> on <date>` in `review.md`,
  pushed before `gh pr edit --add-reviewer`, then stop. On "continue" it counts each reviewer's newest review that
  isn't a plain comment, on the head commit; then Martin's "merge" and `gh pr merge --merge --match-head-commit`.
  Nothing is pushed after an approval; a fix updates `review.md` in the same push and re-requests.
- `phase.py`: `[approval]` while the GitHub line is there and the branch isn't merged; `done` = the solo line, or the
  GitHub line plus the branch's tip in `origin/<default>` (local refs only, no network). Hook tests
  `team_phase_cases`, and the ruleset template filled for 0 and 2 approvals.

**Reviews.** Four fresh `sdlc:code-reviewer` runs, no bugs in any; Martin decided each suggestion.
- On `dda47a3` (5): fixed: count approvals on the head instead of trusting `reviewDecision` (empty without a ruleset,
  e.g. a private repo on the free plan) and say team mode wants the ruleset; `review.md` updated in the same push as a
  fix; a test for a fresh branch off a merged item; the PR text names the resolved process-log line. The wording for
  2+ approvals was covered by the first fix.
- On `90233ec` (6): fixed: read `reviews` (`latestReviews` keeps only each reviewer's newest review, so a comment
  after an approval could hide it); a README note that a squash done by hand leaves `[approval]`; "a number, 0 or
  more". Waived: the count doesn't check write access (GitHub refuses such a merge visibly), with a line to show
  GitHub's reason and stop. The process-log removal was already decided.
- On `dd9b884` (4): fixed: a dismissed approval, or one on an older commit, counts as none. The version string was
  checked (only `plugin.json`); a stale `origin/<default>` until the next fetch is documented and accepted.
- On `664a061`: no findings.

Checks green on `664a061`: `build-and-test`, `hook-tests`, `claude-review` ("No issues found"). `claude plugin
validate` passed.
Approved for merge by Martin on 2026-12-21 (in chat)

**Martin's answers to the design questions**
1. Where the approval count lives: a profile key (not read from the live ruleset each time).
2. Ruleset strictness with 1+ approvals: last-push approval (not stale dismissal).
3. Reviewers: a list in the profile. Before deciding, Martin asked whether it holds for teams of 1 to 10 and when the
   choice is made; the answer gave the key its meaning: "requested on every PR", chosen at setup, not "the whole
   team" (everyone, a few defaults, an org team with GitHub's auto-assignment, or empty to ask each time).
4. Who merges after the approval: Martin's go-ahead in chat, then Claude merges (not GitHub auto-merge, not the
   reviewer).
5. "Done" for `phase.py`: as proposed, with the `[approval]` phase.
- In triage, Martin's own wording: "a number, 0 or more", not "a whole number" ("that it's not real or complex number
  is obvious").

**Lessons**
- Where GitHub keeps the approval, the file records the intent beforehand, not the approval afterwards: with
  last-push approval, any push after an approval undoes it.
- GitHub's summary fields depend on configuration: `reviewDecision` is empty unless a rule requires reviews, and
  `latestReviews` keeps one review per person. Count from the raw `reviews`; the first review caught it.
- Asking "would this work for N people?" turned a vague key into a defined one. A design question is worth testing
  against the sizes and setups it must cover, not just the case at hand.
- Each fix outside `docs/` needs a fresh review before the PR (the hook), so small prose fixes cost four review
  rounds here; they stayed small, and each round found less.
- A sub-session shares the checkout: it doesn't switch branches on its own, only when Martin asks (he did, after the
  merge).

PR #47 (these notes, the trial pass 2 plan entry, a process-log line): `sdlc:code-reviewer` on 055846b, no findings;
checks green on 055846b.
Approved for merge by Martin on 2026-12-21 (in chat)

## Trial pass 2 prep: setup's ruleset order, PR #48 (2026-12-21)

Planning trial pass 2 here showed that switching to team mode would make the friend approve setup's own ruleset PR
(setup applied the ruleset live before committing its copy). Martin asked why setup couldn't do it all while solo; it
could, so setup was fixed first (sdlc 0.3.1): tighten after the PR merges, loosen before it is opened. Issue #44 was
chosen for the trial (Martin: "this is not about the complexity of the issue, but about the review flow"). Martin chose
to fix every reviewer suggestion rather than defer any ("that's just pushing problem forward"), to see where it goes:
26 fresh `sdlc:code-reviewer` rounds until one found nothing; no bugs after the early rounds. Logged for the retro.
Checks green on 9699d5e.
Approved for merge by Martin on 2026-12-21 (in chat)

## Trial pass 2, as a team of two: #44 (2026-12-21/22)

Martin as the author, `sais15` as the reviewer on GitHub, sdlc 0.3.1; tutor mode off in the trial sessions, and a
tutoring session beside them that only read and answered (from its notes, checked against GitHub and the session
transcripts). Times are UTC. Process ideas from it are in `docs/process-log.md`, dated 2026-12-21 and 2026-12-22.

**Outcome.** #44 is done: PR #50 merged on 2026-12-22 at 14:35 as `59db55f`, pinned to the approved head `8d7d0bf`;
issue closed, local `main` pulled, branch `44-vulnerable-package` kept. The team flow has now run live from end to end,
and so has the switch into team mode and back.

**What the trial showed**
- **Solo → team.** Setup's PR #49 merged solo at 12:18:51 on 2026-12-21; the live ruleset was tightened at 12:19:50. The
  order from PR #48 worked on its first real run: the PR that records the rule didn't need the rule's approval.
- **Restart.** The first attempt was set aside at the plan gate, because Martin wasn't sure of having followed the
  title changes. Everything was still local, so it cost nothing: the plan draft was committed, the branch renamed to
  `trial2-first-attempt` (the plugin searches for `44-*`), and a new session started from `/sdlc:intent 44`. At
  Martin's request the tutoring session did this, the one exception to its read-only rule.
- **Review round, on purpose.** The request planned beforehand (a comment on why the package reference is there and
  when it can go) no longer fitted, because the build had already written one. `sais15` asked instead for the full
  advisory link and a way to check bUnit's version, as an inline comment with **Request changes**. On "continue" the
  trial session found the inline comment, tried the obvious command and found that it misleads, and proposed a wording
  that works.
- **Its cost.** That one XML comment took two rounds of verify, approval and fresh review, since the review of the
  first fix suggested more wording; the last review's only suggestion was waived (process log).
- **Approval.** The first request went out on 2026-12-21 at 18:11, changes were requested on 2026-12-22 at 14:08, the
  review was requested again at 14:20 and approved at 14:34, on the last commit. Nothing was pushed after the approval,
  and the merge was pinned to that commit. Counting from the raw `reviews` worked with both states.
- **On the reviewer's side.** After requesting changes, `sais15` couldn't find Approve on the PR's conversation page and
  asked if it was "Close pull request". It's under **Files changed**.
- **Phase indicator.** Two problems (process log). The title of a stage with a file of its own (all but the build)
  appears only when that file is saved, so during plan mode it still says `[spec ✓]`. And after the merge it stayed at
  `[approval]`: the merge became visible locally only with the pull, and by then the session was on `main`, where the
  hook finds no work item.
- **Team → solo.** The first `/sdlc:setup` found nothing to do: the profile's value of 1 answered its own question. Told
  to go back to solo, it loosened the live ruleset at 14:43:49, then opened PR #51 (14:45:15), which merged with no
  approval at 14:46:30. The live ruleset and its file agree.

**Martin's decisions**
- The title should show a stage as soon as its skill starts (Martin's idea, from finding the plan stage the most
  jarring). Agreed limit: a started skill only moves the title forward to the stage that is due next; where the files
  disagree, the files win.
- When there is nothing to set up, setup should say how to change a setting with an argument (Martin's idea).
- Order from here: notes, retro, build, then another trial, solo this time, to check that the changes work.

**Lessons**
- A label worked out from files says what is finished, not what is being worked on. For a user watching a session, the
  second is what counts.
- A check that depends on the current branch goes blind at the step that leaves the branch, here the merge.
- "It asks only what it can't find out" makes a tool quiet on a re-run, and hides how to change what it found.
- A review request scripted beforehand can be overtaken by the work. Check it against the PR before asking for it.

PR #52 (these notes, three process-log lines, the plan's "Done" note): `sdlc:code-reviewer` on 9174e25, one correction
and wording, all applied; checks green on 3b750a9.
Approved for merge by Martin on 2026-12-22 (in chat)

## Retro after trial pass 2, PR #53 (2026-12-22)

`/sdlc:retro` over 2026-12-20 to 2026-12-22; record `docs/retros/2026-12-22.md` (12 suggestions: 11 accepted, one
rejected by Martin; one memory promoted to the plugin). Plugin version 0.3.1 → 0.4.0. Three fresh `sdlc:code-reviewer`
rounds under the new stopping rule: three real problems, then two small ones, then none. Checks green on 35020e4:
`build-and-test`, `hook-tests`, `claude-review` (no issues). Next: a solo trial, to try the changes live.
Approved for merge by Martin on 2026-12-22 (in chat)

## Before trial pass 3: fixes in one go, PR #54 (2026-12-22)

Martin wanted no more circles of trial, PR and trial: every known problem fixed first, one by one, then one last trial.
sdlc 0.4.1, merged as `be77c00`. Four known points (every push reviewed by `claude-review`; the title back to `[review]`
after a review fix; `[intent] #n` as soon as intent starts; `/sdlc:setup` with nothing to do shows the settings first,
because Martin overlooked them under a long table), then what a read-through of the whole plugin and four code reviews
found, mostly in `review-work`: when to ask for the merge approval, and where to resume after `/clear`.
- **Title and status line** had separate logic for the start of intent and for the time after the merge: they differed in
  7 of 20 steps. Martin: it's one feature, so it must be one trigger. Now both use `advance()` in `phase.py`, and a test
  compares them after every step.

## Trial pass 3, solo: #37 (2026-12-22/23)

One trial session in the app, an idle terminal beside it for the status line, and the tutoring session, which only read
and answered. PR #55, merged as `166a098` on 2026-12-23. Times are local.

**What worked**
- **Title and status line** changed together, at once, at every stage, also in the idle terminal: before `spec.md`
  existed, before plan mode came on, and after Approve, `/clear` and "continue" at the verify gate. After the merge: `[done]`.
- **Review order.** Four findings (docs and test gaps, no bugs), decided one by one and fixed together; the second
  review found nothing; `verify.md` was approved again once, at the end. The title said `[verify]` for half a minute
  meanwhile, rightly. `review.md` existed from the first finding on.
- **`claude-review` on every push:** two pushes to PR #55 (`29e31e3`, `da357fb`), a review of each.
- **`/sdlc:setup`** with nothing to do: one line, the settings, a pointer to the full check. Martin: fine.

**What broke: `claude-review`, by PR #54.** It let Claude run one `gh api` command, but the project's `ask` rule for
`gh api` wins over `--allowedTools`, and nobody can answer on GitHub. The check failed twice on #55. The trial session
found the cause by running the prompt locally, and fixed it in PR #56 (0.4.2). PR #54 had tested the command alone, not the
prompt, and a PR that changes the workflow can't test it.

**The Stop hook held the wrong session.** It stopped the tutoring session five times in a row over the trial's red tests:
it looked at the folder, not at who changed the code.

## The closing PR (2026-12-23)

sdlc 0.4.3. Martin agreed to each point.
- **Stop hook:** holds only a session that changed code itself (`code_changes.py`).
- **`claude-review` never found anything:** "No issues found" on all 36 PRs it commented on. Martin asked whether Sonnet was
  too weak, and then why Opus never ran although the plugin's instructions name it for bugs. The second question led to the
  cause: Sonnet, the main model, skipped the plugin's agents and read the diff alone. It had the tool and never tried.
  Tested locally on PR 12 as it was before the timer fix, twice per variant, with nothing posted:

  | Variant | Agents started | Findings | Time | Cost at API prices |
  |---|---|---|---|---|
  | As it was | 0, 0 | 1, 0 | 14–23 s | $0.19–0.22 |
  | Prompt says the agents are required | 10, 10 | 2, 3 | 108–118 s | $1.21–1.40 |
  | Opus as the main model, old prompt | 11, 6 | 2, 1 | 110–156 s | $1.70–2.23 |

  The second one is in now. The known timer race was noticed by agents in all four runs with agents and dropped each
  time as too narrow, so it stays a second look; `sdlc:code-reviewer` is the thorough one.
- **Two bugs from that test**, still in the app: #57 (midnight refresh when the clocks change), #58 (the Add button's cursor).
- **Process log:** all four open lines closed. Later pushes: reviewed, see above. Workflow changes: a rule in
  `plugins/sdlc/rules/github.md` (run the prompt locally first). Light reviews: this fix. The `sessionTitle` output:
  dropped (Martin), because the title works as it is.

**Lessons**
- A check that never finds anything needs a look at how it works, not only at its colour. This one was green for
  almost three weeks.
- Instructions name the agents, but the model decides whether to start them. The log shows which models ran.
- Test what will run, the whole prompt with the project's settings, not the one command that changed.
- Two sessions in one folder share its files, not their tasks: a hook has to know whose change it looks at.
- Two outputs of one feature need one piece of logic. Tests that check each alone don't show that they differ.
