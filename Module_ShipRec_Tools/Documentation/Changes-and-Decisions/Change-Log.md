<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-10
- Quick TOC:
  - Line 13-24: ## 2026-12-10 - Six tools print through the one stack, and the browser hand-off is gone
  - Line 25-30: ## 2026-12-04 - Date range flyouts on the shared control
[DOC-META-END]
-->

# Change Log

## 2026-12-10 - Six tools print through the one stack, and the browser hand-off is gone

- The material availability board, its transaction sheet, the delivery schedule, receiving analytics, lot
  marking and the dunnage book each end in the shared print control: one menu, one preview, one result strip.
  Each names the scope it prints and how many records that is, and none of them opens a browser.
- **The browser hand-off is retired.** Helper_HtmlReportExport is deleted, and with it the last HTML page
  this module built. Each surface now hands the shared preview a Model_PrintDocument whose body is an
  ordered run of text lines, images and tables, so the preview and the paper are the same drawing.
- **Orientation where the table needs it.** The delivery schedule (13 columns) and the transaction sheet ask
  for landscape through the document's preferred orientation. A saved setup always wins; the preference only
  applies when nothing is saved for that print type. That is what stops PO numbers and dates being trimmed.
- **The dunnage book** is built as blocks (cover, contents, then the type cards) rather than as HTML, and its
  embedded WebView2 preview is gone. Its contents page no longer computes page numbers before the printable
  area is known; the cover names the sections instead of numbering them.
- **Deleted after a grep confirmed no caller:** the board's HTML formatters
  (FormatBoardForPrintAsync, FormatIncomingMaterialForPrintAsync, FormatWorkOrderDetailsForPrintAsync)
  and the sixteen tests that described them. The board's report is built in
  Helper_Tool_MaterialAvailabilityPrintDocument, which is where the preview reads it from.
- Feature: specs/020-unified-print-preview (T125).

## 2026-12-04 - Date range flyouts on the shared control

- `View_Tool_DeliverySchedule`, `View_Tool_ReceivingAnalytics`, `View_Tool_ReceivingAnalyticsApp`, and `View_Tool_MaterialAvailabilityBoard` now host `Control_Shared_DateRangeFlyout` instead of each carrying its own picker row.
- Their quick-range drop-downs moved into `PresetContent`; the material-availability window keeps its heading, note, and `Use Today` action through the control's `Title`, `FooterText`, and secondary-action settings.
- The start and end boxes stretch to the popup width and line up with the apply button, with `to` centred between them. Commands, labels, and placeholders are unchanged.

## 2026-12-01 - Private field naming

- Renamed 6 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - Two async void tool activations

- Converted `ViewModel_Tool_LotMarking.ActivateView` and `ViewModel_Tool_WeldedCoils.ActivateView` to `Task ActivateViewAsync()`. The host in `View_ShipRecTools_Main` discards explicitly; each load path already catches and reports through its own error handler.
- Source: `convention-violations.json` rule `async.no-async-void`, applied by spec `011-convention-async-void`.


## 2026-12-01 - Convention remediation (specs 008, 011, 012, 014, 015, 016)

- `xaml.spacing-scale`: 114 finding(s) resolved.
- `xaml.no-raw-fontsize`: 76 finding(s) resolved.
- `mvvm.thin-codebehind`: 15 finding(s) resolved.
- `xaml.themeresource-colours`: 10 finding(s) resolved.
- `naming.static-field-s`: 6 finding(s) resolved.
- `async.no-async-void`: 3 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
