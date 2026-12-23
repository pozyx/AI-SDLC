# Pass 4: the workflow as skills, then as the `sdlc` plugin

**Dates:** 2026-12-09 to 2026-12-23 · **Raw notes:** [pass-4-notes.md](pass-4-notes.md) ·
**Work items:** [7-priority](../work/7-priority/), [31-stale-task](../work/31-stale-task/),
[6-csv-export](../work/6-csv-export/), [44-vulnerable-package](../work/44-vulnerable-package/),
[37-live-tabs](../work/37-live-tabs/) · **PRs:** 28 merged, #27 to #59

## What was done

| Part | Result |
|---|---|
| **4a: skills** | One skill per stage: `/intent` ([#27](https://github.com/pozyx/AI-SDLC/pull/27)), `/spec` ([#28](https://github.com/pozyx/AI-SDLC/pull/28)), `/plan-work` ([#29](https://github.com/pozyx/AI-SDLC/pull/29)), `verify` ([#35](https://github.com/pozyx/AI-SDLC/pull/35)), `/review-work` ([#38](https://github.com/pozyx/AI-SDLC/pull/38)), and `/retro` to improve the process ([#41](https://github.com/pozyx/AI-SDLC/pull/41)) |
| Review gate | A hook refuses `gh pr create` until `code-reviewer` has reviewed the branch (#38). The skill holds the order and the judgement; the hook holds even when the skill is skipped |
| Product docs | `docs/features.md` and `docs/user-guide.md`, kept up to date by the chain ([#39](https://github.com/pozyx/AI-SDLC/pull/39)) |
| Comparison | [when-to-use-what.md](../guide/when-to-use-what.md): skill, subagent, hook, CLAUDE.md or rule ([#40](https://github.com/pozyx/AI-SDLC/pull/40)) |
| **4b: plugin** | 33 process files sorted one by one into "process" and "project", then a second pass with a stated goal: anyone can use it. Result: `plugins/sdlc/` with 7 skills, 3 agents, hooks and rules, and the project's half in `.claude/sdlc.json` ([#42](https://github.com/pozyx/AI-SDLC/pull/42)) |
| Phase indicator | The current stage in the session title (desktop) and the status line (terminal) |
| Trigger tests | `claude plugin eval`, 15 cases, 3 of 3 runs each, 7.6 min, $4.82; 18 cases after the first trial, all pass |
| Setup | `/sdlc:setup` tried on this repo and on a throwaway Python project, so the plugin isn't tied to this app |
| Team support | GitHub approvals as the merge gate, chosen in setup ([#46](https://github.com/pozyx/AI-SDLC/pull/46)) |
| Result | sdlc 0.4.3, 545 hook tests, 224 app tests, process log empty |

**The app gained:** priority and sorting (#7), a page that survives a task deleted in another tab (#31), CSV export (#6),
no vulnerable test package (#44), and tabs that follow each other's changes (#37).

### The three trials

| Trial | Item | What it showed |
|---|---|---|
| 1, solo (2026-12-20) | #6, PR [#43](https://github.com/pozyx/AI-SDLC/pull/43) | The chain works from intent to merge without tutoring. The title jumped to the next stage at approval |
| 2, team of two (2026-12-21/22) | #44, PR [#50](https://github.com/pozyx/AI-SDLC/pull/50) | Request changes, fix, approve and merge work with a second person on GitHub. One comment in a project file cost two rounds of verify and review |
| 3, solo (2026-12-22/23) | #37, PR [#55](https://github.com/pozyx/AI-SDLC/pull/55) | Title, status line and review order right at every stage. `claude-review` broke, by our own PR #54, and the Stop hook held the wrong session |

**Claude Code features used:** skills (`allowed-tools`, `disable-model-invocation`, supporting files), plugins and a local
marketplace, `--plugin-dir`, `claude plugin eval` and `validate`, hooks (`SessionStart`, `SubagentStart`, `SubagentStop`,
`UserPromptSubmit`, `PreToolUse`, `PostToolUse`, `Stop`), auto memory, plan mode started by a skill, `statusLine`, session titles.

## Usage

| Moment | 5-hour | Weekly |
|---|---|---|
| Start, 2026-12-09 | 4% | 14% |
| End, 2026-12-23 | 22% | 15% |

These are two snapshots with weekly resets in between, so they don't show what the pass cost. No total was recorded.

- **Small fixes were expensive:** every fix outside `docs/` needs a fresh review. PR #48 took 26 review rounds, with no bugs
  after the early ones. The next retro added a stopping rule, and its own PR (#53) took three rounds.
- **A review that really reviews costs more:** `claude-review` with its agents takes about 110 s and $1.30 at API prices
  in local tests, against about 20 s and $0.20 when it skipped them.

## Martin's answers

Lightly edited.

> **What clicked?** It was a really long pass. What clicked was what packaging a plugin entails, and how difficult the
> testing is, and catching up on bugs and inaccuracies.

> **What confused you?** Jumping between the to-do app and the process. Splitting it into separate sessions helped a lot,
> but my context, not Claude's, was interrupted many times, because we discovered so many issues.

> **Do differently?** I would completely redesign the passes of the course, because this one was very long, with many
> rounds. Maybe the course shouldn't have a fixed number of passes but be kind of open-ended. I don't know, I'm not sure.

> **Tell a colleague:** If you're building a plugin, make sure you try it through multiple passes or trials of real-world
> issues or features. You'll find a lot of fixes and tweaks you'd want to apply to your plugin to improve it.

> **Was auto memory worth it?** Yes, it was worth it, keep it on.

**His questions changed the design** more than once: whether packaging as a plugin would lose the instructions (the plugin
now delivers them itself), whether a retro shouldn't ask the user too, why title and status line had separate logic, and
why Opus never ran in `claude-review`, which led to the biggest find of the last day.

## Auto memory: the experiment

On for this pass only, to see whether it catches what the notes and rules miss. Four memories in two weeks: one became a
tutor-mode rule, one went into the plugin, one was deleted as already written down, one is still in use. Few, but three
of the four were Martin's preferences about how Claude works, which the notes hadn't turned into rules. Sorting them is
one short step of `/sdlc:retro`. Decision (Martin, 2026-12-23): **it stays on**.

## What took several tries to get right

- **A green check isn't a review.** `claude-review` was green without posting anything (PR #30), then green with "No issues
  found" on all 36 PRs it commented on, because the main model skipped the review agents (PR #59). Read what a check did,
  not only its colour.
- **Which stage is it?** The label came from the finished files, but a user watching wants to know what is being worked on.
  It took all three trials to get right.
- **Guards on shell commands invite an endless hunt.** Each review found new spellings. The way out was to decide what the
  guard is for (forgetting, not malice) and allow only one simple form.
- **Red before the fix isn't enough.** A test for #18 was red without the fix, and red with it too. Compare with a copy
  without the fix.
- **Test what will run.** PR #54 tested one command, not the whole prompt with the project's settings, and broke the review.

## Where the docs differed from the plan or from expectations

- Slash commands are now skills. A skill's `allowed-tools` grants permission; it doesn't restrict.
- A plugin can't carry CLAUDE.md, rules, permissions or a status line, and its agents ignore their own `hooks`. A
  `SessionStart` hook delivers the instructions, and `SubagentStart` does it for the agents, which don't get the first.
- A plugin from a local marketplace loads in place, also in worktrees: a change is live for new sessions once it's in the
  main checkout.
- The docs named a hook field that a live run didn't have, so the first version of the review gate recorded nothing.
- GitHub's `reviewDecision` is empty unless a rule requires reviews; approvals have to be counted from `reviews`.

## Lessons fed back

Most are in the three retros' tables; the last ones went into the closing PR.

1. **Retro [2026-12-11](../retros/2026-12-11.md)**, PR #41: one question per message everywhere; a retro asks the user too.
2. **Retro [2026-12-20](../retros/2026-12-20.md)**, PR [#45](https://github.com/pozyx/AI-SDLC/pull/45): two replies at each
   gate, clearer stage labels, team support.
3. **Retro [2026-12-22](../retros/2026-12-22.md)**, PR [#53](https://github.com/pozyx/AI-SDLC/pull/53): the review stopping
   rule, the cheap path for comment-only changes, the stage shown when its skill starts.
4. **Fixes in one go**, PR [#54](https://github.com/pozyx/AI-SDLC/pull/54), [#56](https://github.com/pozyx/AI-SDLC/pull/56):
   one shared logic for title and status line; every push reviewed.
5. **Closing PR** [#59](https://github.com/pozyx/AI-SDLC/pull/59): the Stop hook holds only a session that changed code;
   `claude-review` must start its agents; run a changed review prompt locally first.
6. **With this summary:** auto memory stays on, and "should the passes be open-ended?" is a question for Pass 6 (both in
   `docs/SDLC-PRACTICE-PLAN.md`).

## Still open

- **`claude-review` with agents on GitHub:** tested locally only. The first PR after #59 shows it.
- **Two app bugs**, meant for Pass 5: [#57](https://github.com/pozyx/AI-SDLC/issues/57) (overdue tasks marked an hour late when
  the clocks go forward) and [#58](https://github.com/pozyx/AI-SDLC/issues/58) (the Add button's cursor).
- **The title after a team merge** (`[done]`) is covered by hook tests only.
- **The course's shape:** Martin's idea above, for Pass 6.
- **Next:** Pass 5 in a new session, then the plugin becomes 1.0.
