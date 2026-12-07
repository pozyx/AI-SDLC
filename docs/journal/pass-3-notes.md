# Pass 3: raw notes (input for pass-3.md)

Items: F2 tags (#4), F3 search (#5), B2 blank title (#2), in parallel worktrees; plus custom subagents.

## Usage baseline (start of Pass 3, 2026-12-05 22:54)

- 5-hour limit 68% (resets 23:20; same window as Pass 2, which started it at 39%), weekly 19% (resets Mon 16:00).
  Pass 2 ended near weekly 15–19%.
- This session so far: $0.52, Opus 94% / Haiku 6%, cache hit 93%.
- One docs lookup by the `claude-code-guide` subagent (Haiku, ~74K tokens, 10 tool calls, 39 s) = **19% of this
  session's usage**. The per-subagent line in `/usage` makes a subagent's cost visible.

## Docs check: worktrees and subagents (2026-12-05)

Differences from the plan, found by `claude-code-guide` (code.claude.com/docs: worktrees, desktop, sub-agents, hooks):
- `claude --worktree <name>` / `-w` exists. Creates `.claude/worktrees/<name>/` on branch `worktree-<name>`;
  `worktree.baseRef` default `"fresh"` = branch from `origin/main`, not local HEAD.
- Desktop app: worktree is opt-in per session (toggle), not automatic; archiving the session cleans it up.
- Gitignored files are not copied unless listed in `.worktreeinclude`; removing a worktree deletes them.
- Exit: unnamed + clean worktree is removed automatically; named or with changes → keep/remove prompt.
- Subagent frontmatter has more than the plan lists: `disallowedTools`, `permissionMode`, `maxTurns`, `skills`,
  `mcpServers`, `hooks`, `memory`, `background`, `effort`, `isolation: worktree`, `color`, `initialPrompt`.
  `model`: `haiku` / `sonnet` / `opus` / `fable` / full id / `inherit`. Unknown fields are silently ignored.
- Agent files load mid-session (no restart). Subagents can nest (3 levels by default).
- Checking invocation: transcript, `/agents`, `/usage` per-subagent share, `SubagentStart` / `SubagentStop` hooks.
- No Pro-specific guidance on parallel sessions; each session and subagent sends its own requests.

## Built-in Explore run (2026-12-06)

- Martin's prompt: trace a task from the add form to the DB, file:line only. Claude rewrote it for the agent
  (added: don't open the answer key, ~250-word cap): the subagent sees Claude's prompt, never the conversation.
- Explore (Opus, parent model): 2 tool calls, ~29.6K tokens, 14 s. Answer: ~25 file:line refs, 5 sections.
  Claude spot-checked 4 refs (Home.razor form + AddAsync, TodoService sort + save, Program.cs registration): all exact.
- Gap found: the report also named the code cause of B2 (a planted bug that is one of this pass's work items).
  Claude withheld that line from Martin so B2's own session finds it. A general-purpose explorer can't know which
  findings are spoilers; `codebase-explorer` should answer only the question asked, not diagnose.
- `/usage` after it: **Explore 12%** of the session vs **claude-code-guide 7%** (it was 19% when it was the only one;
  shares shrink as the session grows). Explore used ~2.5x *fewer* tokens (30K vs 74K) yet cost ~1.7x *more*:
  Opus vs Haiku. Model choice outweighs token count, so it's the main lever for a cheap `codebase-explorer`.
- Martin asked: would Claude have used Explore unasked? Probably not here: Explore's description is for broad
  fan-out searches, and CLAUDE.md says explore directly in this small repo. Explicit request = predictable run.
- Martin asked: why a custom explorer when Explore exists? Docs (sub-agents.md "What loads at startup"):
  **Explore, Plan and web-fetch skip CLAUDE.md** (and the git status) "to keep research fast and inexpensive";
  custom and general-purpose subagents load all CLAUDE.md levels + @imports (`omitClaudeMd: true` opts out;
  path-scoped rules and subdirectory CLAUDE.md still load when files there are touched). So built-in Explore has
  never seen the sealed-answer-key rule: the only protection was the line Claude added to its prompt.
- Model for one call: Martin just says so in words; Claude sets the Agent tool's `model` alias. Precedence:
  per-call alias > frontmatter `model` > `CLAUDE_CODE_SUBAGENT_MODEL` > parent. Correction to what Claude said:
  the env var alone does **not** change Explore/Plan; it needs `CLAUDE_CODE_SUBAGENT_MODEL_FORCE=1`.
- Martin asked: are there "dormant" agents? A finished subagent stops but its transcript is kept; Claude can resume
  it by id (SendMessage) with its context intact: the docs follow-up took 3 tool calls instead of 10. Not a parallel
  session: only the parent talks to it, Martin can't list or address it (`ListAgents` didn't show finished subagents;
  it did show Martin's own Remote Control session). Each resume re-sends the whole transcript; gone with the session.
- Resume vs fresh is Claude's judgement call (the Agent tool's own guidance nudges toward resuming a docs agent).
  Martin can steer it in words ("ask the same docs agent", "fresh agent"). Rule of thumb: resume for follow-ups on the
  same material; fresh for an unrelated topic, a long costly transcript, or an unbiased view (reviews).
- Finding for F2/F3: no filtering exists anywhere yet; the list is sorted in the service and new items are appended
  in the page without re-sorting.

## Custom agent 1: codebase-explorer (2026-12-06)

- `.claude/agents/codebase-explorer.md`: Haiku, tools Read/Grep/Glob (no Bash), `omitClaudeMd: true` with its own repo
  map + rules ("locate, don't judge", never open the answer key), `maxTurns: 15`, fixed file:line answer format.
  The answer key also has a hard layer: `deny: Read(./docs/.answers/**)` in settings.json applies to subagents too.
  Trade-off: `omitClaudeMd` skips root CLAUDE.md files only; `tests/CLAUDE.md` still loads when it reads tests.
- Picked up mid-session: it appeared in Claude's agent list on Martin's next message, no restart.
- Same question as Explore, passed **verbatim** (no rules added by Claude this time).
- Result: Haiku, 8 tool calls, ~16K tokens, 11 s (Explore: Opus, 2 calls, ~30K, 14 s). ~25 refs, more detailed
  than Explore (sub-line numbers). Claude spot-checked 11 refs: all exact.
- Discipline: described the title validation neutrally (what each check is), no judgement, no B2 spoiler. Report
  shown to Martin in full.
- `/usage` after it (shares of this session): claude-code-guide 6% (two runs), Explore 6%, **codebase-explorer 1%**.
  Same question, same answer quality: ~6x cheaper. Haiku + a narrow prompt did it, not fewer tool calls (it made 8 vs 2).

## Custom agent 2: test-writer (2026-12-06)

- `.claude/agents/test-writer.md`: Sonnet, Read/Grep/Glob/Edit/Write/Bash, loads CLAUDE.md (needs commands + test
  rules), `maxTurns: 30`. Writes tests per AC (`// ACn`), runs them, reports red **for the right reason** per test.
- Conflict found: CLAUDE.md imports tutor mode ("ask, don't guess"), but a subagent can't ask Martin; the prompt
  says tutor mode isn't for it and ambiguities go into the report.
- "Only tests/" is a prompt rule; `tools` can't restrict paths (a frontmatter PreToolUse hook could; left out).
- C# red-first problem: a test calling a missing member breaks compilation of the whole test project, so nothing
  runs. **Martin chose: allow throwing stubs** (`NotImplementedException`) in src/. Limit Claude added: no stubs on
  EF entities / DbContext / migrations: an entity property without a migration makes every DB test fail (the column
  doesn't exist), which is red for the wrong reason. Such tests get reported as "needs entity + migration first".
- To observe: the project Stop hook shouldn't fire when a subagent finishes (that's SubagentStop), so test-writer can
  hand back red; the main session's turn still can't end on red (same as B1).

## Custom agent 3: code-reviewer, design (2026-12-06)

- Problem: reading the diff needs `git diff` = Bash, which breaks "read-only". Docs (sub-agents, permissions):
  `tools:` takes tool names only (no `Bash(git diff *)` documented); a specifier in `disallowedTools` removes the
  **whole** tool. Command-level limits come from `permissions` rules or hooks.
- Settings-level permission rules and PreToolUse/PostToolUse hooks **do apply inside subagents** (so guard_bash and
  the answer-key deny cover them). Frontmatter hooks run only while that agent is active (and only in a trusted folder).
- `permissionMode` in frontmatter is ignored when the main session is in auto / acceptEdits / bypass mode: this
  session runs in auto mode, so an agent can't be made *stricter* that way here.
- **Martin chose: Bash + a git-only hook.** `.claude/hooks/reviewer_git_only.py`, registered in the agent's own
  frontmatter (`hooks: PreToolUse: matcher Bash`), so it runs only while code-reviewer is active. Allows one plain
  read-only git command (diff/log/show/status/merge-base/rev-parse/ls-files/blame); denies shell operators, global
  git options (`-c core.pager=...`), `--output`/`--ext-diff`, and anything mentioning the answer key (`git show
  main:<answer key>` would bypass the Read deny rule, which only covers the Read tool). 22 new cases in
  test_hooks.py, all pass; guard_bash still applies on top.
- code-reviewer: Sonnet, loads CLAUDE.md, checks correctness → spec ACs → rules → tests; "no findings" is valid;
  description says "start a fresh instance for each review" (unbiased view).

## code-reviewer first live run (2026-12-06): reviewing its own branch

- Martin's prompt passed verbatim. Sonnet, 7 tool calls, ~20.6K tokens, 37 s.
- **Hook proven live:** its `git diff main...HEAD | head` was denied with "PreToolUse:Bash hook error:
  reviewer_git_only: one plain git command only…"; the same diff with `--stat` ran. Frontmatter hooks fire in subagents.
- 5 findings; Claude checked each (without touching the answer key):
  1. Glob pathspecs bypass the `.answers` substring check (`'docs/.ans*'`): **real**; git expands pathspec globs
     (checked on `src/TodoApp/Prog*`), and so does the shell for unquoted globs.
  2. code-reviewer/test-writer prompts lack the answer-key rule: **false positive**; both load CLAUDE.md, which has
     it (line 10), plus the settings Read deny. The reviewer didn't account for what it had loaded.
  3. Abbreviated flags (`--ext-d`) slip through: **false**; git 2.53 rejects them (tested). But `--no-index`
     (diff files outside the repo) and `blame --contents` (prints any file): **real**, they bypass deny rules.
  4. Hook fails open (crash or missing python3 = non-blocking error, command runs): **real**.
  5. No regression cases for 1 and 3: **real**.
- Unasked, it named the bigger limit itself: the answer key is tracked in git, so `git log -p` / `git show <old
  commit>` can print it with no path in the command. **No text filter can seal content that is in git history.**
  Same lesson as Pass 2's guard_bash: a guardrail against accidents, not a seal.
- 3 of 5 findings real and useful, 1 half-right, 1 false positive: a reviewer's findings need checking, like Explore's refs.
- **Fixed (Martin chose to), red first:** 10 new cases (7 commands + 3 bad inputs); 9 failed, incl. "not json"
  → no decision (fail-open confirmed). Hook now denies `* ? [`, `--no-index`, `--contents`, and denies on any
  error (try/except). 32/32 reviewer cases pass. Cost: `'src/*.cs'` pathspecs are no longer allowed (name paths).
  Still open: a missing `python3` can't be caught by the script itself. Git-history limit documented in the hook.

## Trigger tests: fresh session, agent names not mentioned (2026-12-06)

- Run in a fresh desktop session ("Overdue task logic") on pass3/agents, so the judge knows only the descriptions.
  Claude read its transcript afterwards with the session tools (`list_sessions` + `list_events`): no copy-paste needed.
- Martin saw no agent blocks and wasn't sure he'd missed them. He hadn't: **0 of 3 delegated.**
  1. "Where does the app decide overdue…" → searched itself (1 Bash call, 2 turns). Expected codebase-explorer.
  2. "Check every AC in 1-remaining-counter has a test…" → did it itself, then *recommended* test-writer by name
     ("ask for it by name next time"). It saw the agent and chose not to use it.
  3. "Review the changes first" → reviewed itself (Opus), no code-reviewer.
  4. "What does the Stop hook do" → no agent. Correct.
- Likely causes: CLAUDE.md says "small repo, so explore and plan directly. Use one when its output would be big…",
  which outranks a description; tasks were small; the descriptions say when they *can* be used, not "use proactively".
- Side result: the self-review (Opus) found a **new real gap**: quote splitting (`'.ans''wers'`, `.ans\wers`,
  `".ans"wers`) gets past the `.answers` text check in reviewer_git_only.py **and** guard_bash.py, because bash joins
  the pieces before git runs. Fix idea: check the shlex tokens, not the raw text. (code-reviewer missed this one.)
- **Loop closed:** (1) quote-splitting fix in both hooks, red first (7 cases), 2cb7068. The new token check then
  denied Claude's own multi-line commit message (guard_bash parses line by line, so quotes spanning lines lose their
  context): a false positive like Pass 2's; workaround `git commit -F <file>`. (2) CLAUDE.md subagent line now names
  when to delegate to each project agent "without being asked"; descriptions say "use proactively … instead of …
  in the main session". Retest in a *new* fresh session (CLAUDE.md is read at session start).

## Trigger retest: new fresh session "Agents invocation test 2" (2026-12-06)

- **3 of 3 delegated, negative case correct.** Explorer prompt → codebase-explorer. AC-coverage prompt →
  test-writer (4 tool calls, ~21K tokens; found all ACs covered, wrote nothing). Review prompt → a fresh
  code-reviewer ("Before a PR, CLAUDE.md asks for a fresh code-reviewer"). Stop-hook question → no agent.
  Each time the session *said* why it delegated, quoting CLAUDE.md: the project instruction did the work.
- The main session checked the reviewer's findings before passing them on (and ran one to confirm it).
- Its code-reviewer found that **`git blame` accepts abbreviated options**: `--cont=<file>` printed a file outside
  the repo and passed the hook. **Correction:** Claude's earlier "abbreviations: false" was tested on `git diff`
  only; diff/log/show reject them, but blame/status/rev-parse/ls-files accept them. Fix: blame dropped from the
  allowlist, `-O<file>` denied, `from __future__ import annotations` for old Pythons. 4 cases, red then green.
- Lesson: a verdict from one test generalises only as far as the test; Claude checked one subcommand and judged all.

## Agents PR (#20)

- `git push` (ask rule) prompted; pushed 7 commits. PR #20 opened; body lists fixed findings and known limits.
  No review.md (infra PR, same as hooks PR #16). App's PR status: bound, checks "HTTP 500" right after opening.
- Auto-fix couldn't be enabled from this session ("Claude Code doesn't run directly on this computer": WSL);
  Martin can switch it on in the app. build-and-test green in 41 s.
- **Martin asked: why didn't code-reviewer run before the PR?** Claude skipped it, silently: it judged the branch
  as already reviewed (2 code-reviewer runs + a fresh Opus review), though the last commit (d320ade) came after
  the last review. Also: this session started before the CLAUDE.md change (CLAUDE.md is read at session start).
  Lesson: instructions make delegation *likely*, not certain; a guarantee needs a mechanism (e.g. a PreToolUse
  hook on `gh pr create`, or a /review-work skill in a fixed PR routine: Pass 4).
- Martin asked: could a hook run code-reviewer before every PR? **A hook can't call a subagent**; inside a
  session only Claude calls the Agent tool. A hook can *force* it: SubagentStop (matcher code-reviewer) writes
  "reviewed at <sha>", PreToolUse on `gh pr create` denies until the marker matches HEAD. Limits: only PRs Claude
  opens via Bash; text match can be dodged; a review on every PR. Alternatives: hook runs headless `claude -p
  --agent code-reviewer` (slow, separate session); a skill like `/open-pr` (predictable when invoked, not enforced).
- **For Pass 4 (Martin's choice):** build the review-before-PR gate there, next to the hook vs skill comparison.
- Catch-up code-reviewer on the final diff (Sonnet, 4 tool calls, ~17K tokens, 22 s): no bugs; 1 real finding
  (docstring didn't list `-O` / blame removal) → fixed, 99c9f4f, pushed. 1 "maybe": abbreviated options on ls-files
  / rev-parse / merge-base; Claude tested `ls-files --exclude-fr=<file>`: accepted, but it only reads patterns,
  prints nothing of the file. Not a bypass.
- claude-review on #20: "No issues found", 0 inline comments. Three local reviews found 8 real issues on this branch
  between them; the GitHub review found none.
- Merge: Martin said "approve for merge" in chat; both checks green after the docstring push; Claude ran
  `gh pr merge 20 --merge` (ask rule prompted) → 64aae98. main now has the three agents; worktrees can start.

## Where we stopped (2026-12-06, end of day)

- Done: docs check, Explore vs codebase-explorer, three custom agents + reviewer hook, trigger tests (0/3 → 3/3),
  PR #20 merged. Pass 4 item: review-before-PR gate (hooks can't call subagents; a hook can only force Claude to).
- Next: worktrees for F2 (#4), F3 (#5), B2 (#2). Decide first: desktop "Worktree" toggle vs `claude -w`; branch
  names (`worktree-<name>` default vs `pass3/...`); how many sessions at once. Each worktree starts from origin/main.
- Archive the two trigger-test sessions ("Overdue task logic", "Agents invocation test 2") if not done yet.

## Usage at end of day 1 (2026-12-06)

- Weekly 19% → **27%** (+8 points, incl. the two trigger-test sessions). 5-hour 42% (window resets 23:40).
- This session: **$9.81**, Opus 97% / Sonnet 2% / Haiku 1%, cache hit 99%. Cache read **22.5M** tokens vs output 88.7K:
  the long main session re-reading its own context on every turn is almost the whole cost.
- Subagents by share: claude-code-guide 3%, Explore 1%, code-reviewer 1% (codebase-explorer below the list).
  All subagents together < 6%. Lesson: on Pro, the cost lever is the length of the main Opus session (compact /
  fresh sessions at gates), not the subagents. Relevant for 3 parallel sessions tomorrow.

## Day 2 (2026-12-07): worktree setup

- App settings (`get_settings`): this session runs in WSL, so desktop worktrees always go to `<repo>/.claude/worktrees/`;
  desktop branch prefix is `claude` → branches `claude/<name>` (CLI `claude -w <name>` gives `worktree-<name>`).
- Probe (detached `git worktree add` under `.claude/worktrees/`, then removed): the main checkout's `git status`
  shows `?? .claude/worktrees/`, so it needs a `.gitignore` entry before we start. Solution file is TodoApp.slnx,
  so a root `dotnet build` doesn't pick up worktree copies.
- Usage at day-2 start: weekly **0%** (the weekly window reset Mon 16:00), 5-hour 2%. This session went from $9.81
  to **$11.84** in a few turns after resuming: cache write 197.8K → 390.4K. The prompt cache had expired overnight,
  so the whole ~190K-token conversation was written to cache again. Resuming a long session the next day costs a
  full re-cache; a fresh session (with the notes file as memory) would have started cheap.
- Martin asked: can he switch between the CLI and the desktop app? Docs (desktop.md "Coming from the CLI"): each keeps
  its **own session list**; the app doesn't see terminal sessions. CLI→desktop via `/desktop` or `claude --desktop
  --resume <id>`; desktop→CLI via `/resume` in the app, **local only: not for WSL** (our case). Git-level worktrees
  are shared either way; the conversations are not. So: pick one interface per session.
- Martin asked: shouldn't Claude Code ignore its own worktrees? It doesn't. Live test with `claude -w probe-ignore -p`
  (Haiku): `.gitignore` and `.git/info/exclude` unchanged, `?? .claude/worktrees/` in main; the worktree was also
  **locked** (`git worktree lock`, needs unlock before remove). The docs tell users to add the line themselves.
  Small PR for it before creating worktrees.
- Cost note: the claude-code-guide agent's transcript is now ~110K tokens; each resume re-sends it. Next docs
  question → a fresh agent.
- **Correction (Martin):** "pick one interface per session" was wrong for his setup. He uses **Remote Control**: one
  live session in WSL (started in a terminal or the app) viewed and driven from the terminal, the desktop app or
  the phone, in sync. The docs' "no handoff for WSL" is about *moving* a session into the app's own list
  (`/desktop`, `/resume`), which Remote Control makes unnecessary. This session: started in the app, runs in WSL
  (`isRemote: true`), Remote Control on. Claude had mixed up the two mechanisms; Martin knew it worked from use.
- PR #21 merged on Martin's "approve for merge" in chat (both checks green).
- Branch names: Martin chose to rename to `pass3/<item>-<issue#>-<slug>` as each session's first step: the
  SessionStart hook and code-reviewer find the work item from `<issue#>-` in the branch name; `claude/<name>` has none.
- Parallel collision found before starting: both earlier verify runs used port 5299. Assigned: F2 5301, F3 5302,
  B2 5303. One Chrome (DevTools MCP) shared by three sessions: verify one at a time.
- 22:12: three desktop sessions running with the Worktree toggle: "Tags and tag filtering", "Search tasks by title",
  "Blank title task issue". The app named each worktree from the first prompt (`.claude/worktrees/pass3-f2-tags-b4a275`,
  branch `claude/pass3-f2-tags-b4a275`); each session then renamed its branch → `pass3/f2-4-tags`,
  `pass3/f3-5-search`, `pass3/b2-2-blank-title`, all at main 9ac830d. Main checkout's `git status` stays clean
  (the #21 ignore line works).
- Martin asked: ignored secret files and worktrees? A worktree is a fresh checkout: nothing git-ignored is copied.
  Options (docs, worktrees.md): **`.worktreeinclude`** (gitignore syntax, repo root) copies files that are both listed
  and ignored when Claude Code creates a worktree (documented for `claude -w`; desktop toggle not verified);
  **`worktree.symlinkDirectories`** links big folders (e.g. `node_modules`) instead of copying, so dependencies aren't
  installed once per worktree; a **`WorktreeCreate`** hook replaces creation entirely (then `.worktreeinclude` is not read).
  Trade-offs: a copy goes stale when the original changes; a symlink is shared by all worktrees; removing a worktree
  deletes its ignored files. This repo needs none: ignored are `todos.db` (fresh DB per worktree is what we want),
  hook state, plan drafts; no `.env`, no `settings.local.json` (would need `.worktreeinclude` if added).
  .NET note: NuGet packages live in a global cache (`~/.nuget/packages`), so each worktree's restore reuses them;
  only `bin/` and `obj/` are per worktree.
- Martin: in the F2 session, clicking spec.md gave an error (other sessions fine). Cause: that session wrote the link
  as `../../docs/work/4-tags/spec.md`; from the worktree folder that resolves to `.claude/docs/work/4-tags/spec.md`
  (doesn't exist) and points outside the session's folder, which the file pane won't open. The other two wrote
  `docs/work/<n>/spec.md`. A Claude slip in one session (likely confused by being nested inside the repo), not an
  app bug; the file itself is fine. Fix: ask that session to re-link it relative to its own working directory.
- Martin: all his in-flight questions and comments are journal input, not only the end-of-pass interview.
- Martin: **inconsistent approval buttons.** Some sessions show clickable buttons for a gate ("Approve"), others only
  ask in text. Cause: the buttons come from the app's next-step box, which Claude fills via a tool call at the end of
  a turn; whether it adds a question + buttons is Claude's choice each turn, so it varies between sessions. Not
  deterministic, and no hook can add buttons. Making it *likely*: a rule line ("at a gate, offer Approve / Change
  something buttons"). Tension with Pass 1-2: a one-click Approve makes reflex approval easier.
- Gate-buttons rule line: PR opened (branch pass3/gate-buttons); applies to sessions started after merge.
- PR #22 merged (approve for merge in chat, checks green). Repo doesn't allow GitHub auto-merge (enablePullRequestAutoMerge off).
- review.md check (Martin thought 2 of 3 listed code-reviewer): **all three do**. B2 (#24): 4 rows `code-reviewer`
  agent, F3 (#23): 5 rows, F2 (#25): 5 rows written as "code-reviewer (should fix N / nit)", easy to miss without the
  word "agent". The template's Source column still says only `Claude review / Martin / CI`; the sessions added the
  agent on their own. claude-review: "No issues found" on all three; every real review finding came from code-reviewer
  or verify. All three PRs carry "Approved for merge by Martin on 2026-12-07 (in chat)".
- Cross-session findings in the review notes: Chrome DevTools MCP profile shared → B2's verify couldn't open a browser
  while another session held it (candidate: `--isolated`); red-first lost when tests + code land in one commit (B2, F3:
  "commit red tests separately"); B2's plan predicted AC5 green before the fix, test-writer's red run showed it wrong;
  F2's two real bugs came from the browser, not 69 green tests (bUnit doesn't type key by key).

## To do at the journal step (Martin's choice: one PR with the lessons)

- `docs/templates/review.md`: Source column gets `code-reviewer`; one line that the table covers every review
  (before and after the PR).
- Red-first: commit failing tests separately before the fix (B2, F3): rule / template line.
- `docs/templates/spec.md`: text matching needs non-ASCII and wildcard-character cases (F3).
- `work-items.md`: a text box that acts on Enter is verified by typing in the browser, not `fill` (F2);
  stale-element rule also in `tests/CLAUDE.md` (F2).
- Ask Martin: Chrome DevTools MCP with `--isolated` for parallel sessions (B2; config change, his call).
- Pass 4: review-before-PR gate (hooks can't call subagents).
- Martin: none of the sessions offered to wait for CI and notify him; he had to watch and say "green". Why: the app
  tells Claude not to watch CI itself (no polling / `gh pr checks --watch`) but to leave it to Auto-fix, which wakes a
  session on a failed check, a conflict or a review comment (not on "all green"), and which Martin must switch on
  himself for WSL sessions. Two kinds of waiting: automated checks (minutes; review.md needs claude-review's result)
  vs human reviewers (hours; the PR is a handoff, an event should wake the session). Options: Auto-fix per PR (Martin),
  GitHub Actions notifications for "finished/green". Martin's own read: in a team, review is async, so a session
  waiting makes little sense: right for humans, less so for the 1-2 min checks.
- Martin asked for Claude's opinion, app guidance aside: Auto-fix or a session-run watch? Claude: for the short
  automated phase, the **watch** (one background `timeout 15m gh pr checks <n> --watch`; the session is idle and costs
  nothing while it runs, is woken when it exits, green or red, and goes on to review.md v1). Auto-fix only wakes on
  failures/comments, so "green" still needs a nudge. For the long tail (human comments, conflicts after other
  merges) Auto-fix is the right tool. They complement each other. review.md is a living record until merge: v1 after
  the automated reviews, a row per later human comment (row before resolve), merge-approval line last.
- **Journal-step candidate:** a work-items rule line "after opening a PR, wait for checks with a background
  `gh pr checks --watch` (with a timeout), then write review.md v1", a conscious override of the app's default.
- Reconsidered (Martin): does the app's "don't watch CI" guidance make sense here? Its likely reasons: token-costing
  poll loops, two watchers per PR, sessions stuck waiting. A single background `gh pr checks --watch` in a `timeout`
  avoids 1 and 3 (polling happens inside gh, the session wakes once); 2 is avoided by skipping the watch when Auto-fix
  is on. Decision for the journal-step PR: a **repo rule overriding the app default**, narrow: automated checks only,
  one background watch with ~15 min timeout, green → review.md v1, red → report; skip if Auto-fix is on; never wait
  for humans.
- Martin's goal, stated: the repo should teach **multi-user scenarios** too, simulating the real world, not only
  what saves work solo. Claude had judged Auto-fix by usefulness in a solo repo; by this goal it's worth trying.
  Suggested now: Auto-fix on F2 (#25) before B2/F3 merge, so the conflict "caused by colleagues" wakes the F2
  session; Martin gates the push (ask rule) and reviews the resolution. Later (Pass 4/5): Martin as another team
  member leaves a late inline comment; Auto-fix wakes the session; it answers, adds the review.md row.
- **Journal-step candidate:** add "simulate multi-user scenarios" to the plan (§1/§2 or per pass).

## Merge order (2026-12-07)

- Overlap: B2 = TodoService.cs (2 lines) + 2 test files. F3 = Home.razor, ITodoService, TodoService, app.css, same 2
  test files. F2 = 16 files incl. Home.razor, ITodoService, TodoService, app.css, migration, own test files.
- Order: **B2 → F3 → F2** (smallest first; the biggest absorbs the rest). Auto-fix on F2 (#25) before any merge.
- Found: the ruleset has `strict_required_status_checks_policy: false`, so GitHub doesn't require a branch to be up
  to date with main before merging: a PR could merge green against an *old* main (semantic conflict unseen).
  For this pass: update each branch with main and let CI rerun before merging. Journal-step candidate: turn strict on.
- Auto-fix: the Tags session also refused ("doesn't run directly on your computer, so only you can switch it on");
  Martin found the switch himself on the session's PR indicator in the app. Confirmed via the app: #25 auto_fix on,
  address_comments on. So the WSL limit is "Claude can't switch it on", not "it doesn't work". Merges started.
- Merges: Search session merged main into #23, conflict in tests/HomePageTests.cs (both appended tests), resolved.
  Tags session (#25, Auto-fix on) was woken after #23/#24 merged: it merged main (no rebase / force push, as Auto-fix
  requires), resolved Home.razor (tag filter AND search; moved the filter bar so it stays visible when the search
  matches nothing) and app.css, added a bUnit test for the combination, 107 tests green, pushed 356c680. It said on its
  own: "your earlier approval no longer covers what's on the branch", marked it superseded in review.md (finding 10),
  and asked again. It also named the product decisions hidden in the resolution (AND; empty-state wording).
  Not browser-checked. Martin: "Approve" → line written, pushed 0282b07; then "You merge it".
- Martin's mental model "Auto-fix wakes when main changes": corrected to "wakes when the PR *needs action*: a conflict
  (GitHub can't merge it any more), a failed check, a review comment". A main change that merges cleanly doesn't wake it.

## All three merged (2026-12-07 23:39)

- #24 (23:30) → #23 (23:35) → #25 (23:39). Issues #2, #5, #4 closed. Merged main: build 0 warnings, **107/107 tests**.
  All three worktrees clean, nothing unpushed. Martin had each session merge ("You merge it"), not the coordinator.
- From the sessions' closing messages:
  - Two sessions pinned the merge to the approved commit (`gh pr merge --match-head-commit`), so a push after the
    approval would make the merge fail; both first failed with a short hash (needs the full one), retried fine.
  - Search session: **the format_cs PostToolUse hook changed a conflict marker** while the conflict was still being
    resolved (hook ran on a .cs file mid-merge). Journal-step candidate: skip formatting when the file has conflict markers.
  - Blank-title session: verify found a due date kept after a refused add, saved with the next task: candidate issue.
  - Each session named the role Martin played at merge ("maintainer", "approver").
- Left: archive the three sessions (cleans the worktrees), optionally delete the remote pass3/* branches.

## Usage after the parallel part (2026-12-07, ~23:45)

- 5-hour **2% → 75%** in about 1.5 hours of three parallel sessions plus this coordinator. Weekly 0% → **10%**.
- This (coordinator) session: $11.84 → **$21.47**; cache read 22.9M vs output 36.8K. Mostly re-reading a long context.
- Last 24h (app's breakdown, approximate, overlapping): 100% from subagent-heavy sessions, **61% ran above 150K
  context**, 29% always-on context, **26% while 4+ sessions ran in parallel**. Items: "Progress MCP" 29% (same figure
  as always-on context: probably the app's own task-list/wrap-up tools counted as always-on, unverified; it was 14%
  in Pass 2 and unexplained), chrome-devtools MCP 8%, Sessions MCP 3% (this session reading the others'
  transcripts), test-writer 2%, Pull requests MCP 2%.
- The app's own tip: "Each subagent runs its own requests. Consider a cheaper model for simple subagents".
- Reading: subagents stay cheap; the big costs are long contexts (>150K) and parallelism. The coordinator session
  is the single most expensive thing in the pass.

## Interview (Martin's answers, lightly edited)

1. What clicked? "I finally saw the power of parallel agents running, and also how difficult it is for me to
   context switch between them. The power was great because they work independently on independent issues, so I
   liked that it's organised."
2. What confused you? "Worktrees are new to me. They didn't confuse me, but I need to practise working with them to
   understand them. There was a bit of annoyance at the inconsistency of the three sessions: each communicated
   slightly differently, so it wasn't unified."
3. What would you do differently? "Probably it's fine. Maybe I'd make the first part, creating the custom agents, a
   separate lesson: it was quite heavy, and combining both made it a long lesson."
   → Journal-step candidate: in the plan, split Pass 3 into 3a (subagents) and 3b (worktrees + parallel), for a rerun.
4. What would you tell a colleague? "Worktrees give you isolation without separately cloning the repo: a more
   efficient way, in one Git database. It's quite a powerful Git feature that not everyone knows about, and with AI
   it has even more use."
- Martin (after the interview): could each session show visually which SDLC phase it's in (colour / status line)?
  Options: phase derived deterministically from the work-item files (Status lines, which files exist, PR state via
  gh); shown via (1) session title prefix set at each gate (app tool; Claude-dependent), (2) sidebar sections per
  phase (Claude-dependent), (3) `statusLine` script in the terminal (deterministic; desktop support unknown), (4) a
  desktop-app mod (panel/band/status line; `plugin-authoring` skill, not yet opened). Proposed for Pass 4's plugin.
