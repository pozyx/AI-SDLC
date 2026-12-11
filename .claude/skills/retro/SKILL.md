---
name: retro
description: Retrospective on the process - reads the process log, review findings, recent work and auto memory, suggests what to change, add or remove in the rules, skills, hooks, agents and CLAUDE.md, triages each memory, applies what the user accepts, and writes a record to docs/retros/. Started by the user after one or more finished work items.
argument-hint: "[since YYYY-MM-DD] [extra notes files]"
disable-model-invocation: true
allowed-tools: Bash(.claude/scripts/retro_gather.sh), Bash(.claude/scripts/retro_gather.sh *)
---

# Retro

Arguments: $ARGUMENTS

A retro improves the **process**, not the product: the rules, skills, hooks, agents, CLAUDE.md and memory that shape how
work gets done. Its input is evidence from recent work; its output is changes the user accepted, made on a branch, and a
short record of what was decided and why. Removing something that costs more than it gives is as good an outcome as adding.

1. **Branch.** On `main` with no uncommitted changes: `git pull --ff-only`, then `git switch -c retro-<today>`. Uncommitted
   changes: ask first. On any other branch: say which and ask whether the retro's changes go there.
2. **Gather.** Run `.claude/scripts/retro_gather.sh [since]` (read-only; without a date it starts at the newest record in
   `docs/retros/`). Then read: every open line of `docs/process-log.md`, each listed `review.md`, every memory file, the
   CLAUDE.md files and `.claude/rules/`, and any extra notes files named in the arguments, only the part in the period.
   Read the merged PRs' review comments only where a `review.md` points to something worth following up.
3. **Diagnose**, following [checklist.md](checklist.md). Every finding needs evidence (a file and line, a PR, a log line);
   a hunch without evidence goes in "Left open", not in the suggestions.
4. **Suggest.** Rank by how much it would have saved or prevented, most important first. Each suggestion in a few lines:
   - what happened (evidence), what to change, add or **remove**, where, and what it costs (always-on context,
     prompts, extra steps).
   - its **layer**: **process** (true for any project using this process: the work-item skills, `code-reviewer`, the
     review gate, the gate rules, this skill) or **project** (only this codebase: its stack, commands, data rules,
     test conventions). Process changes go to where the process is kept (see step 6); project changes to the
     project's own CLAUDE.md and `.claude/rules/`.
   - No fixed number. Show the top batch (about five), then offer to go on. Every open process-log line and every
     memory gets an answer, even if it is "drop it".
   The user decides on each: **accept**, **change** or **reject**. Don't argue a rejected one twice.
5. **Memory triage.** For each memory: **promote** (write its rule into the tracked file where it belongs, then delete the
   memory), **keep** (still useful, not shared with the team; say why), or **delete**. Memory lives outside the repo:
   delete or edit a memory file only after the user's yes for that one, and update `MEMORY.md` with it.
6. **Apply** the accepted changes on the retro's branch, one commit per topic. Process changes go to the process's
   source: while it lives in this repo's `.claude/`, edit it there; once it is a plugin whose source is in this repo,
   edit the plugin source and bump its version; if the source is elsewhere, open an issue or PR there instead and link it. A change to hooks or scripts gets its tests
   (`python3 .claude/hooks/test_hooks.py`). Remove the handled lines from `docs/process-log.md`. If a change is too big for
   the retro (it needs its own design), create a GitHub issue for it instead and link it.
7. **Write the record** `docs/retros/<today>.md` from [template.md](template.md): period, inputs, every suggestion with the
   decision and the commit or issue, the memory triage, and what is left open. Commit it.
8. **Review and PR.** If anything outside `docs/` changed, run a fresh `code-reviewer` before the PR (the review gate
   requires it). Then open the PR as usual. A retro needs no approval gate of its own: the user decided each suggestion,
   and the merge approval covers the whole.

Don't fix product bugs in a retro: a bug found on the way gets an issue.
