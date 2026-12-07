# Pass 3: F2 + F3 + B2 in parallel, with custom subagents

**Dates:** 2026-12-05 to 2026-12-07 (two working days) · **Raw notes:** [pass-3-notes.md](pass-3-notes.md) ·
**Work items:** [4-tags](../work/4-tags/), [5-search](../work/5-search/), [2-blank-title](../work/2-blank-title/) ·
**PR:** [#26](https://github.com/pozyx/AI-SDLC/pull/26), approved for merge by Martin on 2026-12-07 (in chat)

## What was done

| Part | Result |
|---|---|
| Docs check | Worktrees, desktop app, subagent frontmatter, what loads at startup: by the `claude-code-guide` subagent (findings below) |
| Built-in Explore | Martin invoked it by name on a "trace the add flow" question: Opus, 2 tool calls, ~30K tokens, all spot-checked refs exact. It also **named the code cause of B2** (a planted bug and work item of this pass), which Claude held back |
| Custom subagents | PR [#20](https://github.com/pozyx/AI-SDLC/pull/20): `codebase-explorer` (Haiku, Read/Grep/Glob, `omitClaudeMd`, "locate, don't judge"), `test-writer` (Sonnet, red tests per AC, throwing stubs allowed but never on entities/migrations), `code-reviewer` (Sonnet, Bash limited by a **frontmatter PreToolUse hook** to one read-only git command) |
| Explorer comparison | Same question: Explore 6% of session usage, `codebase-explorer` **1%**, equal accuracy, no spoiler |
| Reviewer on itself | `code-reviewer` reviewed its own branch three times and a fresh Opus session once: **8 real hook bypasses found and fixed, red first** (globs, `--no-index`, `--contents`, fail-open, quote splitting `'.ans''wers'`, `git blame --cont=`, `-O<file>`, a docstring). `claude-review` on #20: "No issues found" |
| Trigger tests | A fresh session, agent names not mentioned: **0 of 3** delegated (CLAUDE.md said "explore directly"). After a CLAUDE.md line saying when to delegate and "use proactively" descriptions: **3 of 3**, negative case correct |
| Prep PRs | [#21](https://github.com/pozyx/AI-SDLC/pull/21) ignore `.claude/worktrees/` (Claude Code doesn't, tested live); [#22](https://github.com/pozyx/AI-SDLC/pull/22) consistent Approve / Change something gate buttons |
| Parallel work | Three desktop sessions with the Worktree toggle, each renamed its branch to `pass3/<item>-<issue#>-<slug>`, and was assigned its own verify port (5301-5303). Each ran intent → spec → plan → `test-writer` → build → verify → `code-reviewer` → PR → `review.md` |
| PRs | [#24](https://github.com/pozyx/AI-SDLC/pull/24) blank title (+239), [#23](https://github.com/pozyx/AI-SDLC/pull/23) search (+464), [#25](https://github.com/pozyx/AI-SDLC/pull/25) tags (+1399, migration). Closed #2, #5, #4 |
| Merge conflicts | Order B2 → F3 → F2. Search: conflict in `HomePageTests.cs` (both appended tests). Tags: **woken by Auto-fix** when #23/#24 made it conflict; merged `main` (no rebase), combined tag filter AND search in `Home.razor`, added a test, said on its own that Martin's approval no longer covered the branch and asked again |
| Result | `main` at `de9526e`: build 0 warnings, **107/107 tests** |

**The three review.md files** list 14 `code-reviewer` findings between them (4 fixed, the rest waived with
reasons) and several from the browser check. `claude-review` said "No issues found" on all three PRs. In
F2, both real bugs (letters lost while typing over Blazor Server; layout overflow) came from the browser,
not from 69 green tests.

**Claude Code features used:** built-in and custom subagents (`tools`, `model`, `omitClaudeMd`, `maxTurns`,
`color`, frontmatter `hooks`), resuming a finished subagent, the per-call `model` override, `claude -w`,
the desktop Worktree toggle, Remote Control, the app's session tools (reading other sessions'
transcripts), PR status and Auto-fix, `get_settings`, `/usage` with its per-subagent breakdown.

## Usage

| Moment | 5-hour | Weekly | This (coordinator) session |
|---|---|---|---|
| Start, day 1 | 68% | 19% | $0.52 |
| End, day 1 (agents done) | 42% | 27% | $9.81 |
| Start, day 2 (resumed) | 2% | 0% (reset Mon) | $11.84 |
| After the parallel part | **75%** | 10% | **$21.47** |

- **Subagents were cheap:** all of them together under 6% of the coordinator session; `test-writer` 2%
  of the last 24 h. Haiku vs Opus mattered more than token count (`codebase-explorer` made more tool
  calls than Explore and still cost a sixth).
- **Long contexts and parallelism were expensive:** 61% of 24 h usage ran above 150K context, 26% while
  4+ sessions ran at once. Three sessions plus the coordinator took the 5-hour window from 2% to 75% in
  about 1.5 hours.
- **Resuming a long session the next day** cost ~$2 in a few turns: the prompt cache had expired, so
  the whole conversation was cached again.
- **"Progress MCP" 29%**, equal to the always-on-context share: probably the app's own task-list tools,
  unverified (14% and unexplained in Pass 2).

## Martin's answers

> **What clicked?** I finally saw the power of parallel agents running, and also how difficult it is for
> me to context switch between them. The power was great because they work independently on independent
> issues, so I liked that it's organised.

> **What confused you?** Worktrees are new to me. They didn't confuse me, but I need to practise working
> with them to understand them. There was a bit of annoyance at the inconsistency of the three sessions:
> each communicated slightly differently, so it wasn't unified.

> **Do differently?** Probably it's fine. Maybe I'd make the first part, creating the custom agents, a
> separate lesson: it was quite heavy, and combining both made it a long lesson.

> **Tell a colleague:** Worktrees give you isolation without separately cloning the repo: a more
> efficient way, in one Git database. It's quite a powerful Git feature that not everyone knows about,
> and with AI it has even more use.

**His questions and comments during the pass** (all in the notes) shaped much of it: whether Claude would
use Explore unasked, why a custom explorer at all, "dormant" agents and resuming them, why `code-reviewer`
didn't run before PR #20, whether a hook could force it, switching between CLI and desktop (he corrected
Claude: Remote Control makes it work), why Claude Code doesn't ignore its own worktrees, secrets in
worktrees, inconsistent gate buttons, waiting for CI, Auto-fix for learning multi-user work, and a visual
phase indicator per session.

## What took several questions to get clear

- **Delegation is always Claude's decision.** A subagent never runs because of an event. CLAUDE.md and the
  descriptions make it likely (0/3 → 3/3), not certain: this coordinator session, started under the old
  CLAUDE.md, skipped `code-reviewer` before PR #20 because it judged the branch "already reviewed". A hook
  can't call a subagent; it can only refuse `gh pr create` until one has run (Pass 4).
- **What the trigger test measured:** a fresh session with the new CLAUDE.md, asked to review. Not: any
  session, mid-task, remembering to review before a PR. Tests generalise only as far as their setup.
- **Context isolation works both ways.** Explore's report brought the B2 spoiler into the coordinator's
  context. Holding it back from Martin helped little; what protected the exercise was doing B2 in a
  different session.
- **Two "remote" mechanisms.** Remote Control = one live session in WSL, driven from terminal, app or
  phone (works). Handoff (`/desktop`, `/resume`) = moving a session into the app's own list (not for
  WSL). Claude mixed them up; Martin knew from use.
- **Auto-fix wakes a session when its PR needs action** (conflict, failed check, review comment), not
  when `main` changes or checks go green. Claude can't switch it on from a WSL session; Martin can.

## Where the docs differed from the plan or from expectations

- `claude --worktree <name>` exists; branch `worktree-<name>` from `origin/main`. The desktop toggle gives
  `claude/<name>`. Neither has the issue number our hooks and `code-reviewer` read, so sessions renamed.
- **Claude Code doesn't ignore `.claude/worktrees/`** and **locks** the worktrees it creates. The docs say
  to add the ignore line yourself.
- **Explore, Plan and web-fetch skip CLAUDE.md**; custom agents load it (`omitClaudeMd: true` opts out).
  So built-in Explore had never seen the sealed-answer-key rule.
- `CLAUDE_CODE_SUBAGENT_MODEL` alone doesn't change Explore/Plan (needs `_FORCE=1`); a per-call `model`
  wins over everything.
- An agent's `tools:` takes tool names only; `disallowedTools: Bash(x)` removes the whole tool. Settings
  permissions and project hooks **do** apply inside subagents; frontmatter `permissionMode` is ignored in
  auto mode.
- Agent files are picked up mid-session; CLAUDE.md is not (a running session keeps the version it started with).
- `git blame` accepts abbreviated options, `diff`/`log`/`show` don't: Claude first tested one and judged all.
- The `main` ruleset has `strict_required_status_checks_policy: false`: a PR can merge green against an old `main`.
- The repo doesn't allow GitHub auto-merge.

## Lessons fed back (this PR)

1. **CLAUDE.md:** when to delegate to each project agent "without being asked" (PR #20).
2. **Hooks:** `reviewer_git_only.py` (new) and the answer-key check on parsed words in `guard_bash.py`
   (PR #20); `format_cs.py` now skips files with conflict markers (it changed a marker mid-merge in F3).
3. **`work-items.md`:** consistent gate buttons (PR #22); a port per parallel session, verify one at a
   time; Enter-boxes verified by typing; after a PR, **one background `gh pr checks --watch` with a
   timeout**, then `review.md` v1, skipped when Auto-fix is on. A deliberate override of the app's
   "don't watch CI" default: its reasons (poll loops, two watchers, stuck sessions) don't apply to one
   watch with a timeout.
4. **`tests/CLAUDE.md`:** red tests in their own commit before the fix; re-find elements in bUnit after a
   re-render; check *why* a test turned green.
5. **Templates:** `review.md` covers every review, sources named (code-reviewer agent / claude-review /
   Martin / CI / Verify); `spec.md` edge-case hint for text matching (whitespace, case, non-ASCII, wildcards).
6. **Plan:** multi-user scenarios as a goal; Pass 3 split into 3a/3b for a rerun; Pass 4 gets the
   review-before-PR gate and the visual phase indicator (all options); Pass 5 the Auto-fix review-comment
   exercise.
7. **`.gitignore`:** `.claude/worktrees/` (PR #21).

## Still open (decisions for Martin)

- **Strict status checks** on `main` (require branches up to date before merging): safer, but every PR
  must be updated after each merge. Changing the live ruleset is a separate step.
- **Chrome DevTools MCP with `--isolated`**, so parallel sessions don't block each other's browser.
- **A new issue** for the bug found in B2's verify: a due date picked during a refused add is kept and
  saved with the next task.
- **"Progress MCP"** share of always-on context: still unexplained.
- Carried over: `@key` on list rows (#18); the sealed answer key still needs updating without Martin
  reading it.
