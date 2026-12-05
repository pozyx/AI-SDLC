# Pass 1: F1 (due dates), by the book

**Dates:** 2026-12-04 → 2026-12-05 · **Raw notes:** [pass-1-notes.md](pass-1-notes.md) ·
**Work item:** [docs/work/3-due-dates/](../work/3-due-dates/)

## What was done

| Stage | Result |
|---|---|
| Templates | `docs/templates/`: intent, spec, plan, review, and (new this pass) verify |
| Intent → spec → plan | Each signed by Martin editing its Status line. Plan made in **plan mode** |
| Build | Nullable `DueDate` + migration, `SetDueDateAsync`, `IsOverdue` with an injected `TimeProvider`, date inputs, red "Overdue" label |
| Manual check | Martin found nothing wrong in the UI, but asked about midnight: a task due today, and a page left open overnight |
| Amendment | Spec AC10–AC12 + plan amendment, approved, then **tests first**: AC10 failed at 12:00 and 23:59 → this was **B3** (planted on purpose). Fixed by comparing dates; a midnight timer re-renders the page |
| Verify (new stage) | Claude ran a second app instance on a throwaway DB and drove it in Chrome: 11 steps pass, [verify.md](../work/3-due-dates/verify.md) |
| PR | [#12](https://github.com/pozyx/AI-SDLC/pull/12), closes [#3](https://github.com/pozyx/AI-SDLC/issues/3); 25 tests pass |
| Claude review | "No issues found" (Sonnet 5.5, 4 turns, 13 s, $0.08). Claude in the session found a timer-after-Dispose race the review missed |
| `@claude` | Fixed the race from a PR comment, after three walls: push 403 → [#13](https://github.com/pozyx/AI-SDLC/pull/13) (write permissions); first-time-contributor approval; review refused the bot → [#14](https://github.com/pozyx/AI-SDLC/pull/14) (`allowed_bots`) |
| review.md | [review.md](../work/3-due-dates/review.md): findings with decisions, approved by Martin; merged 2026-12-05 |
| Context hygiene | Rewind (Esc Esc) of a deliberately bad turn; `/compact` with a focus: 227k → 65.9k (messages 179.5k → 24.3k) |

**Claude Code features used:** plan mode (and its approval dialog), `/context`, `/compact` with focus,
rewind / checkpoints, `/usage`, the Chrome DevTools MCP for browser verification, `@claude` on a PR
(GitHub-side Claude), the `code-review` plugin in Actions, background command watching.

**Usage:** this session cost $15.35 equivalent (Opus 99%, cache hit 99%; 36.2M cache-read tokens vs 110K
output). Weekly limit 9% → 14% (includes other use). **74% of usage ran above 150K context**: a long,
uncompacted session is the main cost. GitHub-side runs (review, `@claude`) cost cents each on Sonnet.

## Martin's answers

> **What clicked?** I like the formalisation: what is intent, what is spec, what is plan, and how review
> results are recorded. I like that there is a full audit trail of what's being done for a feature or
> issue. Before, without this SDLC, it was basically an infinite conversation with Claude, and that got
> lost. I did write MD files when findings were useful, but it wasn't formalised like this. This is
> formalised, easy to follow and well structured. This is how I want to work.

> **What confused you?** That some agent runs execute on GitHub and some locally. After my clarifying
> questions I understand: all my work as a developer is with Claude locally. Contributors and others
> commenting, who don't have my context and don't even need Claude, can trigger agent actions on GitHub.
> It was unclear probably because I'm doing this alone, pretending to be a team, playing several roles.

> **Do differently?** Maybe trigger a real review, since so far all review results were fine (we'll do
> that later). And for the tutor: say every time "you're one person, but imagine a team: this step would
> be done by another person". Then it's clear I'm practising personas, and some questions wouldn't arise.

> **Tell a colleague:** Definitely start looking at this. You probably use AI to develop already, and I
> did too. But formalising it with a well-described, structured workflow makes delivery easier and more
> efficient, and it's audited and transparent.

On rewind (said during the exercise): *"I work with an agent like with people: my clarifications build on
earlier ones. Rewinding what I said would mean rewinding my thinking too. Good to know it exists."*

## Where the docs differed from the plan or from expectations

- **Plan mode** is still official, despite talk (2026-09) of removing it. It's a permission mode *and* a
  workflow: it writes one plan file, by default outside the repo with a random name, and its approval
  button also starts the build. Read-only shell commands run; others prompt.
- **`@claude` needs write permissions** that the generated workflow didn't have; comment-triggered
  workflows run **from `main`**, so the fix must be merged first.
- **Bots are held twice:** as a first-time contributor (`action_required`) and by `claude-code-action`
  itself (needs `allowed_bots`).
- **A green `claude-review` isn't always a review:** a re-run after `@claude`'s commit took 7 s and posted
  nothing (the plugin seems to skip PRs it has already commented on). Same lesson as Pass 0's workflow skip.
- **`ask` rules still prompt in auto mode**, so `git push` and `gh pr merge` stay human checkpoints.
- **Claude can approve PRs** with Claude Approvals (Team/Enterprise). "A human approves" is a policy you
  configure, not a given.
- `/compact` changed the shown window from 400k to 1m (unexplained, to check).

## Lessons fed back

1. **Verify stage** (Martin's idea): Claude tests in a real browser on a throwaway DB before the PR.
   Plan §5, `docs/templates/verify.md`, rule in `.claude/rules/work-items.md` (never `todos.db`).
2. **`dotnet watch`** in CLAUDE.md, after a stale `dotnet run` served old code during the manual check.
3. **Plan gate made consistent:** `plansDirectory: docs/work/.plans` (git-ignored) so the draft is
   visible in VS Code; the approval button only leaves plan mode; Claude saves `plan.md` as draft and
   stops until Martin signs it. (Claude had stamped "approved" itself.)
4. **Subagent line in CLAUDE.md:** use one when its output is big and needed only as a gist; say why.
5. **Tutor names the role** (Martin's suggestion) when a step belongs to someone else in a real team.
6. **Plan changes:** B3 marked as caught; new **B4** planted in Pass 4 inside the F4 PR to test the
   review; Pass 5 uses B4 (or another bug); Pass 2 adds a real inline review thread through the
   conversation-resolution gate.
7. **Pass 0 item done:** the review always posts a summary ("No issues found" isn't silence).

**Inputs to Pass 4** (ideas, not yet in the plan): `/review-work` pulls PR review comments into
`review.md` rows; the `verify` skill does the browser smoke test and writes `verify.md`; `/plan-work`
has the plan gate built in; a watcher that ends on *every* terminal state (Claude's own slip: it waited
for success only and missed a failed check, which Martin noticed first).

**For Pass 2:** compact at natural breaks (after spec, after build); check that the plan draft appears
in `docs/work/.plans/`; watch whether `allowed_bots` works and `claude[bot]` still needs approval.
**For Pass 3:** try a **spec PR first** (Martin's favourite: it turns the spec gate into a platform gate).

## Open question from Pass 0: do GitHub issues replace intent.md / spec.md?

From this pass: no, they did different jobs. The issue held the user story and was the thing to close;
`intent.md` added *why* and the decisions; `spec.md` held testable acceptance criteria and was amended
mid-pass. The weak point is proof and timing: the files reached GitHub only in the final PR, after the
code, and "approved" is a line Martin edits. In a team, a spec PR (or approval on the issue) would fix
that. *(Claude's reading; Martin confirmed it in review of the journal PR.)*

## Still open

- The sealed answer key still lists B3 as present. It must be updated without Martin reading it
  (B4 gets added when planted in Pass 4).
- Whether checkpoints ignore edits made through Bash.
- Whether the review should run on every push.
