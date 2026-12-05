# Pass 2: B1 (counter bug), a bug-fix loop with guardrails

**Date:** 2026-12-05 · **Raw notes:** [pass-2-notes.md](pass-2-notes.md) ·
**Work item:** [docs/work/1-remaining-counter/](../work/1-remaining-counter/) ·
**PR:** [#19](https://github.com/pozyx/AI-SDLC/pull/19), approved for merge by Martin on 2026-12-05 (in chat)

## What was done

| Stage | Result |
|---|---|
| Hooks | Five hooks in `.claude/settings.json`, Python in `.claude/hooks/`, PR [#16](https://github.com/pozyx/AI-SDLC/pull/16). Each triggered on purpose (below). `test_hooks.py`: 41 regression cases |
| Intent → spec | Short, as a bug should be: one rule ("open tasks, same as a reload"), 3 edge cases, AC1–AC4 |
| Plan (plan mode) | Key finding: the service already counted right; the page kept its own tally. So a service test can't go red: Martin chose a **bUnit page test** (new test dependency) |
| Reproduce first | 5 page tests over a real in-memory SQLite DB. Red as predicted: AC1 showed 1 (not 2), AC3 showed **−1**, AC4 showed 0; 3 failed, 2 passed (guards) |
| Fix | `Home.razor`: hand-kept `++ / ±1 / --` replaced by one recount through the service. 30/30 green |
| Verify | Second instance, throwaway DB, Claude drives Chrome: 7 steps pass incl. reload. One driving slip recorded ([verify.md](../work/1-remaining-counter/verify.md)) |
| PR | [#17](https://github.com/pozyx/AI-SDLC/pull/17) "Fixes #1", red output in the description; closed [#1](https://github.com/pozyx/AI-SDLC/issues/1) on merge |
| Review | claude-review: "No issues found" (59 s). Martin, as reviewer, left a **line comment** (DB call per click); Claude answered in the thread, wrote the [review.md](../work/1-remaining-counter/review.md) row, Martin resolved: the conversation-resolution gate exercised for real |
| Follow-up | [#18](https://github.com/pozyx/AI-SDLC/issues/18): list rows have no `@key` (found through the driving slip) |

**The hooks, each tested live:**

| Hook | Event | What it did when triggered |
|---|---|---|
| `protect_paths` | PreToolUse (Edit/Write) | `deny` for the answer key; `ask` for `.github/workflows/`. Martin denied two `ci.yml` edits |
| `guard_bash` | PreToolUse (Bash) | Blocked a recursive force delete; then a **false positive** on a heredoc with the command in backticks → taught it bash quoting, red first (9 cases, 3 failing) |
| `format_cs` | PostToolUse | Reformatted a deliberately messy file (`dotnet format whitespace`, ~3 s) and told Claude |
| `stop_tests` | Stop | Blocked Claude from ending a turn on a broken assertion; Claude had to fix it |
| `session_context` | SessionStart | After each `/compact`: branch, PR, work-item folder, notes path in Claude's context |

**Claude Code features used:** hooks (all four event types, `deny` / `ask` / `block` / `additionalContext`),
plan mode with `plansDirectory`, `/compact` with focus (three times), `/usage`, the Chrome DevTools MCP,
the `ccd` PR status, `gh api` for review-thread replies and GraphQL.

**Usage** (`/usage` at the end; one session for the whole pass): **$9.72** equivalent, Opus 100%, cache hit
99% (19.1M cache-read vs 102.2K output tokens), API time 20m 44s. Weekly limit 15% → **18%**, 5-hour window
64%. The `claude-code-guide` subagent was 1%. Compacting at the breaks kept this pass at about two thirds of
Pass 1's cost ($15.35) for a similar amount of work.

## Martin's answers

> **What clicked?** I saw various hooks in action; good to know what they can be for. And the bug-fix
> loop reinforced what I learned about the loop in the previous pass.

> **What confused you?** It's fine. What was notable is the frequent compacting: I'm not sure whether I
> should in general do it after every stage, intent → spec → plan…

> **Do differently?** Probably nothing; all was logical.

> **Tell a colleague:** Hooks make guardrails real, not just instructions Claude might ignore.

> **Feedback on the gates** (after the interview): There's unnecessary friction after the approval steps
> for spec, intent and plan: I had to sign off by editing the file and then tell you. It would be better if
> I can do it in conversation: you ask "Do you want to approve?" or "Please review this file", and if I
> say approve, you write that I approved it, with the date. It might be tempting to approve without
> looking, but that's fine: if I say "approve", it's my responsibility that I looked at it properly.

## Gates: what took several questions to get clear

Martin's gate feedback led to a chain of questions: what "approve merge" means, whether it's about raising
the PR, who writes the line in a two-person team, and whether files need approval lines at all. Recorded
here because the next reader will likely ask the same things.

- **The merge gate approves the review result, not the request.** Opening a PR needs no approval. The last
  gate says "this may go into `main`" after the review; the wording is now "Approved for merge".
- **Approving and merging are separate acts.** In a team, the reviewer approves and the author usually
  merges; GitHub records both (who approved, who merged). Solo, Martin wears both hats, so they blur.
- **In a real team, the reviewer wouldn't edit `review.md`.** They click **Approve** on the PR; that's the
  record, and branch protection can require it. A line in `review.md` would only mirror it.
  `review.md` itself stays: its findings table (what came up, what was decided, *why*) is the durable
  summary that threads scattered across a PR are not.
- **Intent, spec and plan keep their lines**, because they come before any PR and GitHub has no gate for
  them. Some teams move them into GitHub with a docs-only PR and an Approve (more overhead; worth it for
  features, not a bug fix).
- **The rule** (Martin's generalisation, confirmed): *where GitHub can record and enforce a gate, GitHub is
  the record; where it can't, the gate is an explicit line in the file.* The solo merge gate isn't an
  exception: GitHub can't do it, because an author can't approve their own PR.
- **Why the merge line went wrong today:** a merge only takes what's on the branch. The line was
  "pending" on the branch, and Martin's edit would have needed commit → push → green checks before the
  merge. He chose to merge (the merge click being the approval record); the line was fixed here afterwards.
  With approval in chat, Claude pushes the line to the branch before the merge, so this can't recur.

## Where the docs differed from the plan or from expectations

- **A hook's `ask` can't be switched off by clicking:** its prompt offers only Add note / Deny / Allow once,
  no "always allow". **A `deny` never reaches the human**: Claude gets the reason and stops.
- **Hook changes in `settings.json` were picked up mid-session**, and PreToolUse hooks fire in **auto mode**.
- **Claude Code itself tells Claude** when a hook changed a file after an edit, so a formatter hook's own
  "re-read it" note is partly redundant.
- **The Stop hook changes the TDD rhythm:** Claude can't end a turn on red, so "show the red tests, then
  pause" isn't possible. Red is shown and fixed in one turn; the red output goes into the PR description.
- **The plan-mode result says "You can now start coding."** The repo rule overrides it (save as draft, stop).
- **The `ask` rule on `gh pr merge` held in auto mode** (Pass 1 carry-over): Martin read the prompt and
  denied once on PR #16; Claude stopped.
- **A GitHub line comment made with "Start a review" stays a PENDING draft** that only its author sees; the
  API showed no comment until Martin submitted the review.
- **The app's PR status cache was stale** after the thread was resolved (still "1 unresolved"); GitHub's
  GraphQL `reviewThreads` confirmed it. Check the source when a gate depends on it.
- **The docs' hook examples use bash + jq.** Here jq wasn't installed and the hooks have real logic, so
  they're Python.

## Lessons fed back

1. **Gates in chat** (Martin's feedback): Claude asks explicitly, only a clear "approve" from Martin's own
   message counts, Claude writes `approved by Martin on <date> (in chat)`. The merge gate is "approve for
   merge", and its line is pushed to the branch before the merge. In `.claude/rules/work-items.md`, the
   templates and plan §5.
2. **Where a gate lives:** the GitHub-vs-file rule above, in the same places, with the reason.
3. **Compacting:** a gate is a good place to `/compact` or `/clear` when `/context` is high; the files are
   the memory. A guideline, not a rule for every stage (Martin's question). In `work-items.md`.
4. **Verify: fresh snapshot after every re-render** before clicking (the wrong-row slip). In `work-items.md`.
5. **Hooks themselves** are this pass's main lesson made permanent: the guardrails no longer depend on
   Claude following instructions (PR #16).

**Inputs to Pass 4:** a gate skill (`/approve`) could do the ask → write line → commit step; the
`verify` skill should re-snapshot after each action; the PR-cache staleness argues for a skill that checks
review threads through GraphQL before the merge gate.

## Still open

- **"Progress MCP" at 14%** of always-on context in the Pass 2 baseline: still unexplained.
- Whether a `MultiEdit` tool still exists (the hook matchers list it to be safe).
- `docs/guide/equivalents.md`: one-liners for how Copilot and Codex handle hooks; a note that the docs'
  examples use bash + jq.
- `allowed_bots` / `claude[bot]` approval: not exercised this pass (no bot commits).
- Carried from Pass 1: whether checkpoints ignore edits made through Bash; whether the review should run on
  every push; the sealed answer key still needs updating without Martin reading it.
