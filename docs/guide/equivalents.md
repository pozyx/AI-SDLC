# Claude Code ↔ GitHub Copilot ↔ OpenAI Codex

One line per concept. *(unverified)* means it wasn't checked against current docs.

| Concept (pass) | Claude Code | GitHub Copilot | OpenAI Codex |
|---|---|---|---|
| Project instructions (P0) | `CLAUDE.md` (+ `CLAUDE.local.md`, `~/.claude/CLAUDE.md`, `@imports`) | `.github/copilot-instructions.md` *(unverified)* | `AGENTS.md` *(unverified)* |
| Path-scoped instructions (P0) | `.claude/rules/*.md` with `paths:` frontmatter | `.github/instructions/*.instructions.md` with `applyTo:` *(unverified)* | Nested `AGENTS.md` in subdirectories *(unverified)* |
| Plan mode: read-only research, plan approved before edits (P1) | Plan mode (`Shift+Tab`, `/plan`, mode picker) | Plan agent in VS Code chat *(unverified)* | `/plan` or "read-only" approval mode *(unverified)* |
| Agent drives a real browser to verify (P1) | Chrome DevTools MCP / Claude in Chrome | Agent mode + Playwright MCP *(unverified)* | Browser/computer use in Codex cloud tasks *(unverified)* |
