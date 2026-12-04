# Pass 0: raw notes (input for pass-0.md)

## Usage at the start of Pass 0 (2026-12-03)

Shared account limits: these also count Martin's other Claude use, so treat them as a rough guide.
- 5-hour limit: 4% (resets 8:50 PM)
- Weekly, all models: 4% (resets Mon 4:00 PM)

This session only, so these can be relied on:
- Cost $0.43, API time 41s, model Opus 5.5 (100%), cache hit 94%
- Tokens: input 18, output 3.5K, cache read 443K, cache write 29.5K

Breakdown over the last 24h (this machine only):
- 74% "always on context"
- MCP "Progress": 38%

Observation: most of the cost is context that's loaded on every turn (the system prompt, tool
definitions and the many MCP connectors), not the work itself.

## Martin's exploratory test of v0 (2026-12-04)

Martin's words:
> bug: removing completed task decreases the counter again - so it's double counted (removal +
> completion) incorrectly..... this cause wrong remaining counter (and it can go to negative numbers)
>
> nothing else I see right now

(Compare with the issue list when the issues are created later in Pass 0, and with the answer key in Pass 6.)

## /memory in the desktop app (2026-12-04)

In the Claude desktop app (Code tab), `/memory` only showed "Saved by Claude" (auto memory, which
was empty). It did not list CLAUDE.md files as the CLI docs describe. Lesson: the desktop app and
the CLI differ, so check in the terminal `claude` too. Also: CLAUDE.md was written mid-session,
so the current session hasn't loaded it. Memory files load at launch.

## /memory and /context in the terminal CLI (2026-12-04)

- `/memory` (CLI): Auto-memory on; Project instructions `./CLAUDE.md` → `docs/claude/tutor-mode.md`
  (@-imported); User instructions `~/.claude/CLAUDE.md`.
- `/context`: Memory files = **2 files, 531 tokens** (CLAUDE.md + tutor-mode.md). For comparison:
  system tools 24.1k, skills 10k (86 skills), system prompt 4.8k, MCP tools 710 (121 tools loaded on demand).
- After reading `tests/TodoApp.Tests/TestDb.cs`: Memory files was still 2 files / 531 tokens.
  This matches the docs: subdirectory CLAUDE.md files are injected alongside the file read (so they
  count under Messages) and aren't listed under "Memory files".
  Martin: "I don't see difference before/after TestDb.cs load".
- Takeaway: the trimmed CLAUDE.md is cheap (531 tokens). The big fixed costs are tools and skills.

## Things explained so far (raw material for the guide / blog)

- **SDK pinning:** `global.json` pins the .NET SDK so local and CI builds match. `rollForward: latestFeature` still allows newer 10.0 patch releases.
- **"Latest" isn't always right:** `dotnet add package` picked EF Core 11, which targets .NET 11 only. Pin to the 10.0.x line. This is a concrete case of "verify before you claim".
- **Local dotnet tools** (`dotnet-tools.json`): `dotnet tool restore` gives every clone, and CI, the same `dotnet-ef` version.
- **Migrations vs EnsureCreated:** migrations upgrade an existing database when the schema changes. EnsureCreated creates the schema once and never changes it.
- **TimeProvider:** inject the clock so tests can control time (this will matter for dates later).
- **Tests on a real SQLite database held in memory** (connection kept open) rather than mocks: they behave like the real database.
- **Exploratory testing found a bug that 8 passing tests missed.**
- **CLAUDE.md is loaded on every turn**, so keep it lean (docs: under 200 lines). It's guidance, not enforcement (use hooks or permissions for that). Files don't override each other: they're all added together, and Claude may pick either side of a contradiction.
- **Memory kinds and when they load:** managed, user, project, local (`CLAUDE.local.md`), subdirectory (on demand), `@imports` (load with the file that imports them, so they don't save context), `.claude/rules/` (unscoped = at launch; `paths:` = on demand), auto memory (separate, not in the repo).
- **`/init`** drafts a CLAUDE.md that's too long. The lesson is the trimming and splitting.
- **Desktop app vs CLI:** `/memory` differs; memory files load at launch, so edits only take effect in a new session.
- **Measuring context:** `/context` shows the memory files (531 tokens) are cheap; tools (24k) and skills (10k) are the big fixed costs. On-demand files show up under Messages, not Memory files, so to check one loaded, ask Claude what it was told.

## Decision: auto memory (2026-12-04)

Off for this repo, so every instruction is in tracked, reviewed files. Martin's reason: he doesn't want
opaque, untracked structures. Exception: in Pass 4 we test "auto memory as an inbox" with a
`/triage-memory` skill (added to the plan). Learned: Claude decides by itself what to save; nothing moves
memories into CLAUDE.md for you; it can be reviewed through `/memory` → open folder (plain Markdown).

## Settings and permissions (2026-12-04), from code.claude.com/docs (settings, permissions, permission-modes)

- Scopes, highest first: managed > CLI flags > `.claude/settings.local.json` > `.claude/settings.json` > `~/.claude/settings.json`.
  Arrays like `permissions.allow` **merge** across scopes; single values take the highest scope.
- Rules are checked deny → ask → allow; the first match wins. A deny anywhere beats an allow anywhere. Allow can't carve an exception out of a deny.
- Bash rules match the **command text**, not what actually runs. They aren't a security boundary (`sh -c 'curl …'` gets past `Bash(curl *)`). Compound commands (`a && b`) need every part to be allowed.
- Path rules use gitignore syntax: `/x` is relative to the settings file, `//x` is absolute, `./x` is relative to the cwd. A Read deny also blocks Edit/Write.
- Modes: default (manual), acceptEdits, plan, auto (a classifier reviews each action), dontAsk, bypassPermissions (no prompts and no protection against prompt injection; containers/VMs only). Shift+Tab cycles through them.
  `auto`/`bypassPermissions` in project settings are ignored (on purpose: a cloned repo can't switch off your prompts).
- `autoMemoryEnabled: false` can be set per project.
- `settings.local.json` is only git-ignored automatically (via the global excludes) if Claude Code created it, so we added it to `.gitignore` as well.
- Live test: Claude tried to read `docs/.answers/planted-bugs.md` → "denied by your permission settings". The deny rule took effect immediately, mid-session (hot reload).
- Deny rules block in **every** mode, including bypassPermissions (docs). Bypass skips the prompts and the protected-path checks, not the denies. But a deny only catches what it matches: `Read(...)` doesn't catch `cat` through Bash, and that gap matters most in bypass, where nothing prompts. Not tested in bypass (it should only be run in a container).
- Martin tested it: asked Claude to read the answer key → denied; Claude didn't try another route.
- `gh` token needed the `workflow` scope to push `.github/workflows/*` (a GitHub safeguard): `gh auth refresh -h github.com -s workflow`.
- Ask rule check: Martin first didn't remember a prompt on `git push`, then remembered that it **did** ask. The project `ask` rule works in the desktop app's auto mode.
- Docs confirm it: in auto mode, ask rules that match a command's text (like `Bash(git push *)`) always fall back to a prompt; the classifier doesn't decide them. Project `deny`/`ask` apply immediately; project `allow` only applies once you accept the workspace trust dialog (allow grants capability, deny/ask only restrict). Settings files are hot-reloaded. In the desktop app, the mode picked for a folder outranks `defaultMode` in project settings.

## Branch protection: Option A chosen (2026-12-04)

Ruleset "main protection" (id 28764830, copy in `.github/rulesets/main.json`): PR required with **0 approvals**,
`build-and-test` required (pinned to the GitHub Actions app, integration_id 15368, so another app can't fake the check),
conversations must be resolved, no force push, no deletion, **no bypass for anyone**.
Martin's merge click after reading `review.md` is the human gate. The Claude review job becomes a required check once it exists.
Known limitation: a required check proves the review *ran*, not that it *passed*.
Why not B: a ruleset bypass skips every rule in that ruleset (including failing CI), so it builds a habit of bypassing.

## Claude in GitHub, from code.claude.com/docs (github-actions, authentication, code-review)

- `/install-github-app` (CLI): installs the Claude GitHub App, lets you pick workflows (@claude mentions and/or PR review), creates the secret (`CLAUDE_CODE_OAUTH_TOKEN` for a subscription, or `ANTHROPIC_API_KEY`), and opens a **PR** with the workflow files.
- `claude setup-token`: a **one-year** OAuth token, printed once and not saved. Tied to the subscription of the person who created it; runs use the subscription, not API billing (whether they count against Pro limits isn't stated explicitly).
- The Claude GitHub App requests broad permissions (contents, issues, PRs, workflows, actions, …). GitHub doesn't let you accept only part of them.
- Security: only users with write access can trigger it; bots are rejected unless allowed; fork PRs on public repos get no secrets.
- Managed **Code Review** is Team/Enterprise only. Multi-agent, runs on Anthropic's servers, no workflow file, posts a "Claude Code Review" check, never blocks or approves. On Pro we build the same loop with `claude-code-action@v1` and the official `code-review` plugin.

## PR #9: workflows from /install-github-app (2026-12-04)

- Martin ran `/install-github-app` in the terminal: picked both workflows, a subscription token, confirmed (the default selection was "No, cancel"). Result: PR #9 plus the `CLAUDE_CODE_OAUTH_TOKEN` secret.
- `claude-review` showed **green in 11s without reviewing anything**. Log: "Workflow validation failed. The workflow file must exist and have identical content to the version on the repository's default branch." This is a security feature: a PR can't change the review workflow and run it with your token (for example to print the token). Consequence: **a green check ≠ a review happened**, especially on PRs that touch workflows.
- The generated files use `actions/checkout@v4` (Node 20 deprecation warning) and the plugin marketplace `anthropics/claude-code.git` (the docs example uses `claude-plugins-official`).
- Job permissions are read-only. Writes (comments, pushes) go through the Claude GitHub App's token, obtained via `id-token: write`.
- PR #9 merged by Martin. `claude-review` added to the ruleset as a required check (next to `build-and-test`). The next PR is the first one Claude actually reviews.
- Q&A: can strangers use up my Pro usage? No: fork PRs get no secrets; the action refuses `@claude` from users without write access (docs, not tested); first-time contributors' workflows need approval. Pass 5 idea: test this with a second account.
- First real review (PR #10): the run took 36s, Claude 9s / 5 turns, model claude-sonnet-5-5, cost $0.06 (counted against the subscription, not billed), "No buffered inline comments" → no findings, so **no comment at all**. Silence is ambiguous: it doesn't say "reviewed, found nothing". Idea for Pass 1: make the review always post a short summary (or a sticky comment) so "no objections" is visible.

## Usage at the end of Pass 0 (2026-12-04)

Shared limits (also count Martin's other use): 5-hour 4% (the window reset in between), weekly 4% → 8%.
This session: cost **$10.35** equivalent (subscription, not billed), API 18m 1s, active 13m, Opus 97% / Haiku 3%, cache hit 98%.
Tokens: input 390, output 81.3K, **cache read 18.7M**, cache write 398.5K. The claude-code-guide subagent: 5% of the session.
"Lines +122 −0" only counts edits made with the Edit/Write tools. Most files were written through Bash heredocs, so the figure undercounts a lot.
Observations: almost all the cost is re-reading the cached context on every turn (18.7M), not output. Long sessions with many short turns cost more than the work itself. The Claude reviews in GitHub (~$0.06 each) aren't counted here.

## Journal interview (Martin's answers)

**Q1. What clicked?**
> I understood how my Claude subscription could be used on GitHub server, I did not know that. Also I was not familiar with GitHub workflows. It was good to see how all fits together.

**Q2. What's unclear?**
> I am interested to learn whether the github issues will completely replace intent.md, spec.md, etc... which were mentioned in SDLC course

(Short answer given: no. The issue is the intake (the request, as a user would put it); intent/spec/plan are versioned files in the repo, reviewed in the PR and read by Claude locally. Pass 1 tests this in practice; review the question again in the Pass 1 journal.)

> (on the answer) I see, that was useful to know. Interesting, I am keen to learn about it in next stages.

**Q3. What would you do differently?**
> I think it was fine, it was mostly SDLC scaffolding anyway. So let's see how next stages are.

**Q4. What would you tell a colleague?**
> I learned how to set up GitHub repo and integrate it with GitHub actions/workflow including Claude integration (PR reviews).
