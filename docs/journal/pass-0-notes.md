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
