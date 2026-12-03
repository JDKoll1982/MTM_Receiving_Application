<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-03
- Quick TOC:
  - Line 16-22: ## 2026-12-03 - PDF is portrait with the first-round layout defects fixed
  - Line 24-30: ## 2026-12-03 - PDF redesign: KPI cards, clearer tables, intact image cards
  - Line 32-36: ## 2026-12-03 - Dunnage image cards in the saved PDF
  - Line 38-42: ## 2026-12-03 - PDF now carries the full row-by-row breakdown
  - Line 44-48: ## 2026-12-01 - Removed the superseded preview dialog
[DOC-META-END]
-->

# Change Log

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
