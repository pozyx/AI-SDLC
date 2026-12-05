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
