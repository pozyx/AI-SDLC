# Pass 2: raw notes (input for pass-2.md)

## Carried over from the end of Pass 1 (2026-12-05)

- **Did `ask` rules actually prompt?** `git push` did prompt (Martin is sure). Claude merged PR #15 with
  `gh pr merge` in auto mode; the docs say content-scoped `ask` rules still prompt in auto mode, but
  Martin can't tell whether he was prompted for the merge: he clicks approvals "quite automatically". The session transcript records the mode (auto) but not
  the permission decision. Two findings: (1) unverified whether the rule fired; (2) **approval fatigue**:
  a gate you click without reading isn't a gate. Pass 2 (hooks): test it on purpose: Martin watches for
  the prompt on the next `gh pr merge` and *denies* it once, to prove the gate is real.

## Usage baseline (start of Pass 2, 2026-12-05)

- 5-hour limit 39% (resets 23:20), weekly 15% (resets Mon 16:00). Pass 1 ended at weekly 14%.
- This session so far: $0.31, Opus 100%, cache hit 88%.
- Last 24h: 64% of usage ran above 150K context (Pass 1's long session); 28% is "always on" context.
  Top items: "Progress MCP" 14% (unclear what this is; to check), chrome-devtools MCP 4%.

## Hook 1: protect_paths (PreToolUse on Edit|Write|MultiEdit|NotebookEdit)

- Python, not bash + jq: jq wasn't installed, and the hooks have real logic (path patterns, command
  spellings, test summaries). Docs' own examples use bash + jq.
- Tested with six piped JSON samples before registering (deny / ask / `..` traversal / normal / outside / Bash).
- Live: Claude tried to edit `ci.yml` twice, and Martin denied both. On the second try he looked closely. The prompt
  said "A hook requires confirmation for this edit:" plus the hook's reason, and offered only
  **Add note / Deny / Allow once**: there's no "always allow", so a hook `ask` can't be turned off by clicking.
- Answers two open questions: settings.json hook changes were picked up mid-session (no restart), and
  PreToolUse hooks fire in **auto mode**.
- The first denial was a click Martin couldn't describe afterwards: the same approval fatigue as Pass 1, caught live.

## Hook 2: guard_bash (PreToolUse on Bash)

- Closes the gap the docs point out: protect_paths only sees Edit/Write, so `echo > file` bypassed it.
  Also catches spellings that prefix deny rules miss (`rm -fr`, `rm -r -f`, `cd x && git reset --hard`,
  `git push origin +main`). Allows `--force-with-lease`. Deny = dangerous; ask = discards local work.
- First try was one big regex; rewritten as plain code (split into segments, read flags) so it can be reviewed.
- `.claude/hooks/test_hooks.py`: 32 regression cases for both hooks, all pass. It has to be a file: once the
  guard is live, any inline command that mentions the answer-key path is denied, even a test.
- Live: Claude ran a harmless recursive force delete on a non-existent scratch dir → "PreToolUse:Bash hook
  error: guard_bash: Recursive force delete…". **Deny never reaches the human**; only ask does.
- **False positive, straight away:** Claude's next command (a heredoc appending these notes) was denied,
  because the note text had the delete command in backticks and the guard reads backticks as command
  substitution. String matching is blunt in both directions: it can be bypassed on purpose *and* it
  blocks harmless text. Workaround: write files with Edit/Write, not shell heredocs (the better habit anyway).
- **Fixed (Martin chose to):** red first: 9 new cases, 3 failing (quoted heredoc bodies, single quotes).
  Then the guard learned bash's quoting: drop `<<'EOF'` bodies (bash doesn't expand them), tokenize with
  quotes respected, and check `$(...)` / backticks outside single quotes as commands (those do run). 41/41
  pass; the same heredoc now goes through live. Cost: ~35 more lines in a security-relevant script.
- A guardrail against accidents, not a sandbox: string checks can be bypassed on purpose (variables, eval).

## Hook 3: format_cs (PostToolUse on Edit|Write|MultiEdit)

- Measured first: `dotnet format whitespace --folder --include <file>` ~3 s; full `dotnet format` (style +
  analyzers, loads the solution) ~12 s. Whitespace in the hook; full format belongs in CI if anywhere.
  No `.editorconfig` yet, so "style" has no house rules to enforce anyway.
- PostToolUse can't block or undo: the edit has happened. It acts afterwards and gives Claude feedback.
- Live: Claude wrote a deliberately messy `HookTest.cs`; the hook reformatted it (braces, indentation,
  spacing) and its `additionalContext` reached Claude. **Claude Code also told Claude on its own** that a
  hook had modified the file after the edit (likely a formatter), so the hook's "re-read it" note is
  partly redundant. Kept: it says *which* hook and *what* changed.

## Hook 4: stop_tests (Stop)

- Martin's choices: run only if code changed (content hash of src/ + tests/ code files vs the last green
  run, so commits count too; chat turns skip in ~35 ms) and keep blocking on `stop_hook_active`, relying on
  Claude Code's cap of 8 blocks in a row. Full build + test ~6.5 s (`--no-build` ~4 s).
- Answers `{"decision": "block", "reason": ...}`; the reason is a trimmed summary (failed test, expected vs
  actual, file:line), not the whole log.
- Live: Claude broke one assertion on purpose and tried to end its turn. The hook blocked it; the reason
  arrived as "Stop hook feedback" with the exact failing test and line, and Claude had to keep working:
  fixed it, `git diff` clean. The verification loop works without Claude choosing to run the tests.

## Hook 5: session_context (SessionStart, optional)

- The only hook that adds context instead of guarding. For SessionStart, plain stdout on exit 0 goes into
  Claude's context. No matcher, so it runs on startup, resume, /clear and compact.
- Prints: branch + uncommitted count, the branch's PR (state, title, closing issues; `gh`, ~0.5 s), the
  work-item folder if the branch name has `<issue#>-`, and the current pass notes. Best effort: a
  failing command drops its line, never blocks. Pipe test 0.7 s.
- Live (after Martin's `/compact`): it fired with source `compact`, and Claude got it as "SessionStart:compact
  hook success: …" in its context, next to the compact summary: the branch, 4 uncommitted changes and the
  notes path. Claude quoted it without running a command. No PR or work-item line, as expected (no PR yet,
  branch has no issue number). The summary and the hook overlap here; the hook's value is that its facts are
  fresh (read at start), while the summary is Claude's memory of them.
- Second compact, on `pass2/b1-1-remaining-counter`: the work-item line appeared
  (`docs/work/1-remaining-counter/`), matched from `1-` in the branch name.

## B1 plan (#1)

- Plan mode wrote the draft to `docs/work/.plans/` as configured. Claude skipped the Explore/Plan
  subagents the plan-mode workflow suggests: 3 files, and CLAUDE.md says to explore directly in a small repo.
- Key finding: the service already counts right; the bug is the page's hand-kept tally. So a service test
  can't go red. Martin chose a bUnit page test (new test dependency) over moving the rule to the service
  without a true red.
- The plan-mode result said "User has approved your plan. You can now start coding." The repo rule
  overrides it: the button only leaves plan mode; Claude saved `plan.md` as `Status: draft` and stopped.

## B1 build (#1)

- bUnit 2.15.2: Claude checked the v2 API names in the package's own XML docs (`BunitContext`,
  `Render<T>`, `ClickAsync`/`ChangeAsync`/`SubmitAsync`) instead of recalling v1 names.
- Red exactly as the plan predicted: AC1 showed 1 (not 2), AC3 showed **-1** (the negative counter from the
  issue), AC4 showed 0 (not 2); AC2 and the invalid-title case passed already (guards). 3 failed / 2 passed.
- Fix: 4 small edits in Home.razor, the hand-kept tally replaced by a recount through the service. 30/30 green.
- Interaction worth noting: the Stop hook means Claude **can't end a turn on red**, so "show Martin the red
  tests, then pause" isn't possible; red has to be shown and fixed within the same turn. Tests and fix go in
  one commit; the red output goes in the PR description.

## B1 verify (#1)

- Third compact (`/compact <focus>`): the SessionStart hook again showed branch + work-item line.
- Martin chose to have Claude drive the browser (Chrome DevTools MCP); 7 steps, all pass, incl. reload (AC4).
- Driving slip: Claude clicked with a stale element id after a delete and removed the wrong task (C, not B).
  The list has no `@key`, so Blazor reuses rows by position. An agent driving a UI needs a fresh
  snapshot after every re-render; and the slip surfaced a small real finding (candidate `@key` follow-up).
  Recorded honestly in verify.md instead of redoing the run quietly.

## B1 PR and review (#17)

- PR body carries the red output (AC1 1, AC3 −1, AC4 0) since the Stop hook forced tests + fix into one commit.
- claude-review: "No issues found" in 59 s, a summary comment only, so no inline thread to resolve.
- Martin as reviewer left a line comment (DB call per click). The first try used "Start a review": it stayed
  a PENDING draft that only he could see, and the API showed no comment. It counted only after Submit review.
- Claude answered in the thread (`gh api` ask prompt), wrote the review.md row first, then Martin resolved.
  The app's PR cache still said 1 unresolved afterwards; GraphQL `reviewThreads` confirmed resolved by pozyx.

- Merge: Martin merged #17 himself on GitHub (33e5bdd, 22:22); #1 closed automatically via "Fixes #1".
  He chose to skip the review.md approval-line edit before merging (the merge click is the approval record);
  **TODO for the journal commit:** set review.md to "Merge approved by Martin on 2026-12-05 (merge click, line
  added afterwards)", and point finding 2 (`@key`) at #18. Lesson: an approval line in a file has to land on the branch *before* the merge, which
  is awkward; the GitHub merge record may be the better gate artefact.

## Hooks PR (#16)

- `git push` (ask rule) prompted in auto mode; Martin read it this time before approving.
- Checks green: build-and-test 27 s, claude-review 36 s, ran without a manual approval. claude-review said
  "No issues found" on ~400 lines of new security-relevant Python in 36 s: a quick pass, not a deep review.
- **Deny-once test (carried over from Pass 1): done.** Claude ran `gh pr merge 16 --merge` in auto mode;
  the `ask` rule prompted, Martin read it and denied. Claude got "The user doesn't want to proceed" and
  stopped; PR stayed open. So the content-scoped `ask` rule does fire in auto mode, and the gate holds
  when the human reads it.

