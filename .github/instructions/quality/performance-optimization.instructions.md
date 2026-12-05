---
applyTo: "**"
description: "Performance rules for this WinUI 3 desktop solution: measure first, keep UI-thread work small, avoid N+1 database calls, and know which optimizations are worth the risk."
---

<!-- 
[DOC-META-START]
- File Name: performance-optimization.instructions.md
- Description: Performance rules for this WinUI 3 desktop solution — measure first, UI-thread discipline, database query hygiene, and which optimizations are worth the risk.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 16: # Performance
  - Line 20: ## Measure First
  - Line 26: ## UI Thread
  - Line 35: ## Database
  - Line 43: ## Memory And Collections
  - Line 51: ## Review Checklist
- Critical Notes: Profile before optimizing. Never block the UI thread on I/O; never issue a query inside a loop.
[DOC-META-END]
-->

# Performance

## Measure First

- Profile before optimizing. Guessing is the usual cause of a regression disguised as a fix.
- Optimize the path the user actually waits on: page load, grid population, save.
- Do not add caching, pooling or parallelism to code that has not shown up in a measurement.

## UI Thread

- Never block the UI thread on I/O. Every database, file and network call is `await`ed.
- Keep `await`ed work out of property setters and constructors; load in a command or `OnNavigatedTo`.
- For a full `ObservableCollection` rebuild, replace the collection instance instead of a
  `Clear()` + `Add` loop — the loop raises one notification per item.
- Batch UI updates that would otherwise cause repeated layout passes.
- Virtualize long lists (`ListView`/`GridView` default) and avoid `StackPanel` inside a scroller for
  hundreds of rows.

## Database

- Avoid N+1: one query for the page beats one query per row. Watch for a DAO call inside a `foreach`.
- Select only the columns the view needs; do not widen an existing stored procedure "just in case".
- Filter and page on the server side. `LIMIT`/`OFFSET` belongs in the procedure, not in LINQ-to-objects
  after loading everything.
- Reuse the connection; do not open one per call inside a loop.
- Infor Visual queries are read-only and can be slow on large tables — filter on indexed columns and
  keep the date range tight (`CUST_BOOK_DEL`, `WIP_ISSUE_DETAIL`, `INVENTORY_TRANS` are the large ones).

## Memory And Collections

- Prefer `HashSet`/`Dictionary` for lookups inside a loop; a `List.Contains` in a loop is O(n²).
- Do not keep a reference to a page, dialog, or view model after it closes.
- Dispose `Stream`, `SqlDataReader`, `MySqlDataReader` and similar with `using`.
- Use `StringBuilder` for string building in a loop.

## Review Checklist

- [ ] Is there a measurement or a user-visible complaint behind this change?
- [ ] Does any `await`ed call sit on the UI thread without `await`?
- [ ] Is any query issued inside a loop?
- [ ] Is a full collection rebuilt where a replacement instance would do?
- [ ] Are large Visual queries filtered on an indexed column?
- [ ] Does anything hold a reference to a closed view?