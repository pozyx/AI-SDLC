# Tests

- xUnit. Service tests use `TestDb`: a real in-memory SQLite database with migrations applied, kept
  alive by an open connection. Don't use mocks or the EF in-memory provider for data access.
- Name tests `Method_Condition_ExpectedResult` (e.g. `Add_RejectsEmptyTitle`).
- For a bug: write the failing test first, then fix. Commit the red tests **on their own** before the fix (feature or
  bug), so the history shows they came first. Commit them in the same turn as the fix: the Stop hook won't let a
  turn end on red.
- bUnit: re-find elements after any re-render (`Find` again); a held element goes stale, like a browser snapshot.
- When a test turns green, check *why*: a fix can make a test pass without exercising what its name claims.
