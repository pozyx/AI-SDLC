# Claude Code ↔ GitHub Copilot ↔ OpenAI Codex

One line per concept. *(unverified)* means it wasn't checked against current docs.

| Concept (pass) | Claude Code | GitHub Copilot | OpenAI Codex |
|---|---|---|---|
| Project instructions (P0) | `CLAUDE.md` (+ `CLAUDE.local.md`, `~/.claude/CLAUDE.md`, `@imports`) | `.github/copilot-instructions.md` *(unverified)* | `AGENTS.md` *(unverified)* |
| Path-scoped instructions (P0) | `.claude/rules/*.md` with `paths:` frontmatter | `.github/instructions/*.instructions.md` with `applyTo:` *(unverified)* | Nested `AGENTS.md` in subdirectories *(unverified)* |
