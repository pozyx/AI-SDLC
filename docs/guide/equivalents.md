# Claude Code ↔ GitHub Copilot ↔ OpenAI Codex

One line per concept. *(unverified)* means it wasn't checked against current docs.

| Concept (pass) | Claude Code | GitHub Copilot | OpenAI Codex |
|---|---|---|---|
| Project instructions (P0) | `CLAUDE.md` (+ `CLAUDE.local.md`, `~/.claude/CLAUDE.md`, `@imports`) | `.github/copilot-instructions.md` *(unverified)* | `AGENTS.md` *(unverified)* |
| Path-scoped instructions (P0) | `.claude/rules/*.md` with `paths:` frontmatter | `.github/instructions/*.instructions.md` with `applyTo:` *(unverified)* | Nested `AGENTS.md` in subdirectories *(unverified)* |
| Plan mode: read-only research, plan approved before edits (P1) | Plan mode (`Shift+Tab`, `/plan`, mode picker) | Plan agent in VS Code chat *(unverified)* | `/plan` or "read-only" approval mode *(unverified)* |
| Agent drives a real browser to verify (P1) | Chrome DevTools MCP / Claude in Chrome | Agent mode + Playwright MCP *(unverified)* | Browser/computer use in Codex cloud tasks *(unverified)* |
| Subagents: own context, own tools/model, delegated by description (P3) | `.claude/agents/*.md` (frontmatter: `description`, `tools`, `model`, `hooks`) | Custom agents (`.github/agents/*.agent.md`) *(unverified)* | Subagents / custom agents in `~/.codex` *(unverified)* |
| Parallel sessions in git worktrees (P3) | `claude -w <name>`, desktop Worktree toggle, `.worktreeinclude` | Background agents in separate worktrees (VS Code) *(unverified)* | Codex cloud tasks run in isolated containers; local: manual `git worktree` *(unverified)* |
| Session woken by PR events: failed CI, conflict, comment (P3) | Desktop app Auto-fix | Copilot coding agent responds to PR review comments *(unverified)* | Codex code review / `@codex` on PRs *(unverified)* |
