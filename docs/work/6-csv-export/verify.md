# Verify: Export tasks to CSV (#6)

Status: approved by Martin on 2026-12-20 (in chat)
Spec: [spec.md](spec.md), plan: [plan.md](plan.md). Verified on commit `65492c0`, 2026-12-20.

## Build and tests
`dotnet build && dotnet test` on `65492c0`: build 0 errors (2 warnings, both NU1903 on the existing test dependency
`Microsoft.Extensions.Validation` 10.0.13, not from this change); tests 180 passed, 0 failed, 0 skipped (20 of them new).

## Re-verified after review (`6d02a21`, 2026-12-20)
Re-approved by Martin on 2026-12-20 (in chat) for `6d02a21`, after review finding 1 (first approved for `65492c0`).
Review finding 1 removed a stray `Assert.NotEqual(0, milk.Id)` (and the unused `milk` variable) from
`ExportServiceTests.Export_TwoTasks_FileNameAndExactContent`. Only that test file changed (`git diff --stat 65492c0
6d02a21 -- src/ tests/`); no production code changed, so the browser steps stand.
- AC1 row: `Export_TwoTasks_FileNameAndExactContent` run on its own on `6d02a21`: passed. Its file-name and exact-content
  assertions are unchanged.
- AC13 row: `dotnet build && dotnet test` on `6d02a21`: build 0 errors; tests 180 passed, 0 failed, 0 skipped.

## Acceptance criteria
| AC | Covered by | Result |
|---|---|---|
| AC1 | `ExportServiceTests.Export_TwoTasks_FileNameAndExactContent`, `ExportPageTests.WithTasks_ExportLinkIsPlainDownloadLinkAfterSortButton`, steps 2, 3 | Pass |
| AC2 | `ExportServiceTests.Export_NoTasks_OnlyHeader`, `ExportPageTests.EmptyList_ShowsExportLink`, step 1 | Pass |
| AC3 | `ExportServiceTests.Export_TasksWithTags_AllRowsInAddedOrder`, `ExportPageTests.TagFilterAndSearchSet_ExportHrefStillExactlyExportCsv`, step 3 | Pass |
| AC4 | `ExportServiceTests.Export_MixedPriorities_RowsInAddedOrder`, `ExportPageTests.SortByPriorityOn_ExportHrefStillExactlyExportCsv`, step 3 | Pass |
| AC5 | `ExportServiceTests.Export_TitlesWithCommaAndQuotes_AreQuotedAndDoubled`, step 3; opening in Calc / Sheets: step 9 | Pass (spreadsheet part: Martin, step 9) |
| AC6 | `ExportServiceTests.Export_NonAsciiTitles_Utf8WithBomAndShownAsTyped`, step 3; opening in Excel / Calc / Sheets: step 9 | Pass (spreadsheet part: Martin, step 9) |
| AC7 | `ExportServiceTests.Export_TitlesLikeFormulas_GetApostropheOnlyWhenFirstCharacter`, step 3; shown as text in a spreadsheet: step 9 | Pass (spreadsheet part: Martin, step 9) |
| AC8 | `ExportServiceTests.Export_TagStartingWithMinus_PrefixedThenQuoted`, step 3 | Pass |
| AC9 | `ExportServiceTests.Export_TitleWithSurroundingSpaces_KeptAsStored`, step 3 | Pass |
| AC10 | `ExportServiceTests.Export_AfterChangesInAnotherTab_ReflectsDatabaseNow`, step 5 | Pass |
| AC11 | `ExportPageTests.SearchFilterSortAndMessageSet_ExportLinkHasNoHandlerAndPageUnchanged`, steps 2, 4 | Pass |
| AC12 | `ExportServiceTests.Export_TaskFromBeforeNewFields_EmptyDueTagsAndNormal` (done and not done) | Pass |
| AC13 | The whole suite: 160 existing tests pass | Pass |
| — Done and overdue task | `ExportServiceTests.Export_DoneOverdueTask_YesAndItsDateWithNoOverdueColumn` | Pass |
| — 200-character title | `ExportServiceTests.Export_TitleOf200Characters_WrittenInFull` | Pass |
| — File name uses the local date | `ExportServiceTests.Export_JustAfterLocalMidnight_FileNameUsesLocalDate` | Pass |
| — Search matching nothing | Not tested on its own; the link is the same whatever the page shows (AC3 and AC11 page tests), and the file never depends on the page | Pass, by the same evidence |
| — Clicking Export twice | step 6 | Pass |
| — Message line stays | `ExportPageTests.SearchFilterSortAndMessageSet_…`, step 2 | Pass |

## Browser smoke test
Driven by Claude in a real browser (Chrome through the chrome-devtools MCP), plus `curl` for the response headers.
App: commit `65492c0`, started from the profile's `app` settings on port 5301, with throwaway data in a new scratch
folder (never the user's own). Setup: empty database; tasks were added by typing during the steps.
**Control:** none. This is a new feature: before it there's no link and no `/export.csv`, so every step could fail.

| # | Step | Expected (AC) | Result |
|---|---|---|---|
| 1 | Empty list: page shows the "Export CSV" link next to "Sort by priority"; `curl` on `/export.csv` | Header only; BOM; name `tasks-2026-12-20.csv` (AC2) | Pass: 38 bytes = `EF BB BF` + `Title,Done,Due date,Tags,Priority\r\n`; `Content-Type: text/csv`; `Content-Disposition: attachment; filename=tasks-2026-12-20.csv` |
| 2 | Typed 14 tasks (Buy milk with date 24/12/2026, tags `shop, home`, High; Call mum ticked done; the AC5–AC9 titles; Garden with tags `home, -urgent`). Set tag filter home, typed search "milk", Sort by priority on, clicked Add on an empty title. Set a marker variable in the page, then clicked **Export CSV** | Download; page unchanged (AC1, AC11) | Pass: browser saved `tasks-2026-12-20.csv` to Downloads. After the click the URL is still `/`, the marker is still there (no reload, no navigation, no "Not found"), and the page text is identical to before: "Title is required.", search "milk", home and Sort pressed, only Buy milk shown, "13 remaining" |
| 3 | Read the downloaded file byte for byte | Exactly the spec's format (AC1, AC3–AC9) | Pass: BOM, CRLF on every line, 15 lines in the order added despite filter, search and sort: `Buy milk,No,2026-12-24,"home, shop",High`, `Call mum,Yes,,,Normal`, `"Eggs, milk",…`, `"Say ""hi""",…`, `"""Quoted"", too",…`, `Koupit čaj,…`, `Grüße 🎄,…`, `'=1+1,…`, `'+420 123,…`, `'-5 kg,…`, `'@home,…`, `a=b,…`, `  milk  ,…`, `Garden,No,,"'-urgent, home",Normal` |
| 4 | Reloaded the page | Same 14 tasks, nothing changed (AC11) | Pass: the same 14 titles in the same order, Call mum done, "13 remaining" |
| 5 | Opened a second tab, deleted "a=b" and added "New task" there; in the first tab (not reloaded) clicked **Export CSV** | File has New task, not a=b; first tab unchanged (AC10) | Pass: file has `New task,No,,,Normal` as its last row and no `a=b`; the first tab still lists a=b and no New task |
| 6 | Clicked **Export CSV** again in the first tab | Two identical files | Pass: browser saved `tasks-2026-12-20 (1).csv` and `(2).csv`, byte-identical |
| 7 | Window 390px wide | Link readable, not overlapping | Pass: "Export CSV" pill next to "Sort by priority" on one line |
| 8 | Parsed the downloaded file with Python's `csv` module (UTF-8 with BOM) | One value per column | Pass: 15 rows, each exactly 5 values; titles with commas and quotes come back exactly as typed. A CSV parser, not a spreadsheet |
| 9 | Martin opened the file from step 3 in a spreadsheet on his side (the program wasn't named) | One cell per value, č and 🎄 correct, `=1+1` shown as text (AC5–AC7) | Pass, by Martin in chat: "verified, it opened fine". Not seen by Claude |

## Findings
1. **Claude couldn't check the "opens correctly in a spreadsheet" part of AC5, AC6 and AC7.** No spreadsheet is reachable
   from here: LibreOffice isn't installed in WSL, and Excel and Google Sheets are on Martin's side. What *is* checked:
   the exact bytes (service tests, step 3) and a standard CSV parser reading it back (step 8). Suggestion: Martin
   exports from the app and opens the file in Excel or Sheets, and this row is updated with what he saw; or waive it,
   since the bytes follow the standard format these programs read. **Done:** Martin opened it and reported in chat
   that it opened fine (step 9).

## Notes
- Titles, tags and search were **typed** with key events; the due date and the add form's priority were filled
  (`fill`), as those controls don't take typed text the same way.
- The download was triggered by a real click on the link, and the saved file read from the browser's Downloads
  folder. Its time stamp matched the click. The three test downloads were then moved out of Downloads into the
  session's scratch folder.
- The new tests were all seen failing before the code (stubs, missing link) when the test writer ran them, so no
  test was broken on purpose here.
- In the browser used, 🎄 shows as an empty box on the page because it has no emoji font; the stored and exported
  text is correct (step 3). This doesn't come from this change.
- Blazor's router did not catch the link (the risk in the plan): no `data-enhance-nav` or `target` was needed.

Screenshot: [smoke-test.png](smoke-test.png) (the list after the exports, with the "Export CSV" pill next to "Sort by
priority")
