# Pass 1: raw notes (input for pass-1.md)

## Usage at the start of Pass 1 (2026-12-04)

Shared account limits: these also count Martin's other Claude use, so treat them as a rough guide.
- 5-hour limit: 8% (resets 10:00 PM)
- Weekly, all models: 9% (resets Mon 4:00 PM)

This session only, so these can be relied on:
- Cost $0.30, API time 17s, active 20s, model Opus 5.5 (100%), cache hit 90%
- Tokens: input 10, output 1.6K, cache read 256.1K, cache write 27.3K

Breakdown over the last 24h (this machine only, overlapping measures):
- 98% came from subagent-heavy sessions; 55% ran above 150K context; 30% always-on context
- MCP "Progress" 29%, `claude-code-guide` subagent 5%, `/init` 2%, MCP "Pull requests" 2%

Observation: "subagent-heavy" and "above 150K context" are new compared with Pass 0. That's the
Pass 0 session (long, with docs lookups through `claude-code-guide`). Context hygiene in this pass
should show up here.
