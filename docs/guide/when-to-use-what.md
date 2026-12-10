# Skill, subagent, hook, CLAUDE.md or rule: when to use which

Claude Code has several ways to shape what Claude does. They differ in two things: **who starts them** (you, Claude,
or the harness) and **whether they can be talked around**. Checked against code.claude.com/docs on 2026-12-10
(skills, sub-agents, hooks, memory); examples are from this repo (Pass 4).

| | What it is | Who starts it | In context | Can it be skipped? | Use it for | Here |
|---|---|---|---|---|---|---|
| **CLAUDE.md** | Standing instructions | Loaded at launch | Always | Claude can forget or misjudge | Facts and rules that apply to every session: commands, architecture, hard "nevers" | Build commands, "keep logic out of `.razor`", the sealed answer key |
| **Rule** (`.claude/rules/*.md` with `paths:`) | Instructions for part of the repo | Loaded when Claude touches matching files | Only then | Same as CLAUDE.md | Conventions that only matter in one area, so they don't cost context elsewhere | `work-items.md` (gates, branches), `data-and-migrations.md` |
| **Skill** (`.claude/skills/<name>/SKILL.md`) | A procedure, with supporting files | You (`/name`) or Claude, from its description | Description always; the body when used | Only works if used | A multi-step workflow with judgement in it, done the same way every time | `/intent`, `/spec`, `/plan-work`, `/verify`, `/review-work` |
| **Slash command** (`.claude/commands/*.md`) | The older, single-file form of a skill | You | When used | As a skill | Nothing new: write a skill instead. Same `/name`, plus folders and scripts | (none) |
| **Subagent** (`.claude/agents/*.md`) | Claude in its own context, with its own prompt, tools and model | Claude (or you, by asking) | Only its final report returns | Only works if called | Work whose detail you don't need afterwards, or that needs a fresh, independent view or narrower tools | `code-reviewer` (fresh, read-only), `test-writer`, `codebase-explorer` |
| **Hook** (`settings.json`) | A script the harness runs on an event | The harness, every time | Only what it prints back | **No**, for command hooks: no model decides | Guarantees: block, check, record, format, inject context, regardless of what Claude intends | `review_gate.py` (no PR without a review), `guard_bash.py`, `stop_tests.py`, `format_cs.py` |

## How to choose

1. **Must it happen every time, whatever Claude thinks?** A hook. It's the only one that can't be talked around.
   But it can only react to an event: it can't start a skill or a subagent, or make a judgement call.
2. **Is it a procedure with steps and judgement?** A skill. Let Claude pick it up from the description, or make it
   user-only (`disable-model-invocation: true`) when it should run only when you say so.
3. **Would the work flood the conversation, or should it be independent of it?** A subagent. A reviewer that saw you
   write the code isn't a second pair of eyes; a fresh one is.
4. **Is it a fact or a rule, not a procedure?** CLAUDE.md if it applies everywhere, a path-scoped rule if it applies to
   one area. Keep CLAUDE.md short (the docs suggest under ~200 lines): everything in it costs context in every session.

## They work best together

The review stage uses four of them, each for what only it can do:
- **The skill** `/review-work` holds the order and the judgement: run the reviewer, triage, open the PR, merge.
- **The subagent** `code-reviewer` gives a fresh, read-only view, and ends its report with the commit it reviewed.
- **The hooks** record that commit (`review_record.py`) and hold `gh pr create` until it covers the branch
  (`review_gate.py`). They hold even when the skill isn't used or a session forgets.
- **The rule** in `work-items.md` says what the gate is for, so Claude knows not to get around it.

Without the hook, the review depends on remembering; without the skill, the hook only says "no" and nothing runs the
review. Pass 4 notes: the gate stopped Claude itself once, on a chained `git push && gh pr create`.

## Easy to mix up

- **`allowed-tools` in a skill grants** tools without a prompt; **`tools` in a subagent restricts** them.
- **Not every hook is deterministic:** prompt and agent hooks ask a model. Command hooks, used here, don't.
- **Subagents can start subagents** (up to three levels by default); leave `Agent` out of `tools` to prevent it.
- **Hook input can differ from the docs:** `SubagentStop` had no `last_assistant_message` live, so the review record
  reads the agent's transcript. Test a hook live, not just against the docs.
