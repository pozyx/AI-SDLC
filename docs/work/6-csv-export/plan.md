# Plan: Export tasks to CSV (#6)

Status: approved by Martin on 2026-12-20 (in chat)
Spec: [spec.md](spec.md). Made in plan mode.

## Context
- `src/TodoApp/Services/TodoService.cs`: `GetAllAsync()` already returns every task in the default order
  (`CreatedAt`, then `Id`) with its tags sorted by name. That is exactly the export's rows. The service gets "today"
  from the injected `TimeProvider` (`clock.GetLocalNow()`, as `IsOverdue` does).
- `src/TodoApp/Components/Pages/Home.razor`: the "Sort by priority" button (`.todo-sort`) sits above the list. The
  page runs with global Server interactivity (`App.razor`), so a button handler runs on the server, not in the browser.
- `src/TodoApp/Program.cs` maps only the Razor components. There are no HTTP endpoints yet.
- Tests: `tests/TodoApp.Tests/` has service tests (`TodoServiceTests.cs` and others) and bUnit page tests
  (`PriorityPageTests.cs` and others), all over `TestDb` (in-memory SQLite) with `FixedClock`.
- No schema change: the export only reads.

## Design choices
- **The download comes from a small HTTP endpoint, `GET /export.csv`, linked from the page with
  `<a href="export.csv" download>`.** The browser downloads the file itself. No JavaScript, the Blazor circuit isn't
  involved, and nothing on the page can change (AC11). Turned down: a Blazor button that streams the file to the
  browser through JS interop. It needs a JS helper file and a round trip through the circuit, for no gain here.
- **All rules live in the service:** `ITodoService.ExportCsvAsync()` returns a new record
  `CsvExport(string FileName, byte[] Content)` (in `Services/`), with the file name and the finished bytes. The
  endpoint only hands them to `Results.File` with content type `text/csv`, so everything the spec says about the file
  is testable at the service level. Turned down: building the CSV in the endpoint or in the page.
- **UTF-8 with a byte-order mark (BOM)** at the start of the file. Without it, Excel reads UTF-8 as the local code page
  and garbles č and 🎄 (AC6). Calc and Sheets ignore it.
- **Line ends are CRLF (`\r\n`)**, the CSV standard (RFC 4180). Excel, Calc and Sheets read it, and so do tools that
  expect LF.
- **One cell rule for every column:** first the `'` prefix if the value starts with `=`, `+`, `-` or `@`, then quotes
  if it contains `,`, `"`, `\r` or `\n`, with inner `"` doubled. Done, Due date and Priority can never start with
  those characters, so applying the rule to every cell has the same result as applying it to Title and Tags only, with
  less code. The prefix comes before the quoting, so `-urgent, home` becomes `"'-urgent, home"` (AC8).
- **The file name and the BOM come from the service, not the endpoint**, so a test with `FixedClock` can check them.
- **The endpoint isn't unit-tested.** That would need the new test package `Microsoft.AspNetCore.Mvc.Testing` for
  three lines of mapping. The real download (file name, no page change) is checked in the browser in verify.

## Steps
1. **Tests first** (`sdlc:test-writer`, from the spec's ACs and this test plan). New `tests/TodoApp.Tests/ExportServiceTests.cs`
   (service) and `ExportPageTests.cs` (page). The writer stubs `ExportCsvAsync` and `CsvExport` (throwing) so the
   tests compile. Run them, see them red for the right reason, and commit them on their own.
2. **Service:** add `CsvExport` and `ITodoService.ExportCsvAsync()`. In `TodoService`: read the tasks with
   `GetAllAsync()`, write the header and one row per task (Title; Done `Yes`/`No`; Due date `yyyy-MM-dd` with the
   invariant culture, or empty; Tags joined with `", "`; Priority by name), each cell through one private helper that
   applies the cell rule above, rows ending in `\r\n`. Encode as UTF-8 with BOM. File name
   `tasks-<clock.GetLocalNow():yyyy-MM-dd>.csv`.
3. **Endpoint:** in `Program.cs`, `app.MapGet("/export.csv", …)` that calls `ExportCsvAsync()` and returns
   `Results.File(content, "text/csv", fileName)`, which sets the attachment header with the file name. Mapped before
   `MapRazorComponents`.
4. **Page:** in `Home.razor`, an `<a class="todo-export" href="export.csv" download>Export CSV</a>` right after the
   Sort by priority button. In `wwwroot/app.css`, give it the same pill look as `.todo-sort` (shared selector), with no
   pressed state.
5. **Build and all tests green** (`dotnet build && dotnet test`), then **product docs**: `docs/features.md` gets a new
   "Export" section (after "Order of the list") that sums up the spec's rules, plus "Export" in "Several tabs" (the file
   is read at the click), and the Export line goes from "Not in the app (yet)". `docs/user-guide.md` gets a short
   "Export your tasks" section before "Good to know", with the Excel tip for Czech settings.

## Files touched
- `src/TodoApp/Services/ITodoService.cs`, `TodoService.cs`, new `CsvExport.cs`
- `src/TodoApp/Program.cs` (the endpoint)
- `src/TodoApp/Components/Pages/Home.razor`, `src/TodoApp/wwwroot/app.css`
- New `tests/TodoApp.Tests/ExportServiceTests.cs`, `tests/TodoApp.Tests/ExportPageTests.cs`
- `docs/features.md`: new "Export" section, "Several tabs" bullet, "Not in the app (yet)"
- `docs/user-guide.md`: new "Export your tasks" section
- `docs/work/6-csv-export/plan.md`, later `verify.md` and `review.md`

## Test plan
| AC | Test (where) |
|---|---|
| AC1 | Two tasks as in the spec, clock on 2026-12-20: file name `tasks-2026-12-20.csv` and the decoded text is exactly the three lines, each ending `\r\n` (service). Download in the browser has that name (browser) |
| AC2 | No tasks: the text is exactly the header line (service). Link is there on an empty list (page) |
| AC3 | Three tasks with tags: all three rows in the order they were added (service). With the tag filter and the search set, the link's `href` is still exactly `export.csv`, so the page passes nothing on (page) |
| AC4 | Mixed priorities and one done: rows in the order they were added (service). With Sort by priority on, the `href` is the same (page) |
| AC5 | The three titles: their rows start as the spec says (service). Opened in LibreOffice Calc and Google Sheets, one cell each (browser) |
| AC6 | The bytes start with EF BB BF, and the decoded rows hold `Koupit čaj` and `Grüße 🎄` (service). Opened in Excel, Calc or Sheets, letters as typed (browser) |
| AC7 | The five titles give the five row starts in the spec (service). In a spreadsheet, text, not a result (browser) |
| AC8 | Tags `-urgent` and `home`: tags cell `"'-urgent, home"` (service) |
| AC9 | `  milk  ` row starts with `  milk  ,` (service) |
| AC10 | Two `TodoService` instances on one `TestDb` (tab A, tab B): B deletes one task and adds another; A's export has the new one, not the deleted one (service). In two real tabs (browser) |
| AC11 | Page with search, tag filter, sort on and the "Title is required." message: the export link has no click handler (bUnit can't click it) and is a plain `download` link to `export.csv`, so the page can't change (page). Real click: list, search, filter, sort, message and counter unchanged, reload shows the same tasks (browser) |
| AC12 | A task written straight to the database with no due date, no tags and priority 0: row `<title>,No,,,Normal` (service) |
| AC13 | The whole existing suite stays green (`dotnet test`) |
| — | Done and overdue task: `Yes` and its date, no overdue column (service) |
| — | 200-character title written in full (service) |
| — | File name uses the clock's local date, not UTC: `FixedClock` set just after midnight (service) |
| — | Clicking Export twice gives two identical files; the page doesn't navigate to a "Not found" page (browser) |

## Risks
- **Blazor's router could catch the link** and show its "Not found" page instead of downloading. Blazor leaves links
  with the `download` attribute to the browser, but this is checked in the browser in verify. If it still gets caught:
  add `data-enhance-nav="false"`, or `target="_blank"`.
- **Excel with Czech settings** puts each row in one column on a double-click. Accepted in the spec; the user guide
  says to use Data → From Text/CSV.
- **The spreadsheet checks may not be runnable by Claude** (Linux under WSL; Excel and a Google account are on
  Martin's side, Calc may not be installed). The raw bytes are pinned by the service tests; the "opens correctly" part
  is done in verify by whoever can, and verify.md says who checked what.
- **Formula prefix only for `=`, `+`, `-`, `@`** (spec): a value starting with a tab or a carriage return isn't
  prefixed. A title can't start with one when typed in the box, so this is noted, not fixed.

## Verification
- Start the app on throwaway data (the profile's `verify.db`), add the spec's example tasks, click **Export CSV**:
  the file downloads as `tasks-<today>.csv` and the page stays put, with the search, filter, sort, message and counter
  unchanged.
- Open the file in LibreOffice Calc and Google Sheets (and Excel on Windows, by Martin): one cell per value, titles
  with commas and quotes intact, `=1+1` shown as text, č and 🎄 correct.
- Two tabs: delete and add in one, export in the other without a reload: the file has the current tasks.
- Empty list: the file has only the header.
