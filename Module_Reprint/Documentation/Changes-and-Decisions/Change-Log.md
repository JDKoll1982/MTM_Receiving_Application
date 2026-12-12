<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-11
- Quick TOC:
  - Line 22-27: ## 2026-12-11 - One date button on the reprint ribbon
  - Line 29-36: ## 2026-12-11 - Opening the Reprint page no longer fails on a collation mix
  - Line 38-51: ## 2026-12-10 - Nothing on the Reprint pages opens LABELVIEW
  - Line 53-64: ## 2026-12-10 - The Volvo page prints its own queued tags
  - Line 66-79: ## 2026-12-10 - The dunnage page prints its own queued tags
  - Line 81-89: ## 2026-12-09 - Print the queued labels here, and never open a second label copy
  - Line 91-96: ## 2026-12-07 - The queued label opens the operator's own label file
  - Line 98-107: ## 2026-12-05 - Location, recency filters and the queued row's owner
  - Line 109-116: ## 2026-12-04 - Batch handoff and batch-queue flow
  - Line 118-123: ## 2026-12-01 - Private field naming
  - Line 125-138: ## 2026-12-01 - Convention remediation (specs 008, 011, 012, 014, 015, 016)
[DOC-META-END]
-->

# Change Log

## 2026-12-11 - One date button on the reprint ribbon

- The two date boxes, the "more date ranges" toggle and its preset row are gone. The ribbon has a Date Range
  button opening the shared flyout, applied through `ReloadCommand`. "All" and the two recency presets stay
  beside it because they mean something the flyout's picks do not.


## 2026-12-11 - Opening the Reprint page no longer fails on a collation mix

- `sp_Dunnage_LabelHistory_GetForReprint` (and its Receiving and Volvo siblings) failed the moment the page
  opened: "Illegal mix of collations (utf8mb4_0900_ai_ci,IMPLICIT) and (utf8mb4_unicode_ci,IMPLICIT) for
  operation 'like'". A client connection takes the server's collation, which on MySQL 8 is
  `utf8mb4_0900_ai_ci`, while the schema's text columns are `utf8mb4_unicode_ci`; a LIKE between the two
  cannot be resolved, and the OR chain evaluates it whatever the search text is.
- The three procedures now declare their two search parameters in the schema's collation, and the quantity
  comparison casts to it as well. **The procedures need deploying** before the running app picks the fix up.
## 2026-12-10 - Nothing on the Reprint pages opens LABELVIEW

- The print control on the receiving, dunnage and Volvo pages now offers only the application's own
  layouts. The `Open the label file in LABELVIEW` fallback and the label-file `Print Mini Label` route are
  gone, along with the two service dependencies that drove them.
- Queueing no longer opens the label file as a second step: a reprint queues, reloads the grid and leaves
  the operator on the page, where the print control sends the tags it just queued.
- `Print Mini Label` still exists where a miniature layout does — receiving and dunnage — and now prints
  from `PreviewReceivingMiniLabelsAsync` / `PreviewDunnageMiniLabelsAsync` instead of opening a file. Volvo
  offers no miniature item because there is no Volvo miniature tag.
- Refusals no longer send the operator to LABELVIEW for an unavailable printer; they name the reason and
  stop there. The three LABELVIEW UI-text keys were removed with the routes that used them.
- Tests: the control offers the miniature item on dunnage, offers neither a miniature nor any LABELVIEW
  item on Volvo, and the constructor no longer carries a launcher or a label-path resolver.

## 2026-12-10 - The Volvo page prints its own queued tags

- The Volvo mode of the Reprint Labels page now prints the queued tags from the application's own Volvo
  layout, through the same launcher the receiving and dunnage modes use.
- The scope is the signed-in operator's queued tags, not one page's batch: the re-queue procedure mints a
  fresh row id, so a queued tag cannot be traced back to the history row it came from, while the queue does
  record which operator queued it.
- The shared queue's count is reported on its own name beside the batch and never used as a print scope
  (FR-067, FR-068).
- Feature: the unified print refactor (T109).
- Tests: the page counts the shared queue, prints only the operator's rows when the queue holds a
  colleague's, refuses when the operator has nothing queued, and reports a printer refusal.

## 2026-12-10 - The dunnage page prints its own queued tags

- The dunnage mode of the Reprint Labels page now prints the tags it just queued from the application's own
  dunnage layout, through the same launcher the receiving mode uses. LABELVIEW is no longer part of that
  route; the label-file items stay offered beside it.
- The page names two scopes and never mixes them: the batch it reprinted, which is what prints, and the
  shared queue's count, which is reported on its own name and never used as a print scope (FR-067, FR-068).
- Fixed on the way: `Dao_DunnageLabelData` left the history row's `LoadId` empty, so the page could not
  recognise its own queued rows and the print control stayed unavailable after a reprint. A dunnage history
  row is identified by its load UUID and that same UUID keys the queue row it is reprinted into, so `LoadId`
  is now set to it.
- Feature: the unified print refactor (T107).
- Tests: the page refuses with nothing queued, prints only its own rows when the shared queue holds another
  operator's tags, numbers a multi-tag run, and reports a tag that left the queue or a printer refusal.

## 2026-12-09 - Print the queued labels here, and never open a second label copy

- The page now ends with its own print actions, so an operator who has just queued labels does not have to walk back to the workflow. `Print Label` opens the label file and `Print Mini Label` opens the mini label, the same two routes as the receiving workflow's buttons.
- Holding Shift on `Print Label` prints the queued labels from the application's own layout through `IService_LabelPrinting`, so no LabelView copy is involved. It prints only the tags this page queued, never another operator's pending tags.
- The print actions stay disabled until a reprint has queued something, and the caption says how many labels are waiting. The panel is hidden for reprint modes whose module has no application layout of its own (Dunnage, Volvo).
- Opening a label uses the same Windows shell launch as the MainWindow footer buttons. LABELVIEW 2022
  is a single-instance program, so the file opens in its one window; an earlier attempt to raise that
  window from the application closed LABELVIEW and was removed.
- Tests: the print actions stay disabled with nothing queued and enabled after a reprint, the Shift-click prints only the queued load, a tag that left the queue is reported instead of printed, and a printer refusal is reported with its reason.

## 2026-12-07 - The queued label opens the operator's own label file

- Fixed: on the live database, Print Batch queued the labels and then warned that the receiving label file was missing. The page read the application-wide `Receiving.Labels.ReceivingLabelPath` system setting, which no screen ever writes, so it was always the seeded empty string.
- `ViewModel_Reprint_ModuleBase.OpenQueuedLabelAsync` now asks `IService_ReceivingLabelPathResolver` for the label file. That resolver reads the operator's `receiving` button path from `Core.LabelView.MainWindowButtons` (the only reachable editor, on the LabelView settings page), then `Receiving.UserLabels/ReceivingLabelPath`, and the application-wide key only as a legacy fallback. The first path that points to an existing `.lbl` file wins, so a stale entry self-heals to the next source. The Receiving finish page uses the same resolver.
- Nothing about the queue changed: a missing path still reports a warning after the labels are queued and never undoes the queue.
- Tests: two focused cases cover the operator button path winning over an empty application-wide key, and the user-scoped path winning when the button carries no path.

## 2026-12-05 - Location, recency filters and the queued row's owner

- Approved by the receiving owner: one change to `sp_Receiving_History_GetForReprint` with no schema change. It now returns `location`, the history write time, and the queue row's `queued_by` and `queued_at`, and it gains a `location` search branch.
- `Dao_ReceivingLoad.MapReprintHistoryRow` maps the four new columns onto `Model_ReprintHistoryRow` (`Location`, `CreatedAt`, `QueuedBy`, `QueuedAt`).
- Location is a reprint column, visible by default and remembered per user, and a Search By option. Heat / Lot keeps its column and its search option.
- `Recently modified · 24h` and `Recently modified · 7d` filter on the history write time, so a batch saved minutes before a restart is still found. Choosing a date preset, searching, or clearing the batch filter returns the page to ordinary date search.
- An already-queued row names who queued it and when, and says whether that queue record was written by this batch or by an earlier run.
- The batch filter narrows the grid to the batch's own rows and `Clear batch filter` puts it back, and the page reports progress while the queue runs.
- Print Batch queues and then opens the label in LabelView in one interaction; when nothing was queued nothing opens, and a missing LabelView or label file is reported without undoing the queue.
- The reprint confirmation and the queue summary are built from `ReprintSettingsKeys.UiText` keys instead of inline literals, and the Location and Heat/Lot headers come from the same keys as the column chooser.

## 2026-12-04 - Batch handoff and batch-queue flow

- Reprint Labels reads the saved batch on activation, applies the batch filter, ticks the affected rows with no search, and shows the batch banner with the id, both parts, the operator, the skid count and the reconciliation. The banner escalates to a warning when the batch does not balance.
- `Clear batch filter` returns the page to ordinary date search. `Queue anyway` queues the already-queued rows of the current batch without changing `CanSelect`, so a batch whose labels all already exist still has one explicit way forward.
- The queue summary reports queued, already queued and failed separately; failed rows stay ticked after a partial queue so the same button retries just those rows; nothing is ever labelled printed.
- Heat / Lot is now a column, hidden by default and remembered per user, and receives `receiving_history.heat` through `Dao_ReceivingLoad.MapReprintHistoryRow`.
- Fixed: the banner detail and reconciliation text threw `FormatException` on first render, because the multi-placeholder template was formatted with one argument before the real values were supplied.
- Open decisions: Location as a column and search option, the 24-hour and 7-day recency filters, and the who-and-when on an already-queued row all need OD-002 approval of one change to `sp_Receiving_History_GetForReprint`, so none of them is built yet.

## 2026-12-01 - Private field naming

- Renamed 1 private field to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.


## 2026-12-01 - Convention remediation (specs 008, 011, 012, 014, 015, 016)

- `xaml.no-raw-fontsize`: 12 finding(s) resolved.
- `xaml.spacing-scale`: 11 finding(s) resolved.
- `mvvm.thin-codebehind`: 3 finding(s) resolved.
- `xaml.themeresource-colours`: 2 finding(s) resolved.
- `naming.static-field-s`: 1 finding(s) resolved.
- `async.no-async-void`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
