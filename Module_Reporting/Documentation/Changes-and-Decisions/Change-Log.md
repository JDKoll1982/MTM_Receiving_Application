<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-10
- Quick TOC:
  - Line 18: # Change Log
  - Line 20-31: ## 2026-12-10 - The report previews and prints through the one stack
  - Line 32-39: ## 2026-12-04 - Quick date presets keep the flyout open
  - Line 40-46: ## 2026-12-04 - Options dialog rebuilt as flush cards
  - Line 30-36: ## 2026-12-03 - PDF redesign: KPI cards, clearer tables, intact image cards
  - Line 38-42: ## 2026-12-03 - Dunnage image cards in the saved PDF
  - Line 44-48: ## 2026-12-03 - PDF now carries the full row-by-row breakdown
  - Line 50-54: ## 2026-12-01 - Removed the superseded preview dialog
[DOC-META-END]
-->

# Change Log

## 2026-12-10 - The report previews and prints through the one stack

- The reporting page's preview keeps its own page and buttons, and the print and export actions behind them
  are the shared control's. One print-type setup serves every report: printer, tray, paper, orientation,
  driver settings and copies.
- The browser hand-off is gone: the report no longer builds an HTML page and opens it in a browser to print.
  The report is a `Model_PrintDocument`, so the preview and the paper are the same drawing.
- The saved PDF is written by QuestPDF from that same block body, so the file the operator keeps and the
  sheet the printer sends cannot disagree about the numbers, and the page breaks follow the same plan.
- Scope: the report's own selection, named and counted on the control.
- Feature: `specs/020-unified-print-preview` (T125).

## 2026-12-04 - Quick date presets keep the flyout open

- `Yesterday`, `Today`, and `This week` in the date flyout now only set the dates; the flyout stays open so `Check these dates` can be pressed before the area totals are read.
- The status line still explains the change with `Dates changed. Check these dates again to refresh the totals.`, which now appears while the flyout is still on screen.

## 2026-12-04 - Options dialog rebuilt as flush cards

- The options overlay is one 680-wide card: gear and title header with a close button, four full-width section cards on a `12`-spaced stack, and a footer with `Reset to defaults` and `Done`.
- `How rows are listed` is a DevWinUI `SettingsCard` with the grouping `ComboBox` right-aligned; the area switcher, row order, and column picker are structured cards, so every left and right edge lines up.
- The area tabs became a segmented switch (`SelectedOptionsModuleName` + `IsOptions*Selected`), which now drives which area's include switch, sort, and columns are shown.
- Column choices are 4-per-row `ToggleButton` pills with a check glyph and accent tint when on; `Select All / None` and `Reset to defaults` are view-model commands (`ToggleAllOptionsColumnsCommand`, `ResetOptionsToDefaultsCommand`) backed by `SetAllColumnsIncluded` / `ResetOptionsToDefaults` on the card model.

## 2026-12-04 - Report view toolbar, tab badges and KPI tiles

- The report view is one toolbar plus one workspace: title, `Back to Selection`, and a pill per included area on the left; `Options`, the three copy buttons, and `Save as PDF` on the right. The separate "Areas in this report" card is gone.
- Tabs carry a count badge, and each tab keeps the area's accent banner (`Receiving Report for …`).
- The Receiving totals table is replaced by KPI tiles built from the summary cards the service already produced (`Coil`, `Flat Stock`, `Non-PO`, `Other`, `Grand Total`), each now carrying a category glyph. A `dev:Divider` separates them from the detail rows.
- Detail rows shade every other line, and the table now fills the card width (`MinWidth` instead of a fixed `Width`).
- The report banner is a page-level `InfoBar` (`Severity=Success`, `CornerRadius=8`) bound to `ReportSummaryBannerText`, because the shell status bar auto-dismisses success messages after five seconds.

## 2026-12-04 - Fluent card layout with selectable area cards

- The report setup page is one elevated card: heading row (title, caption, date button, help, `Select All` toggle), a `*,*,*` row of selectable area cards, a `dev:Divider`, and a live `Total Selected: … records across … areas` line.
- `Control_Reporting_AreaCard` replaces the three checkboxes. The whole tile is the toggle, so a card is ticked anywhere, and the selected tile alone gets the accent tint, the `1.5px` accent border, and the filled check badge.
- View model gained `IsAllSelected` (keeps the toggle and the three cards in sync, ignoring areas with no records) and `TotalSelectedRecords` / `SelectedAreaCount` / `TotalSelectedSummary`.
- The reports header is now a translucent purple-to-indigo banner over the Mica Alt backdrop, and the page supplies the shell's DevWinUI `StepBar` with `Select Date → Choose Areas → Generate Report` instead of drawing its own.

## 2026-12-04 - Date flyout in the heading row, plainer wording

- The separate date range section is gone. The report setup card now has one section: its heading row carries the date button, the help button, and the check button, with the area checkboxes directly below.
- The date button opens `Control_Shared_DateRangeFlyout` instead of a quick-range menu plus two inline boxes. Its quick ranges are now buttons inside the flyout, and its apply button runs the same availability check.
- Plain wording across the module's interface: `What to include`, `Create the report`, `Totals`, `Columns to show`, `How rows are listed`, `Copy report text`, `Save as PDF`, and status lines such as `Nothing was recorded on these dates`.
- Untouched on purpose: area names (Receiving, Non-Inventoried Labels, Volvo), data column headings, the copied report text, and the saved PDF.

## 2026-12-03 - PDF is portrait with the first-round layout defects fixed

- The saved report is A4 portrait instead of A4 landscape.
- KPI cards use weights only when every receiving row has one; a mixed day sums quantity with no unit suffix, so a category no longer shows `0 lbs` beside a non-zero grand total.
- The dunnage summary is `Type | Quantity | Rows` with a GRAND TOTAL row, replacing the wrapped per-category count headers.
- Group dividers and the summary total rule are single spanning cells, so the line is continuous across all columns.
- The forced page break before image galleries is gone, and each module section now starts on its own page, which removes the near-empty page.
- Image cards center the photo and use a two-column label/value grid, fitting three card rows per page.
- See `docs/FeatureUpdates/10-FeatureChange-Reporting-PdfLayoutAndOrientation.md`.

## 2026-12-03 - PDF redesign: KPI cards, clearer tables, intact image cards

- Receiving now renders KPI cards (category weights plus a highlighted grand total) instead of the dense summary table; dunnage renders a summary by type with a `units / skids` totals line.
- Tables repeat headers across pages, alternate striping, draw dividers between PO groups, right-align comma-formatted numbers, and show storage locations and dunnage categories as pill badges.
- Image cards are unbreakable, and a gallery of more than three cards starts on a fresh page.
- Segoe UI with standard ligatures disabled fixes the missing `ti` glyphs in headers.
- See `docs/FeatureUpdates/09-FeatureChange-Reporting-PdfRedesign.md`.

## 2026-12-03 - Dunnage image cards in the saved PDF

- The Dunnage PDF section keeps its full row-by-row table, then adds an "Item Images" grid with one card per part that has its own stored photo, two cards per row.
- Part photos are resolved through the dunnage service boundary (`IService_ReportingDunnageImages`), so no stored procedure or schema change was needed.
- See `docs/FeatureUpdates/08-FeatureChange-Reporting-DunnageImageCards.md`.

## 2026-12-03 - PDF now carries the full row-by-row breakdown

- The saved report PDF builds its detail table from `Model_ReportingPreviewModuleCard.BuildRowByRowPreviewRows()`, which emits every source row in source order and ignores the preview's combined display mode and sorting options.
- Column inclusion still follows the saved report configuration, and the on-screen preview is unchanged.
- See `docs/FeatureUpdates/07-FeatureChange-Reporting-PdfFullRowDetail.md`.

## 2026-12-01 - Removed the superseded preview dialog

- Deleted `View_Reporting_PreviewDialog.xaml` and its code-behind. The live preview surface is `View_Reporting_PreviewPage`, registered in the DI file and created by `View_Reporting_Main`.
- Historical `docs/FeatureUpdates` records still name the old file and are left as written, because they record what happened at the time.
- Source: `cleanup-findings.json` `unused-type` row, applied by spec `010-convention-dead-code-removal`.


## 2026-12-01 - Convention remediation (specs 012, 014, 015, 016)

- `xaml.spacing-scale`: 40 finding(s) resolved.
- `xaml.no-raw-fontsize`: 7 finding(s) resolved.
- `mvvm.thin-codebehind`: 2 finding(s) resolved.
- `xaml.themeresource-colours`: 2 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
