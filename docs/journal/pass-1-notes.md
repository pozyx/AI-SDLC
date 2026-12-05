# Pass 1: raw notes (input for pass-1.md)

## Usage at the start of Pass 1 (2026-12-04)

Shared account limits: these also count Martin's other Claude use, so treat them as a rough guide.
- 5-hour limit: 8% (resets 10:00 PM)
- Weekly, all models: 9% (resets Mon 4:00 PM)

This session only, so these can be relied on:
- Cost $0.30, API time 17s, active 20s, model Opus 5.5 (100%), cache hit 90%
- Tokens: input 10, output 1.6K, cache read 256.1K, cache write 27.3K

Breakdown over the last 24h (this machine only, overlapping measures):
- 98% came from subagent-heavy sessions; 55% ran above 150K context; 30% always-on context
- MCP "Progress" 29%, `claude-code-guide` subagent 5%, `/init` 2%, MCP "Pull requests" 2%

Observation: "subagent-heavy" and "above 150K context" are new compared with Pass 0. That's the
Pass 0 session (long, with docs lookups through `claude-code-guide`). Context hygiene in this pass
should show up here.

## Is plan mode still recommended? (2026-12-05)

Martin's question before the plan gate: he'd read that plan mode is obsolete, and at work he skips it
because exploring often means running commands (e.g. reading server logs).

What we found:
- **Official docs:** still current, not deprecated. "Plan mode tells Claude to research and propose
  changes without making them. Claude reads files, runs shell commands to explore, and writes a plan,
  but does not edit your source." (code.claude.com/docs/en/permission-modes). Ultraplan was removed;
  plan mode is named as its replacement.
- **Shell in plan mode:** built-in read-only commands run; anything else prompts for approval, or goes
  through the auto-mode classifier if that's available. So log checks are possible, just not silent.
- **Anthropic people (not official guidance, mostly reported second-hand):** Thariq (Claude Code team)
  posted on 2026-09-23 that the team is thinking of killing plan mode and using Shift+Tab for effort
  levels, with "I don't think the models need plan mode anymore". Boris Cherny started most sessions in
  plan mode early in 2026, and later reportedly preferred auto mode, while saying the written plan
  itself can still be valuable.
- **Permission or behaviour?** Both: it blocks edits *and* tells Claude to research and write a plan,
  then asks for approval (with an option to continue in auto mode or with manual approval).
- Decision: use it in Pass 1 anyway (the plan is a gate artefact here), and compare with "just ask for
  a plan" in a later pass.

## Manual check showed the old app (2026-12-05)

Martin's first manual check of F1 showed the v0 app: a `dotnet run` started at 08:35 was still serving
port 5262 with the old code in memory; `dotnet build` replaces files on disk but a running process never
reloads them. Martin (used to Angular's `ng serve`) expected live updates.
Lesson fed back: CLAUDE.md now lists `dotnet watch` (hot reload, auto-restart on rude edits) as the
everyday command, `dotnet run` as a one-off start.

## B3 caught at the review gate (2026-12-05)

After the manual check, Martin asked whether the midnight boundary was tested, and whether a page left
open overnight would update. Neither was specified or tested. We went back up the loop: spec amendment
(AC10–AC12) → plan amendment → tests first. The AC10 tests failed before any code change (a task due
today showed as overdue at 12:00 and 23:59): this was **B3**, which Claude had written into F1 on
purpose as the practice plan asks. Martin chose to fix it now rather than ship a known bug to `main`.

Consequences to handle later:
- **Pass 5** loses its B3 issue → `@claude` → PR exercise; it needs another bug (decide in the Pass 1 journal).
- The sealed answer key (`docs/.answers/`) still describes B3 as present; update it without Martin reading it.
- Lesson: date rules need a "today" and a "just after midnight" case in the spec, not only yesterday/tomorrow.

## New stage: Verify (2026-12-05)

Martin asked Claude to test the app itself in Chrome. Claude ran a second instance on port 5299 with a
throwaway DB and drove it through the Chrome DevTools MCP: 11 steps, all pass (`docs/work/3-due-dates/verify.md`).
First attempt failed with 500s: `--no-launch-profile` means Production, where dev static assets aren't served.
Martin's call: make **Verify** a formal stage between Build and PR. Fed back into: plan §5, the
`verify.md` template, and `.claude/rules/work-items.md` (incl. "never use todos.db").

## Claude review of PR #12 (2026-12-05)

- `claude-review` posted "No issues found. Checked for bugs and CLAUDE.md compliance." The run log shows
  Sonnet 5.5, **4 turns, 13 s, $0.08** for a ~400-line diff. The `code-review` plugin reports only
  high-confidence findings: "no issues" means "nothing obvious", not "verified". The Pass 0 worry
  about silence is settled: with `--comment` it always posts.
- Claude in this session (Opus) found a race the review missed: the midnight timer callback could re-arm
  after `Dispose()`. Martin chose to have `@claude` fix it from a PR comment (the Pass 1 practice item).

## `@claude` on a PR: three walls, one after another (2026-12-05)

1. **Push denied (403).** `claude.yml` (generated in Pass 0) had `contents/pull-requests/issues: read`;
   the action's setup docs use `write`. Fixed in PR #13. Workflows for comment events run **from `main`**,
   so the fix had to be merged before `@claude` could try again. `claude-review` skipped itself on #13
   (workflow change), so Martin's own read of the 3-line diff was the only review.
2. **Runs held: `action_required`.** On a public repo, GitHub holds workflow runs triggered by a
   first-time contributor until a maintainer clicks "Approve and run"; `claude[bot]` counts as one.
   "First-time" is defined by *merged* work, so after #12 merges this should stop (to be observed in a
   later pass; the stricter setting "all outside collaborators" would keep asking).
3. **Review refused the bot.** `claude-code-action` fails when the event's actor is a bot:
   "Workflow initiated by non-human actor: github-actions (type: Bot). Add bot to allowed_bots list".
   So every `@claude` push makes the required `claude-review` check red until a human pushes again.

Other facts: the GitHub-side `@claude` runs on Sonnet 5.5 (commit trailer), costs cents, and took 35–43 s.
Its commit is authored by `claude[bot]`, co-authored by Martin. It stated its own limits (not atomic, no test).

## Claude's own slip (2026-12-05)

Claude said it was watching the checks in the background, but its wait loop only ended when everything
passed, so it missed a failure; Martin noticed first. Lesson: a watcher must end on every terminal state
(pass, fail, cancelled), not only on success. Candidate for a hook or skill in Pass 4.
- The re-run of `claude-review` after the `review.md` push was green in 7 s / 3 turns and posted nothing.
  Most likely the `code-review` plugin skips PRs it has already commented on, so `@claude`'s commit was
  never AI-reviewed. A green required check ≠ a review, again (cf. workflow-change skips). Pass 2/3:
  decide whether the review should run on every push.

## Merging from the conversation? (2026-12-05)

Martin asked whether he could merge from the session instead of the GitHub web UI. Yes: `gh pr merge`
(or the app's merge action), and the ruleset still enforces the required checks. The gate is *who decides*,
not where the click happens. Project settings already have `Bash(gh pr merge *)` and `Bash(git push *)`
under `ask`. Docs check: in **auto** mode, content-scoped `ask` rules "fall back to a permission prompt"
(code.claude.com/docs/en/permission-modes), so they're a real human checkpoint, not left to the classifier.
Martin wasn't sure whether he'd seen push prompts; the docs say he should have.
Merged #12 at 19:40; #3 closed by "Closes #3".

## Martin's questions at the end of the pass (2026-12-05)

- **Subagents: who decides?** Claude does, per task; plan mode's injected workflow pushes for Explore/Plan
  agents, Claude skipped them on this small repo. Martin pushed back on "avoid subagents to save usage":
  right, it depends. Big output needed only as a gist (docs lookups) is cheaper in a subagent, because the
  bulk isn't re-sent on every later turn; small lookups are cheaper directly. Fed back: a CLAUDE.md line.
- **Plan gate inconsistent:** plan mode may only write its own file, in `~/.claude/plans/` with a random
  name, outside the repo; the approval button both approved and started the build, and Claude stamped
  "approved" itself. Fed back: `plansDirectory: docs/work/.plans` (git-ignored) in project settings, and a
  rule in `.claude/rules/work-items.md`: the button only leaves plan mode; Claude saves `plan.md` as draft
  and stops until Martin signs it. Docs: `plansDirectory` is a path relative to the project root and must
  stay inside it (read via a summarising fetch, not verbatim); Ctrl+G opens the plan in the editor;
  exit options "Yes, and use auto mode" / "Yes, manually approve edits" / "No, keep planning".
  **To verify in Pass 2:** the draft really appears in `docs/work/.plans/`.
- **Review lives on GitHub, not in the repo:** Martin's comment: he relies on the repo as the one source,
  but review comments sit on the PR, and `review.md` came afterwards as a report. Discussed: inputs
  (intent/spec/plan) are approved as documents; a review is a conversation anchored to diff lines, so it
  belongs on the PR, and `review.md` is the repo's ledger of *decisions* (fixed/waived/why), which is what
  Martin approves, not the reviewer's text. Idea for Pass 4: a skill that pulls PR review comments into
  `review.md` as rows (pull, not a bot committing to the PR). No change now.
- **`@claude` vs the local session:** Martin found it inconsistent to prompt an agent through a PR comment
  when he normally works in Claude Code. Discussed: two runtimes for two situations. Local session = the
  author driving the change (full context, verify in a browser, sees every step, own permissions).
  `@claude` = someone *not* at the workstation, or work that should happen without anyone there
  (a reviewer or non-developer on the PR, a phone, issue → PR overnight in Pass 5). Rule of thumb:
  reviewers comment in plain words; the author's local Claude addresses them ("address the review
  comments on #N"), so the author keeps one interface. `@claude` was used here because the plan asked
  for it. Costs seen: Sonnet by default, no browser verify, three permission walls, the review skip, and
  the local branch must be pulled (two writers on one branch).
- **Solo vs team:** Martin's model is right: author ≠ approver; author (usually) merges after approval.
  What would change: ruleset requires ≥1 approval (impossible solo), optionally CODEOWNERS, "dismiss stale
  approvals" and "require approval of the most recent push" (then every `@claude` or author push after
  approval needs a new approval); the human reviewer reads the AI review + `review.md` and focuses on
  design/intent; intent/spec sign-off moves from "Martin edits Status" to someone else's approval
  (e.g. a spec PR or the issue). Candidate topic for Pass 6's guide: "the same loop in a team".
- **Can Claude approve a PR?** Not in this repo. In general, yes: **Claude Approvals** (Team/Enterprise
  only, policy file `.claude/approvals.yml`) lets Claude's App approve per rule (`claude: approves`), and
  GitHub can count that as a required approval, so a PR can merge with only its author looking if the
  policy says so. A policy decides per path how many *people* must approve (e.g. `.github/**` always a
  person). Also, GitHub's repo setting "Allow GitHub Actions to create and approve pull requests" (off by
  default) is the other door. Lesson: "a human approves" is a policy choice you must configure and keep.
- **Two kinds of gates:** document gates (intent/spec/plan/review triage: a Status line, enforced by
  convention, weak proof of who signed, early) vs platform gates (checks, PR approval, merge: enforced
  by GitHub, strong proof, at the end). Solo works because signer = decider = builder. In a team, both
  proof and timing break (the spec reached GitHub only in the final PR, after the code). Options: gates
  on the issue; **a spec PR first** (Martin's favourite: small, scales, turns the spec gate into a
  platform gate); `CODEOWNERS` on `docs/work/**`. One issue = one PR is a default, not a rule.
  **For the blog post.**

## Rewind exercise (2026-12-05)

Martin asked for a haiku at the top of README.md (a deliberately bad turn), Claude wrote it with its edit
tool, then Martin pressed Esc Esc and restored code + conversation. Afterwards: README.md had no haiku,
and Claude had no memory of the turn (its context went straight from "send the haiku request" to
"does README still have it?"). The earlier uncommitted work (notes, plan, settings, rules) was untouched,
because it came before the rewind point. The app also re-read the instruction files, as if the session
had restarted at that point.
- Martin's view on rewind (his words, lightly edited): "I work with an agent like with people: my
  clarifications build on earlier ones, so understanding deepens. Rewinding what I said would mean
  rewinding my thinking too. I'm not sure I'd use it often, but it's good to know it exists."
  Discussed: clarifying is right when the misunderstanding is informative; rewind pays off when a turn
  *pollutes* the context (a wrong assumption the agent keeps returning to, a dead-end approach with lots
  of tool output), because an agent can't choose to forget the way a person can. Middle ground:
  "code only" keeps the conversation and undoes the edits.

## Compaction exercise (2026-12-05)

`/compact` with a focus ("Keep: Pass 1 decisions, findings, PR numbers and commits, Martin's questions
and answers, open items for Pass 2/4/5, uncommitted files for the journal PR. Drop raw tool output and docs
research details.").
- Before: 227k / 400k (57%); Messages 179.5k.
- After: 65.9k / 1m (7%); Messages 24.3k (about 7× smaller). The fixed costs (system prompt, tools,
  memory files, skills) didn't change; only the conversation shrank.
- Oddity: the window size shown changed from 400k to 1m. Same model (Opus 5.5); unclear whether the app
  switched to the 1M-context variant. To check, not a Pass 1 finding.
- The summary kept the decisions, PRs, commits and open items; the files Claude had read most recently
  were re-attached in full after compaction. The cost: nuance of earlier discussions now exists only as
  the summary (the full transcript stays on disk and can be searched if needed).
- `/compact` vs `/clear`: compact when the next work builds on this session (here: the journal);
  `/clear` (or a new session) when starting unrelated work, e.g. Pass 2. The repo files, not the
  conversation, are what carries over between passes.

## End-of-pass usage (2026-12-05, `/usage`)

- 5-hour limit: 33% (resets 23:20). Weekly, all models: 14% (start of pass: 9%, so Pass 1 ≈ 5 points
  of the weekly limit). The 5-hour window has reset during the pass, so start vs end isn't comparable.
- This session: cost $15.35 (API-equivalent; on Pro this is not billed, it's a measure), API time
  24m 50s, active 13m 4s, lines +230 / −39, 6 web searches, Opus 99% / Haiku 1%, cache hit 99%.
- Tokens (Opus 5.5): input 556, output 110.4k, cache read 36.2M, cache write 316.5k. Nearly all the
  volume is cache reads: every turn re-reads the whole context, cheaply but not for free.
- "What's using your limits" (last 24h): 74% of usage ran above 150K context; 25% is always-on context.
  Top items: a Progress MCP 13%, chrome-devtools MCP 5%, /claude-approvals skill 2%,
  claude-code-guide subagent 1%, web-fetch subagent 1%.
- Lesson: the long session was the main cost driver. The app's own tip says the same: "Longer sessions
  cost more, even when cached. Compact mid-task, and start a new session when you switch tasks." For
  Pass 2: compact at natural breaks (after spec, after build) instead of only at the end, and look at
  which MCP servers are on by default (deferred tools were ~200k of the listed context).

## Journal interview (Martin's answers, his words, lightly edited)

**Q1. What clicked?**
"I like the formalisation: what is intent, what is spec, what is plan, and how review results are
recorded. Basically, I like that there is a full audit trail of what's being done for a feature or issue.
Before, without this SDLC, it was basically an infinite conversation with Claude, and that got lost. I did
write different MD files when findings were useful for the future, but it wasn't formalised like this.
This is formalised, easy to follow and well structured. This is how I want to work."

**Q2. What confused or frustrated you?**
"What confused me is that some agent runs are executed on GitHub and some locally. After our discussion
and my clarifying questions, I now understand the difference and how to use them. All my work as a
developer would be with Claude locally. Contributors and others commenting, who don't have my context and
don't even need Claude, can trigger agent actions on the GitHub server. It was a bit unclear, probably
because I'm doing this exercise alone, pretending to be a team, so I play several people's roles."

**Q3. What would you do differently?**
"Maybe trigger a real review: so far all review results were fine. We'll do that in future passes (I know
it's difficult, and it's maybe not that important).
And a suggestion for the tutor, if you did this for anyone else: say every time, 'You're a single person
in this exercise, but imagine a team. What you're about to do now would be done by another person (role).'
Then it's clear I'm practising different personas, and some questions wouldn't need asking."
- Fed back: a "name the role" line in docs/claude/tutor-mode.md. The real review is already planned
  (Pass 2 review conversation, B4 in Pass 4).

**Q4. What would you tell a colleague?**
"Definitely start looking at this. You probably use AI to develop already, and I did before as well. But
formalising it with a well-described, structured workflow makes delivery easier and more efficient, and
it's also audited and transparent."

## The sealed answer key blocks writes too (2026-12-05)

Claude tried to add `docs/.answers/status-updates.md` (B3 fixed) without reading the key. Refused:
"File is covered by a Read deny rule ... cannot be written". So `Read(./docs/.answers/**)` also blocks
Claude's Write/Edit tools on those paths (the key was written in Pass 0 *before* the rule was added).
Martin created the file himself from a heredoc Claude gave him. Bash (`cat >`) would still get through:
the known gap that Pass 2's hooks are meant to close; Claude didn't use it.
Consequence for **Pass 4 (B4)**: "Claude adds B4 to the key when planting" can't work as written, and
Martin can't type it without learning where B4 is. Decide in Pass 4, e.g. Martin lifts the deny line
for one step without looking at what's written, or a separate write-only drop folder.
