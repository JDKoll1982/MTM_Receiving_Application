<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-28
- Quick TOC:
  - Line 24-33: ## 2026-12-28 - Dunnage Book prints as a designed reference book
  - Line 35-38: ## 2026-12-11 - Record Days and the lot filter use the shared date row
  - Line 26-39: ## 2026-12-10 - The board's unused block-document builders are retired
  - Line 41-55: ## 2026-12-10 - The board's printed documents page themselves
  - Line 57-83: ## 2026-12-10 - The board's two printed documents follow their designs
  - Line 85-103: ## 2026-12-10 - Six tools print through the one stack, and the browser hand-off is gone
  - Line 105-109: ## 2026-12-04 - Date range flyouts on the shared control
  - Line 111-115: ## 2026-12-01 - Private field naming
  - Line 117-121: ## 2026-12-01 - Two async void tool activations
  - Line 123-137: ## 2026-12-01 - Convention remediation (specs 008, 011, 012, 014, 015, 016)
[DOC-META-END]
-->

# Change Log

## 2026-12-28 - Heat / Lot HTML report uses the transparent company logo

- **Heat / Lot report and page print through HTML.** The Heat / Lot Management page and the Heat / Lot Management Report card both build a browser-printable HTML report with the visible columns and filters.
- **Report branding and monochrome shapes.** The report masthead and footer use `Assets/MTMLogoTransparent.png`, the extra `ShipRec Tools` and ledger subtitle lines and the meta-strip lot count are gone, and the shape glyphs render black and white.
- Files: `Helpers/Helper_Tool_LotMarkingReportHtml.cs`, `ViewModels/ViewModel_Tool_LotMarking.cs`, `Services/Service_LabelPrinting_PrintDocuments.cs`.
- Tests: `Helper_Tool_MaterialAvailabilityReportDocumentTests`, `ViewModel_Tool_LotMarkingTests`, `Service_LabelPrinting_PrintDocumentsTests`.

## 2026-12-28 - Dunnage Book prints as a designed reference book

- **The Dunnage Book output now follows the supplied reference-book design.** It prints a branded cover, a contents page with exact physical section page ranges, and one section per dunnage type with composite part cards: a strong part ID header, contained photo frame, home location and quantity type rows, then resolved custom fields in service order.
- **The native shared printer is still the one render path.** The book is an opt-in semantic `ReferenceBook` block on the existing normal-paper document, so the preview and spooled job use the same measured plan. No browser or HTML hand-off is involved.
- **Layout adapts to the real printable area.** Wrapping is measured without ellipsis, long values and oversized cards continue across pages with the part identity and field labels repeated, narrow areas stack the photo above the details, and physical `Page X of Y` footers plus contents ranges are stamped from the complete plan.
- **Cover layout fits landscape and long titles.** The cover now tries smaller title sizes and compresses vertical spacing when the printable body is short or the title or operator name is long, instead of throwing when printing on a landscape favorite setting.
- **Three compact cards now share a landscape Letter page.** The card header, photo frame, row spacing, and side-by-side field grid were tightened, with a hard limit of three cards per page. When a type has three or more cards, compact photo/caption and two- or three-column field-grid profiles are used to keep full pages at three cards, including cards that use the fallback-photo caption or carry many custom fields. The section number badge centers its two-digit glyph both vertically and horizontally, and photo rendering honors EXIF orientation so photos that appear upright in the app print upright in the book.
- Files: `Helpers/Helper_Tool_DunnageBookPrintDocument.cs`, `docs/DunnageBookGenerator_FeatureUpdate.md`, and the shared reference-book planner/painter under `Module_Shared/Helpers`, `Module_Shared/Models/Printing`, `Module_Shared/Settings/PrintValidationRules.cs`, and `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`.
- Tests: `Helper_ReferenceBookPagePlannerTests`, `Helper_SharedPrintTablePageRendererTests`, `ViewModel_Shared_PrintTableOptionsTests`, `Service_SharedPrintPdfTests`, `Service_Tool_DunnageBookTests`, and `ViewModel_Dialog_DunnageBookPreviewTests`.

## 2026-12-15 - Transaction Sheet prints two columns of parts

- **The Material Availability Transaction Sheet now fits eight parts per page.** Part cards are laid
  out in two columns of four rows instead of one column of four, so the sheet uses the page width and
  halves the number of sheets needed for a location. Each card keeps its six write-in location/qty
  rows and total row, with the header strip tightened to fit the half-page width.
- Files: `Helpers/Helper_Tool_MaterialAvailabilityTransactionSheet.cs`,
  `docs/MaterialAvailabilityTransactionSheet.md`.
- Tests: `Helper_Tool_MaterialAvailabilityReportDocumentTests` now pins two-column CSS, eight card
  slots per page, and two pages for twelve parts.

## 2026-12-14 - Stock & Supply starts on today's receipt window

- **The Receipts range button opens on Today.** Entering the Stock & Supply board applies a
  single-day range of today when no range has been chosen yet, so the button reads "Receipts MM/dd"
  and the transaction sheet has a visible window immediately. A range the operator already set is
  left alone.
- Files: `ViewModels/ViewModel_Tool_MaterialAvailabilityBoard.cs`,
  `Views/View_Tool_MaterialAvailabilityBoard.xaml.cs`.
- Tests: `ViewModel_Tool_MaterialAvailabilityBoardTests` covers both the default and the already-set case.

## 2026-12-11 - Record Days and the lot filter use the shared date row

- Receiving Analytics' Record Days page and the lot list's Filter window each had their own date boxes. Both
  draw the shared row and the shared five picks now, so a range reads the same way everywhere. The lot window
  keeps its own Apply button, which is the dialog's.
## 2026-12-10 - The board's unused block-document builders are retired

- Four builders that no production path reached are gone: `Helper_Tool_MaterialAvailabilityPartDossier.Create`,
  `Helper_Tool_MaterialAvailabilityTransactionSheet.Create`, and
  `Helper_Tool_MaterialAvailabilityPrintDocument.Create` and `.CreateTransactionSheet`. The board prints both
  reports as HTML through the browser; those four only ever drew the same two reports as block documents, and
  after the browser change their only callers were tests.
- Two helpers left behind by the same change went with them: the printer's `Table` block builder and the board
  service's `ResolveCardLocation`, which only existed to order the retired sheet.
- What stays is what an operator can still reach: `CreateIncomingMaterialDetails` and
  `CreateWorkOrderDetails` still print the two detail dialogs through the application's print preview.
- Tests: the dossier's net-position sign, its per-table totals and its empty-list sentences, and the
  transaction sheet's portrait page and six write-in lines, are now pinned against the HTML both reports
  actually print.

## 2026-12-10 - The board's printed documents page themselves

- **The board prints through the browser, the way the report tools used to.** Print asks what to print
  (part dossier or transaction sheet), writes that document to a temporary file and opens it in the
  machine's default browser, which raises its own print dialog. The board never opens the print window,
  the preview or the HTML-to-image renderer, and `Helper_HtmlPageImageRenderer` is gone with them.
- **Both documents are one HTML file the browser pages itself.** The transaction sheet keeps four cards
  to a page and each part of the dossier starts its own page, so the browser's page breaks land where the
  design wants them instead of being cut by the application.
- **The transaction sheet fills its page exactly.** Four cards share the page height, with blank
  placeholders keeping a short last page's cards the same size, so the write-in block always ends above the
  footer rather than running past it. The location table's rules are darker.
- **The Stock & Supply report prints one part per page.** A part starts a fresh page and keeps its
  on-hand, inbound and run tables together; only a table longer than a page continues, with `(cont.)` and
  the part band repeated so a detached sheet still names its part.

## 2026-12-10 - The board's two printed documents follow their designs

- **The transaction sheet is a write-in form again, on the paper the design asks for.**
  Helper_Tool_MaterialAvailabilityTransactionSheet builds it: the title and the
  `Warehouse Location | Receipt Date Range` line, then one card per part with the part number, its
  description, its quantity and the skids or packages received, over a two-column table with six destination
  lines and a `TOTAL` line. The eight `Qty 1-8` columns and the landscape preference are gone, so a
  destination bin has room for handwriting. A count that is not known prints a dash, never a fabricated zero.
- **The part dossier names its own scope and its own formula.**
  Helper_Tool_MaterialAvailabilityPartDossier builds it: `Stock & Supply Report`, a `Search | Scope | Filter`
  line, the print stamp and the part count, then per part a rollup of `ON HAND`, `INBOUND`,
  `ASSOCIATED RUNS` and `NET (OH + IN - RUNS)` with a true minus sign on a short position, followed by
  `Locations on hand`, `Inbound supply` and `Associated runs`, each sorted the way the design sorts them and
  each closed by its own total.
- **An empty list says so.** A part with no bins, no open POs or no runs prints the design's sentence instead
  of a table with a total of zero.
- **The old entry points still work.** Helper_Tool_MaterialAvailabilityPrintDocument.Create and
  CreateTransactionSheet delegate to the two builders, so the board, its service and the mode dialog that
  chooses between them are unchanged.
- Files: `Helpers/Helper_Tool_MaterialAvailabilityTransactionSheet.cs`,
  `Helpers/Helper_Tool_MaterialAvailabilityPartDossier.cs`,
  `Helpers/Helper_Tool_MaterialAvailabilityPrintDocument.cs`.
- Tests: `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/Helpers/Helper_Tool_MaterialAvailabilityReportDocumentTests.cs`
  covers the signed net, the three table totals, the empty-list sentences and the sheet's six lines and total;
  the board's print test now pins the sheet's two columns and its portrait paper.
- **Not expressible in the shared document model:** the designs' card frames, left accent rails, band fills,
  side-by-side middle tables, double-underlined shortage and a fixed five cards per page. Those belong to the
  renderer; the documents carry the designs' words, columns, sort orders and totals.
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
- Feature: the unified print refactor (T125).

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

