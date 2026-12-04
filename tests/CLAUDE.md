# Tests

- xUnit. Service tests use `TestDb`: a real in-memory SQLite database with migrations applied, kept
  alive by an open connection. Don't use mocks or the EF in-memory provider for data access.
- Name tests `Method_Condition_ExpectedResult` (e.g. `Add_RejectsEmptyTitle`).
- For a bug: write the failing test first, then fix.
