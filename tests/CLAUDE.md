# Tests

- xUnit, in `tests/TodoApp.Tests/`. Service tests use `TestDb`: a real in-memory SQLite database with migrations
  applied, kept alive by an open connection. Don't use mocks or the EF in-memory provider for data access.
- Business rules are tested through `ITodoService` / `TodoService` over `TestDb`. A bUnit page test (like
  `HomePageTests`) only for what lives in the page: rendering, wiring, what the user sees.
- Name tests `Method_Condition_ExpectedResult` (e.g. `Add_RejectsEmptyTitle`).
- Control time with `FixedClock`: the app takes it from the injected `TimeProvider`. When time has to pass in the test, so that a
  timer fires (e.g. the midnight refresh), use `ManualClock` and its `Advance`.
- A test-first stub for a member that doesn't exist yet throws `NotImplementedException`.
- bUnit: `Find` the element again after any re-render; a held element goes stale, like a browser snapshot.
