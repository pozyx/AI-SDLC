# Verify: <title> (#<issue>)

Status: draft
Spec: [spec.md](spec.md), plan: [plan.md](plan.md). Verified on commit `<sha>`, <date>.

## Build and tests
`dotnet build && dotnet test` on `<sha>`: <passed / failed / skipped counts>.

## Acceptance criteria
<A row for every AC in the spec, and for every edge case no AC covers ("—" as its AC). "Covered by": the test names that
check it, and/or the browser step numbers below. An AC with neither is a finding.>
| AC | Covered by | Result |
|---|---|---|
| AC1 | `<TestClass.Method>`, step 1 | Pass / Fail / Not covered |

## Browser smoke test
Driven by Claude (Chrome DevTools MCP). App: commit `<sha>`, Development mode, port <port>, throwaway SQLite DB
(not `todos.db`). Setup: <what was in the DB at the start, if anything>.
<If a step needs proof that it can fail at all, e.g. a fix no test shows: the control, what was left out of it, and its port.>

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | | | Pass / Fail |

## Findings
<Every failed row, AC without coverage, or problem seen on the way: what happened, and what was done (fixed in `<sha>`,
or waived and why). "None." if there are none.>
1.

## Notes
<How steps were driven (typed keys or scripted events), anything that limits what a Pass means. Observations that aren't failures.>
-

Screenshot: [smoke-test.png](smoke-test.png)
