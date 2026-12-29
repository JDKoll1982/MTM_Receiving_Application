<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-29
  - Quick TOC:
  - Line 59-64: ## 2026-12-22 - Title-bar version status pill publishes match or mismatch
  - Line 59-62: ## 2026-12-22 - Typed lookup collapses an empty header
  - Line 63-67: ## 2026-12-22 - Enlarge-image popup gains an optional caption bar
  - Line 68-73: ## 2026-12-21 - Title-bar Infor Visual pill, shared custom tooltip, and clickable group ticks
  - Line 56-67: ## 2026-12-16 - Print preview opens without stalling and holds Print until ready
  - Line 69-74: ## 2026-12-15 - Clear Label Data confirmation modal lists the rows being archived
  - Line 76-80: ## 2026-12-15 - Preview pages larger than one stream buffer arrive whole
  - Line 82-86: ## 2026-12-14 - Preview keeps the printer's page margins
  - Line 88-95: ## 2026-12-14 - The dunnage tag passes the pre-print rules
  - Line 97-107: ## 2026-12-14 - Preview controls wait for the page image
  - Line 109-118: ## 2026-12-14 - Reprint rows show the quantity LABELVIEW prints
  - Line 120-126: ## 2026-12-11 - The last date filters move onto the shared flyout
  - Line 128-136: ## 2026-12-11 - The date-range flyout no longer scrolls sideways
  - Line 138-155: ## 2026-12-11 - One date-range flyout, the same on every page
  - Line 157-172: ## 2026-12-11 - Printing help moved into the preview, off the print buttons
  - Line 174-186: ## 2026-12-11 - A preview opened from Print Saved Labels holds the rows, not the page behind them
  - Line 188-208: ## 2026-12-11 - One search box instead of a filter card, and it searches every column
  - Line 210-224: ## 2026-12-11 - Print Saved Labels can close itself once the labels are printed
  - Line 226-240: ## 2026-12-11 - Print Saved Labels and the preview hold the window that opened them
  - Line 242-274: ## 2026-12-11 - The preview draws its pages, and a status page says what a print is doing
  - Line 276-291: ## 2026-12-11 - Print Saved Labels is a table, with sorting and filters
  - Line 293-305: ## 2026-12-11 - The miniature tags pass the pre-print rules
  - Line 307-321: ## 2026-12-11 - A master label marks a welded coil
  - Line 323-333: ## 2026-12-10 - The print window is gone: every page prints from its own buttons
  - Line 335-352: ## 2026-12-10 - The print window's buttons size to their words, and the setup page stops offering Print
  - Line 354-374: ## 2026-12-10 - A receipt whose part takes a lot code prints its cards in the same window
  - Line 376-407: ## 2026-12-10 - The print control is a button that opens the one print window
  - Line 409-428: ## 2026-12-09 - The print control is a window with one Close button
  - Line 430-447: ## 2026-12-10 - The print control offers a marked lot's cards, and the preview closes once it has printed
  - Line 449-469: ## 2026-12-09 - The preview opens as one page: title, one toolbar, the sheet, and a footer
  - Line 471-490: ## 2026-12-10 - The saved-label control reads like a table, not a form
  - Line 492-511: ## 2026-12-09 - Print Saved Labels lights up only when there is something to print
  - Line 513-527: ## 2026-12-09 - Startup says which print types have no printer, and opens the page that fixes it
  - Line 529-545: ## 2026-12-09 - One control prints labels already saved on a label data table
  - Line 547-568: ## 2026-12-09 - The preview shows the whole sheet, on paper
  - Line 570-585: ## 2026-12-09 - The master label dialog filters by the shared date flyout
  - Line 587-617: ## 2026-12-09 - Print and Preview stop failing on a printer that spells paper its own way
  - Line 619-687: ## 2026-12-10 - The preview opens on a broken printer, and a repeat outlives a failure
  - Line 689-720: ## 2026-12-10 - The preview states its outcome, and the table controls are reachable
  - Line 722-745: ## 2026-12-10 - What the shared print stack settled, and what it deliberately did not do
  - Line 747-756: ## 2026-12-08 - Document orientation, uncalled HTML builders, and a label layout holds its own size
  - Line 758-768: ## 2026-12-08 - Shared print stack
  - Line 770-776: ## 2026-12-07 - Shared master label dialog
  - Line 778-782: ## 2026-12-04 - Shared date range controls
  - Line 784-788: ## 2026-12-01 - Private field naming
  - Line 790-794: ## 2026-12-01 - File-scoped namespaces
  - Line 796-800: ## 2026-12-01 - One padding-rule parser and a canonical lookup value
  - Line 803-817: ## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 014, 015)
[DOC-META-END]
-->

# Change Log

## 2026-12-29 - The multi-line master label passes the pre-print rule

- **Master labels are no longer refused as blank.** The Normal Labels rule looked for a text element named `Part ID`, which the rebuilt multi-line master layout no longer has — it prints one `Row{n}PartId` element per table row — so every master label was refused with "Tag 1 has no value for 'Part ID'". The rule now also accepts the master label's table-row part ids, so a populated master label prints and a master label with no part number in any row is still refused.
- Files: `Settings/PrintValidationRules.cs`.
- Tests: `Service_SharedPrintJobValidatorTests` covers a populated master label passing and a master label without a part number still being refused.

## 2026-12-29 - Master label accepts mixed POs and part numbers

- **One master label may cover several PO numbers and part numbers.** `Add Master Label` no longer rejects a selection whose rows differ in PO number, part number, location, work date or operator; the pending card shows the distinct parts and PO numbers, `WorkDate` is today, and `Helper_MasterLabelLines.Group` turns the rows into one printed line per distinct part and PO pair.
- Files: `ViewModels/ViewModel_Shared_MasterLabelDialog.cs`, `Models/Master/Model_MasterLabelPendingViewModel.cs`, `Views/View_Shared_MasterLabelDialog.xaml`, `Settings/LabelCatalog.cs`.
- Tests: `ViewModel_Shared_MasterLabelDialogTests`, `ViewModel_Shared_MasterLabelDialogMultiLabelTests`.

## 2026-12-29 - Print Saved Labels group panels use one smart selection button

- **Each group panel now offers a single button that names its next action.** It reads `Select all` while any row in the panel is unticked, including when none are, and `Select none` once every row is ticked; clicking it performs that action. Partial panels are completed in one click.
- Files: `Module_Shared/Models/Printing/Model_PrintSavedLabelGroupViewModel.cs`, `Module_Shared/Views/View_Shared_PrintSavedLabelsPage.xaml`.
- Tests: `ViewModel_Shared_PrintSavedLabelsTests` pins the text for none, some and all selected and the toggle through both states.

## 2026-12-29 - Print Saved Labels group headers read as table columns on a 12-hour clock

- **Each collapsed group header splits its heading into fixed-width columns.** The part number, label count, saved date and saved time now sit in their own 160, 96, 56 and 80 pixel columns, so rows line up from panel to panel instead of shifting with the text length.
- **The saved time uses a 12-hour clock.** `Model_PrintSavedLabelGroupViewModel` formats the time as `h:mm tt` (`1:17 PM`) and keeps the one-sentence `Title` for accessibility and tests.
- Files: `Module_Shared/Models/Printing/Model_PrintSavedLabelGroupViewModel.cs`, `Module_Shared/ViewModels/ViewModel_Shared_PrintSavedLabels.cs`, `Module_Shared/Views/View_Shared_PrintSavedLabelsPage.xaml`.
- Tests: `ViewModel_Shared_PrintSavedLabelsTests.InitializeAsync_ShouldSplitTheGroupHeadingIntoTableColumns_WhenRowsShareASaveTime` pins the four column values and the 12-hour time.

## 2026-12-28 - Favorite Setting orientation follows the driver's visible comment

- **Tray1 Plain no longer previews as landscape when the favorite is Portrait.** KONICA MINOLTA's `Tray1 Plain` EasySet record stores `nOrientation=2` even though the driver UI and the favorite's comment both report `Portrait`. `Helper_PrinterFavoriteSettings` now reads an explicit `Portrait` or `Landscape` line from the favorite comment before falling back to `nOrientation`, so the job `DEVMODE` and preview use the orientation the driver shows.
- Files: `Module_Shared/Helpers/Helper_PrinterFavoriteSettings.cs`.
- Tests: `Helper_PrinterFavoriteSettingsTests` covers a portrait comment with a conflicting `nOrientation=2` record and a landscape comment with `nOrientation` omitted.

## 2026-12-28 - Reference-book cards fit three per page and preview page changes serialize

- **Reference-book cards fit up to three per page and fill full pages with three.** For a type with three or more cards, the planner measures a three-up layout first and, when standard cards do not fit, falls back through compact photo/caption and two- or three-column field-grid profiles. This handles fallback-photo captions and dense custom-field lists that previously left pages with only two cards. No section page holds more than three cards, and the section badge centers its number vertically.
- **Changing the Favorite Setting no longer collides with the preview encoder.** `ReplacePages` raises `CurrentPageImage` once when the page count shrinks, and the preview window serializes GDI+ page rasterization behind a gate so the same metafile image is never drawn concurrently.
- **Reference-book photos honor EXIF orientation and centered text centers by glyph.** `Helper_ReferenceBookPageRenderer` reads the EXIF orientation tag (`0x0112`) and rotates or flips photos before scaling them into the frame. Centered single-line text, including section number badges, aligns the measured glyph bounds with the frame center.
- Files: `Module_Shared/Helpers/Helper_ReferenceBookPagePlanner.cs`, `Helper_ReferenceBookStyle.cs`, `Helper_ReferenceBookPageRenderer.cs`, `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`, and `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml.cs`.
- Tests: `Helper_ReferenceBookPagePlannerTests` pins three cards on a landscape page, the three-card page cap, and badge centering; `Helper_ReferenceBookPageRendererTests` pins all eight EXIF orientations and the rendered badge glyph center; `ViewModel_Shared_PrintPreviewTests` pins the single page-image notification.

## 2026-12-28 - Printing setup is the printer and its Favorite Setting

- **The operator now chooses only the printer and one of that printer's Favorite Settings.** The
  Printing settings page and the print preview load the selected printer's own favorites dynamically
  from the driver store, so favorite names are never hardcoded and printers without favorites offer
  only `Default Setting`.
- **Each job applies the chosen favorite to its own `DEVMODE` copy.** `Helper_PrinterDevMode` patches
  orientation, tray, media type and duplex into KONICA MINOLTA Universal PS's private block, keeps
  the driver's additive checksum in step, and calls `PrinterSettings.SetHdevmode`; the printer's
  stored defaults are never changed.
- **Removed the old tray, paper-type, colour, orientation and saved-driver-block machinery.**
  Deleted `Helper_PrintDialog`, `Helper_PrinterMediaMatch`, `Helper_PrinterPaperTypes`,
  `Model_PrinterPaperType`, `Model_PrintDialogChoice`, `Model_PrintPreviewOutcome` and the unused
  fields on `Model_PrintSetup`, `Model_PrinterCapabilities`, `Model_PrintOptions`,
  `Model_PrintTypeDefinition` and `Model_PrintDocument`. `IService_SharedPrintSettings.GetForJobAsync`
  is gone because `GetAsync` now serves jobs directly.
- Files: `Helpers/Helper_PrinterFavoriteSettings.cs`,
  `Models/Printing/Model_PrinterFavoriteSetting.cs`, `Helpers/Helper_PrinterDevMode.cs`,
  `Services/Service_SharedPrinterCapabilities.cs`, `Services/Service_SharedPrintSettings.cs`,
  `Services/Service_SharedPrintPreviewLauncher.cs`, `ViewModels/ViewModel_Shared_PrintPreview.cs`,
  `Views/View_Shared_PrintPreviewWindow.xaml`, `Module_Settings.Core` printing row/page.
- Tests: `Helper_PrinterFavoriteSettingsTests`, `Helper_PrinterDevModeTests`,
  `Service_SharedPrinterCapabilitiesTests`, `Service_SharedPrintSettingsTests`,
  `ViewModel_Shared_PrintPreviewTests`, `ViewModel_Settings_PrintingTests`.

## 2026-12-28 - A job is built from the printer's live defaults, not a saved driver block

- **`Service_SharedPrinterCapabilities.ApplyToJob` no longer applies the saved `DEVMODE` block.** The
  block is a snapshot of the driver's private data (paper type, device options, trays) from the last
  dialog acceptance; after the Receiving Printer Expo was replaced with a bizhub 361i the stored block
  kept asking the device for an old paper type, which the copier answered by demanding paper in the
  bypass tray while the app was set to Tray 2. Every job is now built from the printer's current
  defaults plus the setup's own resolved paper, tray, orientation, colour, paper type and copies.
- **`Resolve` no longer validates the saved driver block** for the same reason — the block is not
  applied, so it cannot refuse a job. `ApplyToJob` still writes the resolved page settings back
  through the driver (`TryWritePageSettings`) so the tray reaches the driver's private part.
- **`Helper_PrintDialog.Show` seeds the dialog from the setup fields** (paper, tray, orientation,
  colour, copies, paper type) instead of replaying the stored block, and
  `Service_SharedPrintPreviewLauncher.ShowSetupDialogAsync` drops the block from the saved setup
  rather than storing the dialog's snapshot.
- Files: `Services/Service_SharedPrinterCapabilities.cs`, `Helpers/Helper_PrintDialog.cs`,
  `Services/Service_SharedPrintPreviewLauncher.cs`.
- Tests: `Service_SharedPrinterCapabilitiesTests`.

## 2026-12-28 - The Printing page's paper type box fills from the driver

- **`Helper_PrinterPaperTypes.Read` no longer requires the driver to answer `DC_MEDIATYPES`.** The
  KONICA MINOLTA Universal PS driver answers only `DC_MEDIATYPENAMES`, so the old "both queries must
  succeed" check discarded every paper type and left the box disabled. Names are now read on their own
  and paired with the driver values when the driver supplies them; otherwise the value is
  `DMMEDIA_USER` (256) plus the name's index, which is the value a dialog-chosen Thick 3 carries
  (index 14, value 270).
- **Konica Universal PS models that enumerate no names at all get the driver's shared media type
  table**, so the box still offers the printer's paper types instead of nothing.
- Files: `Helpers/Helper_PrinterPaperTypes.cs`.
- Tests: `Service_SharedPrinterCapabilitiesTests`.

## 2026-12-23 - Every tooltip uses the shared tooltip behavior

- **All 194 remaining `ToolTipService.ToolTip` attributes across 59 views now use `TooltipBehavior`.**
  Static help-service keys bind `TooltipBehavior.ResourceKey`; literal text, value echoes and bound
  dynamic text bind `TooltipBehavior.FallbackText`. Each converted view declares the `shared`
  namespace for `Module_Shared.Services`.
- **Code-behind tooltips follow the same path.** `MainWindow`, `Control_Shared_ClickToEnlargeImageViewer`
  and `Control_Shared_MathQuantityTextBox` set `TooltipBehavior.FallbackText` or build their tooltip
  through `IService_SharedTooltip.CreateTooltip`.
- Tests: `View_Receiving_TooltipUsageTests`, `HelpButtonUsageTests`, `TitleBarVisualSourcePillTests`.

## 2026-12-23 - Shared tooltip renders rich help metadata

- **The existing shared tooltip now renders a rich card when its help record carries a title or
  footer.** `Model_TooltipPresentation` carries optional `Title`, `Footer`, `IconKind` and `Severity`;
  `Service_SharedTooltip` resolves them from the matching `Tooltip.<key>` help record while keeping
  the established body-text fallback order. Dynamic value echoes remain compact.
- **The rich renderer stays on the native `ToolTip` host.** `Module_Core/Themes/Tooltip.xaml` gains
  the card, accent rail, icon tile, header, body, divider and footer styles; Warning and Critical
  severities use the framework caution and critical brushes. No new package or service is added.
- **`TooltipBehavior` now replaces the attached tooltip when metadata changes and removes the
  tooltip it owns when both key and fallback clear**, without removing a tooltip owned elsewhere.
- Usage and content rules: `Documentation/How-To-Guides/Custom-Tooltips.md`.
- Tests: `Service_SharedTooltipTests`, `View_Receiving_TooltipUsageTests`.

## 2026-12-23 - Print setup carries the driver paper type

- **`Model_PrintSetup` stores a paper type name and driver value, and `Service_SharedPrinterCapabilities`
  validates and applies it to each job.** The driver media type is read from `DeviceCapabilities` and
  written into the job DEVMODE, with no-tray print types ignoring any saved choice. The print preview's
  setup dialog now saves accepted changes back to the print settings store.
- **Corrected the DEVMODE `dmDefaultSource` flag** (`DM_DEFAULTSOURCE`, `0x200`) used when reading the
  chosen tray, and added media type reading and writing alongside it.
- Files: `Models/Printing/Model_PrintSetup.cs`, `Models/Printing/Model_PrinterCapabilities.cs`,
  `Models/Printing/Model_PrinterPaperType.cs`, `Helpers/Helper_PrinterPaperTypes.cs`,
  `Helpers/Helper_PrinterDevMode.cs`, `Helpers/Helper_PrinterMediaMatch.cs`,
  `Services/Service_SharedPrinterCapabilities.cs`, `Services/Service_SharedPrintSettings.cs`,
  `Services/Service_SharedPrintTestPage.cs`, `Services/Service_SharedPrintPreviewLauncher.cs`,
  `ViewModels/ViewModel_Shared_PrintPreview.cs`.

## 2026-12-22 - Master label dialog opens fresh on every press

- **The shared master label dialog is built new for each open instead of being reopened after it closes.** Reusing one `WindowedContentDialog` threw "Element is already the child of another element" on the second press; Receiving, Dunnage, and Volvo now resolve a `Func<View_Shared_MasterLabelDialog>` per open, matching the saved-label window.
- Files: `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`, `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs`.

## 2026-12-22 - Title-bar version status pill publishes match or mismatch

- **The title bar shows the application version beside the Infor Visual source pill.** `ViewModel_Shared_VersionStatus` follows `IService_SoftwareVersionMonitor`, exposing the display text, match/mismatch state, accessible name and tooltip detail. `MainWindow.xaml` renders a green pill when the database required version matches and a red pill when it does not, with a tooltip naming both versions; a version that could not be read counts as a mismatch.
- Files: `ViewModels/ViewModel_Shared_VersionStatus.cs`, `MainWindow.xaml`, `MainWindow.xaml.cs`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.

## 2026-12-22 - Typed lookup collapses an empty header

- **`Control_Shared_TypedLookupTextBox` reserves no header space when `HeaderText` is empty.** The header text block now collapses and carries its own bottom margin instead of the outer stack spacing, so callers that draw their own label get the input aligned with sibling controls.

## 2026-12-22 - Enlarge-image popup gains an optional caption bar

- **The shared enlarge-image popup can label what it is showing.** `Control_Shared_ClickToEnlargeImage` now accepts `Caption` and `CaptionDetail` strings and draws them in a scrim-backed bar below the enlarged picture; both are optional, so callers that pass neither see the existing plain image view.
- Files: `Views/Controls/Control_Shared_ClickToEnlargeImage.xaml`, `Views/Controls/Control_Shared_ClickToEnlargeImage.xaml.cs`.

## 2026-12-21 - Title-bar Infor Visual pill, shared custom tooltip, and clickable group ticks

- **The title bar states which Infor Visual source is answering.** A circular pill beside the search box shows `V` while reads go to the Infor Visual database, `C` while they come from the cache, `?` until the first probe settles, and `!` when Infor Visual is unreachable and the cache cannot be read. `ViewModel_Shared_InforVisualCacheNotice` exposes the states and the detail text from the snapshot it already follows; `MainWindow.xaml` renders the pill and `MainWindow.xaml.cs` registers it as a title-bar passthrough region. Files: `MainWindow.xaml`, `MainWindow.xaml.cs`, `ViewModels/ViewModel_Shared_InforVisualCacheNotice.cs`, `Module_Core/Themes/Tooltip.xaml`, `App.xaml`, `App.xaml.cs`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.
- **The shared custom tooltip is ported from MTM_Waitlist.** `TooltipBehavior` (attached `ResourceKey`, `AssociatedFiles`, `FallbackText`), `IService_SharedTooltip` / `Service_SharedTooltip` (a themed tooltip card whose text resolves through `IService_Help`, with a Developer-role variant) and `SharedServiceLocator` live in `Module_Shared`; the chrome styles are `TooltipStandard*` and `TooltipDeveloper*` in `Module_Core/Themes/Tooltip.xaml`. The title-bar pill declares `shared:TooltipBehavior.FallbackText` bound to `VisualDatabaseDetail`.
- **The saved-label group checkbox toggles instead of only reporting.** The part ID card checkbox is two-state — checked only when every row in that card is ticked, empty otherwise — and clicking it selects every row in the card or clears them all. The group view model applies the selection once, idempotently, so x:Bind's two-way write-back cannot re-enter the setter. Files: `Models/Printing/Model_PrintSavedLabelGroupViewModel.cs`, `Views/View_Shared_PrintSavedLabelsPage.xaml`.
- Tests: `ViewModel_Shared_InforVisualCacheNoticeTests`, `Service_SharedTooltipTests`, `TitleBarVisualSourcePillTests`, `ViewModel_Shared_PrintSavedLabelsTests`.

## 2026-12-16 - Print preview opens without stalling and holds Print until ready

- **Slow printer work no longer blocks the preview.** Printer discovery, validation, page rendering, PNG encoding, and spooling run off the UI thread. Print stays disabled while pages load, redraw, or send, and the button reads Printing until the spooler answers.
- **The sending status window belongs to the preview.** The status window opens immediately over the preview window rather than the page behind it, and saved-label printing now uses the same status wrapper while its list and scrap-type reads run.
- Files: `Services/Service_SharedPrintPreviewLauncher.cs`, `ViewModels/ViewModel_Shared_PrintPreview.cs`, `Views/View_Shared_PrintPreviewWindow.xaml.cs`, `Module_LabelPrinting/Services/Service_LabelPrinting.cs`, `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`.
- Tests: `ViewModel_Shared_PrintPreviewTests`.
- 2026-12-16 follow-up: the preview reuses the worker's printer list, clears a stale saved driver block when the saved printer is gone, and the receive status window now closes as soon as the preview appears.
- 2026-12-16 print order: saved-label pickers present and send ticked rows in database entry order even when the table is sorted, and label queues, master-label history, and reprint history procedures now order by insertion order.
- 2026-12-16 saved-label groups: rows saved together are shown in collapsible sequence panels. The newest group opens expanded and the rest start collapsed; each group header has its own Select all and Select none buttons while the footer Select all and Deselect all cover every group. The selection window height is raised to 860 px. Files: `Models/Printing/Model_PrintSavedLabelRow.cs`, `Models/Printing/Model_PrintSavedLabelGroupViewModel.cs`, `ViewModels/ViewModel_Shared_PrintSavedLabels.cs`, `Views/View_Shared_PrintSavedLabelsPage.xaml`, `Views/View_Shared_PrintSavedLabelsDialog.cs`. Tests: `ViewModel_Shared_PrintSavedLabelsTests`.
- 2026-12-16 saved-label rows: replaced the nested data grid with responsive row layouts showing Part ID, Qty, Lot #, PO #, Label Number, and # of Items as the receiving tag's package summary (for example `Coils: 1 @ 4990 LBS`). Files: `Models/Printing/Model_PrintSavedLabelRow.cs`, `Models/Printing/Model_PrintSavedLabelRowViewModel.cs`, `Views/View_Shared_PrintSavedLabelsPage.xaml(.cs)`, `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`. Tests: `ViewModel_Shared_PrintSavedLabelsTests`.
- 2026-12-16 print menu: the Receiving and Non-Inventoried Labels shell footer now folds Print Blank Label, Print Saved Labels, and Print Master Label into one Print flyout menu, showing only the actions the page offers. The shell action bar view model exposes the menu's visibility and enabled state from its visible print slots. Files: `MainWindow.xaml`, `ViewModels/ViewModel_Shared_ShellActionBar.cs`. Tests: `ViewModel_Shared_ShellActionBarTests`, `ViewModel_Dunnage_ShellActionTests`.
- 2026-12-16 print-saved gate: Non-Inventoried Labels Print Saved Labels now follows the Receiving rule and enables from active label data alone, without the navigation-lock guard. File: `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs`.

## 2026-12-15 - Clear Label Data confirmation modal lists the rows being archived

- **The shared confirmation modal previews every queued row.** `View_Shared_ClearLabelDataDialog` takes a request built by `Helper_ClearLabelDataDialog` and renders a scrollable list of part, context, quantity and owner details instead of a plain text prompt.
- **Danger mode requires Shift and clear-all permission.** The modal keeps the normal accent when clearing only the signed-in operator's rows, and switches its header, icon, scope badge and primary button to the critical brush only when Shift requested clear-all and the user has Admin or Developer access. A shift request without access falls back to clearing the operator's own rows and explains why.
- Files: `Models/Dialogs/Model_Shared_ClearLabelDataDialogItem.cs`, `Models/Dialogs/Model_Shared_ClearLabelDataDialogRequest.cs`, `Helpers/Helper_ClearLabelDataDialog.cs`, `Views/View_Shared_ClearLabelDataDialog.xaml`, `Views/View_Shared_ClearLabelDataDialog.xaml.cs`.
- Tests: `Helper_ClearLabelDataDialogTests`.

## 2026-12-15 - Preview pages larger than one stream buffer arrive whole

- **The Volvo label preview showed only its top band.** `View_Shared_PrintPreviewWindow` wrote the PNG straight to a WinRT `InMemoryRandomAccessStream` adapter, which kept the final partial buffer of a page over 128 KB unflushed; the decoder displayed only the rows it received. `Helper_PreviewPageImage.EncodePng` now encodes into a plain `MemoryStream`, and the preview window reads that complete PNG through `AsRandomAccessStream()`.
- Files: `Helpers/Helper_PreviewPageImage.cs`, `Views/View_Shared_PrintPreviewWindow.xaml.cs`.
- Tests: `Helper_PreviewPageImageTests.EncodePng_ShouldKeepTheWholePage_WhenThePngExceedsTheStreamAdapterBuffer`.

## 2026-12-14 - Preview keeps the printer's page margins

- **The label now sits centred on the preview sheet.** `Helper_PrinterGeometry.ResolvePrintableArea` gained an overload that keeps the printer's `X`/`Y` printable-area offsets and swaps them with the sides for landscape. The preview renderer previously anchored the printable area at the page corner, shifting the label up and left inside the white sheet.
- Files: `Helpers/Helper_PrinterGeometry.cs`, `Services/Service_SharedPrintPreviewLauncher.cs`.
- Tests: `Helper_PrinterGeometryTests.ResolvePrintableArea_ShouldKeepTheMarginOffset_WhenTheLandscapeSheetReportsMargins`.

## 2026-12-14 - The dunnage tag passes the pre-print rules

- **The full dunnage tag was refused before its preview could open.** The normal-label rule required an
  element named `Part ID`, but the dunnage template prints its header/part in the label file's
  `HeaderText` control. `HeaderText` is now an accepted name for that value alongside `Part ID`; the
  receiving, master, Volvo and lot-code rules still require their own element.
- Files: `Settings/PrintValidationRules.cs`.
- Tests: `Service_SharedPrintJobValidatorTests.FindRefusal_ShouldAllowTheDunnageTag_WhenItsHeaderNamesThePart`.

## 2026-12-14 - Preview controls wait for the page image

- **Opening the print preview disables its controls while the page is prepared.** Rasterising the
  first page can take a moment, and Print, paging and the toolbar actions looked enabled but ignored
  clicks until it finished. The window now reports its loading state to the view model, which holds
  Print, paging, setup, toolbar and close actions disabled until the page image is ready; Print also
  refuses to send if called while loading.
- Files: `ViewModels/ViewModel_Shared_PrintPreview.cs`,
  `Views/View_Shared_PrintPreviewWindow.xaml`, `Views/View_Shared_PrintPreviewWindow.xaml.cs`.
- Tests: `ViewModel_Shared_PrintPreviewTests` covers the loading and ready command states and that
  Print does not send while loading.

## 2026-12-14 - Reprint rows show the quantity LABELVIEW prints

- **A reprinted row no longer lists 0 for its quantity.** The queue reader's fallback to the
  `quantity` column now works because the receiving stored procedures return it and carry
  `weight_quantity` through the archive and reprint copy. The Print Saved Labels table and the native
  label now agree with LABELVIEW for rows queued from history.
- Files: `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_GetAll.sql`,
  `sp_Receiving_LabelData_ClearToHistory.sql`, `sp_Receiving_LabelData_InsertFromHistory.sql`.
- Tests: `StoredProcedureInitialCoverageIntegrationTests` covers the quantity fallback, the archive
  copy and the reprint copy.

## 2026-12-11 - The last date filters move onto the shared flyout

- The five quick picks are their own control now, `Control_Shared_DateRangePicks`, so a surface that keeps its
  own Apply button draws the same picks from the same definition instead of a menu of its own.
- Four surfaces still showed a bare pair of date boxes. They now open the shared flyout: Volvo shipment
  history, Scanner history, the Reprint ribbon on all three reprint pages, and Receiving Analytics' Record Days
  page. The Reprint ribbon keeps "All" and its two recency presets, because those cut on when a row was written
  rather than on the day it happened.
## 2026-12-11 - The date-range flyout no longer scrolls sideways

- **The shared body was wider than its own popup.** A `FlyoutPresenter` is capped at `FlyoutThemeMaxWidth`
  (456 px) and spends 2 px on its border and 24 px on its content padding, so the body has 430 px to live in.
  The body asked for 440 px plus its own 16 px of padding, so every page that hosted a date filter showed a
  horizontal scroll bar under the Apply button. It is 400 to 416 px now: the five picks need 368 px, so
  nothing is squeezed and nothing scrolls.
- `DateRangeFlyoutUsageTests` reads both widths and fails if either passes 430, with the arithmetic written
  beside the assertion.

## 2026-12-11 - One date-range flyout, the same on every page

- **The shared flyout owns the whole shape now.** START DATE and END DATE labels over two edge-to-edge
  boxes, a row of five quick picks — Today, Yesterday, Week, Quarter, All — spread across the popup, and
  the apply button across the full width. A pick fills both boxes and leaves the flyout open, so the dates
  are read before `Apply Date Range` runs; that is the same two steps on every page.
- **The per-page variations are gone.** The control no longer carries an optional title, an optional
  footer caption or an optional second button, and with them went Reporting's three-button row,
  the Material Availability Board's `Use Today` button and its caption, Dunnage's quick-range drop-down,
  and the two page-set titles. The board's "leave both dates empty to count today's receipts" guidance
  moved into the button's tooltip, where it still explains the same rule.
- **The two analytics pages keep their `Date Type` drop-down.** Its list depends on the view mode
  (history presets look back, incoming presets look forward) and is richer than five picks, so it
  replaces the standard row through `PresetContent`. Everything else about those flyouts is the shared one.
- Files: `Views/Controls/Control_Shared_DateRangeFlyout.xaml(.cs)`, and the flyout markup plus the now
  unused preset handlers in Reporting, Dunnage, Receiving (lot code cards) and the ShipRec tools.
- Tests: `DateRangeFlyoutUsageTests` — no page sets the off-shape attributes, and the control still offers
  the five picks and the one accent apply button.

## 2026-12-11 - Printing help moved into the preview, off the print buttons

- **The print control no longer carries a help button.** Every surface that hosts it — Receiving, Dunnage,
  Volvo, Reporting, Scanner, Reprint and the ShipRec tools — showed a small circled question mark beside
  its print buttons, which the operator had to guess at before anything was on screen to explain. The
  control is print only now: its `OnHelpClick` handler, its `help` constructor parameter and
  `OpenHelpAsync` are gone, and so is `ForSurface`'s `help` argument.
- **The preview carries it instead.** `View_Shared_PrintPreviewWindow` has a square `HelpButtonStyle`
  button beside "Print setup...", which the launcher fills with a `Func<XamlRoot, Task>` that opens the
  same `Printing.PrintControl` topic through `IService_Help`, hosted in the preview's own root. Help is
  therefore read over the pages it explains, and it is available on every print path because every path
  goes through the preview.
- Files: `Views/Controls/Control_Shared_PrintControl.xaml(.cs)`, `ViewModels/ViewModel_Shared_PrintControl.cs`,
  `Views/View_Shared_PrintPreviewWindow.xaml(.cs)`, `Services/Service_SharedPrintPreviewLauncher.cs`,
  and the Receiving workflow's construction of the control.
- Tests: `HelpButtonUsageTests.PrintControl_ShouldOfferNoHelpButton_WhenThePrintingHelpMovedToThePreview`.

## 2026-12-11 - A preview opened from Print Saved Labels holds the rows, not the page behind them

- **The preview's owner is now the window that asked for it.** The saved-label control hands its own window
  handle to the print delegate (`InitializeAsync` and `ShowAsync` take it into `printRows`), and Receiving,
  Dunnage and Volvo pass that handle to the preview instead of the module page's. So the modality belongs to
  the rows being reviewed: the saved-label window is switched off — no re-ticking, no paging, no Close —
  until the preview has gone, and the page behind it is already off from the first modal hold.
- **The hold is still counted per window**, so closing the preview returns input to the saved-label window
  and closing that returns it to the page, in that order, whatever the operator does first.
- Files: `ViewModels/ViewModel_Shared_PrintSavedLabels.cs` (`OwnerWindowHandle`, three-argument print
  delegate), `Views/View_Shared_PrintSavedLabelsDialog.cs`, and the three module call sites.
- Tests: `ViewModel_Shared_PrintSavedLabelsTests` — the handle the control was given is the handle its print
  delegate receives.

## 2026-12-11 - One search box instead of a filter card, and it searches every column

- **The column-filter card is gone.** Five separate boxes (part, location, PO, operator, a day combo) and a
  Clear filters button took a whole row above the table and still could not reach the columns they did not
  name. They are removed from the surface, along with their view-model properties and the day-option list,
  so there is one way to narrow the list rather than two that behaved differently.
- **The search box now reads the whole row.** It matches label number, part, part description, quantity,
  location, PO, heat/lot, operator, day and the module's own row id, so a handler who knows the heat lot or
  the description — neither of which has a column — can reach the row. Everything is matched without regard
  to case, and the counts above the table still say "x of y saved row(s)".
- **Clear filters still exists as a command**, now gated on the search box being non-empty, for anything that
  binds it later; the table's own sorting is untouched.
- **The tick column is centred and the table fills its frame.** The checkbox column is 44 px with the box
  padded out of it and centred, and the Part, Location and PO columns are star widths (`2*`, `*`, `*`) with
  the rest sized to their content, so the columns always fill the grid instead of leaving an empty strip at
  the right-hand edge.
- Files: `Views/View_Shared_PrintSavedLabelsPage.xaml` (row 2 removed, the rows below it moved up),
  `ViewModels/ViewModel_Shared_PrintSavedLabels.cs`.
- Tests: `ViewModel_Shared_PrintSavedLabelsTests` — a row found by heat lot and by part description, a row
  found by quantity and by day, and clearing the search box restoring every row and switching the command
  back off.

## 2026-12-11 - Print Saved Labels can close itself once the labels are printed

- **A checkbox in the footer, off by default.** "Close after printing" sits centred in the bottom row and
  is kept per operator under the user-scoped `Printing:PrintSavedLabels.CloseAfterPrinting` setting
  (declared in the settings manifest with a default of `false`), so the control stays open for the next
  label unless this operator asked otherwise.
- **It acts only on a job that was sent.** The print action returns once its preview has gone, so the
  window closes after the operator has read the outcome and pressed Print. A preview dismissed without
  printing sent nothing and leaves the window open — closing then would drop the rows they were working
  through for no reason.
- Files: `ViewModels/ViewModel_Shared_PrintSavedLabels.cs`, `Views/View_Shared_PrintSavedLabelsPage.xaml`,
  `Module_Settings.Core/Defaults/settings.manifest.json`.
- Tests: `ViewModel_Shared_PrintSavedLabelsTests` — the window closes on a sent job when the box is ticked,
  stays open when it is not, stays open when the preview was dismissed, and the choice is saved per
  operator with "off" as the unwritten default.

## 2026-12-11 - Print Saved Labels and the preview hold the window that opened them

- **Both windows are modal now.** `Helper_ModalWindow.MakeModal(ownerHandle)` records the calling window as
  the new window's owner (Win32 `GWLP_HWNDPARENT`, so it stays in front and minimizes with it) and switches
  that owner off with `EnableWindow` — the input refusal a WinUI 3 `Window` gives no modal flag for. The
  saved-label control takes the calling window's handle on `ShowAsync`, and the preview uses the owner
  handle its request already carries, so the page behind cannot be typed into while a print is being
  reviewed or a saved row ticked.
- **The switch is counted, not toggled.** A preview opened from the saved-label window sits over the same
  main window that the saved-label window has already switched off, so `Helper_ModalOwnerLock` counts holds
  per owner and only the last release switches it back on. A zero or already-closed handle leaves the window
  modeless rather than disabling a window nobody can reach.
- Files: `Module_Core/Helpers/UI/Helper_ModalWindow.cs`, `Module_Core/Helpers/UI/Helper_ModalOwnerLock.cs`,
  `Views/View_Shared_PrintSavedLabelsDialog.cs`, `Services/Service_SharedPrintPreviewLauncher.cs`.
- Tests: `Helper_ModalOwnerLockTests` — first hold off, last release on, nesting, double dispose, no owner.

## 2026-12-11 - The preview draws its pages, and a status page says what a print is doing

- **The preview was recording a page it then threw away.** A page reached the window as a metafile
  recorded through the printer driver, and that recording costs about 200 ms a page whatever it holds
  (thirty empty pages measured 7.0 s). A label page is now drawn straight onto a bitmap at the
  printer's own sheet geometry — the same printable area, the same 150 dpi — which takes about 5 ms a
  page: a thirty-label job that spent 7.0 s preparing now spends 0.16 s. The pages are still produced
  by the same drawing code the printer runs, so what is reviewed is still what prints, and a table
  job or a printer that cannot be asked falls back to the metafile path unchanged.
- **Printer facts are read once, not once per page.** Installed printers and a printer's capability,
  paper and margin facts are cached for thirty seconds per printer name, so opening a preview no
  longer re-opens the driver for the same answers.
- **The preview page is the sheet the job prints on, in the sheet's own frame.** A driver states its
  printable area for the media as it sits in the printer — the Zebra reports 4 x 6 in while the page is
  6 x 4 in landscape — so the area is swapped into the page's frame from `PageSettings` instead of being
  read from a device context, which answers in whichever frame that driver prefers. A preview page is a
  bitmap the size of `DefaultPageSettings.Bounds`, the label fitted into that area exactly as the printer
  receives it; before this, a mini tag was fitted into a portrait area on a landscape sheet and printed
  preview half off the page.
- **A shared status page shows what the print is doing.** `IService_SharedProgressStatus` hands the
  caller a session that is an `IProgress<Model_SharedProgressStatus>` and an `IAsyncDisposable`: the
  caller reports a headline and a detail line, and disposing closes the window. The preview reports
  its preparation steps, and the same surface is shown while a job is being sent (spooling and
  logging), which used to be a frozen window.
- Files: `Services/Service_SharedPrintPreviewLauncher.cs`, `Services/Service_SharedPrinterCapabilities.cs`,
  `Services/Service_SharedProgressStatus.cs`, `Services/Model_SharedProgressSession.cs`,
  `Contracts/IService_SharedProgressStatus.cs`, `Contracts/ISharedProgressSession.cs`,
  `Models/Printing/Model_SharedProgressStatus.cs`, `Models/Printing/Model_PrintPreviewRequest.cs`,
  `ViewModels/ViewModel_Shared_ProgressStatus.cs`, `Views/View_Shared_ProgressStatusPage.xaml(.cs)`,
  `Views/View_Shared_ProgressStatusWindow.cs`.
- Tests: the progress session reports, marshals and closes once; the printer caches answer twice from
  one read; the preview sheet is the sheet's pixel size, the label sits inside the printable area, and
  a label larger than the area is shrunk into it rather than run off its edge.

## 2026-12-11 - Print Saved Labels is a table, with sorting and filters

- **The rows are a real `DataGrid`.** Column headings sort the table and a second click on the same
  heading reverses it, columns resize, and grid lines make the rows read as a table instead of cards.
  The tick that decides what prints is the grid's first column.
- **Filtering grew up beside the search box.** Part, location, PO, operator and day filters narrow the
  list as they are typed, the day filter offers only the days the rows actually fall on (newest
  first), and **Clear filters** restores every row. The counts read "x of y saved row(s)" while
  anything is narrowing the list, and the current-user switch keeps its own stored preference.
- **Behaviour that had to stay.** A row keeps its tick through a filter or sort change, the list keeps
  the module's own newest-first order until a heading is chosen, label numbers sort as numbers ("2"
  before "10"), and printing still sends exactly the rows that are ticked.
- Files: `Views/View_Shared_PrintSavedLabelsPage.xaml(.cs)`,
  `ViewModels/ViewModel_Shared_PrintSavedLabels.cs`.
- Tests: ascending and descending by a column, numeric label order, the module's order while unsorted,
  the part and day filters, and clearing every filter at once.

## 2026-12-11 - The miniature tags pass the pre-print rules

- **The Mini Labels rule looked for a control no 6 x 4 template has.** It required a label element named
  `Part ID`, while the miniature receiving tag prints its part number in the label file's own `Text9`
  and the miniature dunnage tag identifies itself in `HeaderText`. Every mini print was refused with
  "Tag 1 has no value for 'Part ID', so the tag would print blank" and never reached the spooler.
- **The rule now names the value once and the controls that carry it.** `PrintValidationRules` maps each
  required value to the display name the refusal uses and every element name that satisfies it, so the
  11 x 8.5 tags still check `Part ID` and the miniatures check `Text9` or `HeaderText`. A tag whose part
  number is blank is still refused, with the same message.
- Files: `Settings/PrintValidationRules.cs`.
- Tests: a miniature receiving tag with a part number passes, a blank one is refused naming Tag 1 and
  Part ID, and a miniature dunnage tag passes on its header.

## 2026-12-11 - A master label marks a welded coil

- **The master label's right-hand image becomes the weld notice for a welded part**, which is the swap
  the design's `WeldCheck` expression makes: the welder is drawn where the company logo sits, with
  `WELDED` under it. `Model_MasterLabelContent` gained `RequiresWeld`, and `Label_MasterTemplate`
  replaces its `WeldImage` graphic when it is set.
- **The dialog does not reach into a tool module for the list.** `Module_Shared` must not depend on a
  feature module, so `ShowAsync`/`InitializeAsync` take an optional `weldedPartsLoader`:
  `Func<Task<IReadOnlySet<string>?>>`. The Receiving workflow supplies its own
  `ReadWeldedCoilPartsAsync`; a caller that supplies none prints the logo, which is right for the
  Dunnage workflow because a dunnage tag has no coil.
- Files: `ViewModels/ViewModel_Shared_MasterLabelDialog.cs`,
  `Views/View_Shared_MasterLabelDialog.xaml.cs`, `Settings/LabelCatalog.cs`.
- Tests: the printed page carries the weld graphic and the caption when the loader names the part, and
  the catalogue's mini-label assumption now names the part number the band prints.

## 2026-12-10 - The print window is gone: every page prints from its own buttons

- **The unified print window is deleted.** `View_Shared_PrintWindow`, its five pages, its launcher,
  its page definitions and its dedicated tests are removed, along with the `OpensPage` decision each
  surface used to make. There is one way to print now, and it does not open a window.
- **`Control_Shared_PrintControl` is a row of plain print buttons.** A page that prints one kind of
  thing shows one button; a page that prints a label and a mini label shows two; a page that also prints
  a master label shows three. Each button sends its own job, and `Ctrl+P` sends the first one.
- **Every surface keeps its own wording.** Receiving's buttons read `Print Receiving Label(s)`,
  `Print Mini Receiving Label(s)` and `Print Master Receiving Label(s)`; Dunnage and Volvo use the same
  pattern with their own module name, and Volvo offers no mini label because it has none.

## 2026-12-10 - The print window's buttons size to their words, and the setup page stops offering Print

- **A long action is no longer clipped to its neighbour's width.** The strip's two action rows used an
  `ItemsWrapGrid`, which lays every item out in a cell sized from the first one, so `Print Master Label` and
  `Print Lot Code Cards` were cut off. The rows now use a horizontal `StackPanel` with `SpacingSnug`, which
  sizes each button to its own text.
- **The setup page owns no job.** `ViewModel_Shared_PrintWindowPage.OffersPrimaryPrint` is false on
  `Print settings`, and with it both the footer's `Print` and `Preview` are hidden — and the whole footer
  band with them — instead of offering an action that prints nothing.
- **The rail's padding was a number where a thickness belongs.** `View_Shared_PrintWindow` bound the rail's
  `Border.Padding` to `SpacingSnug` (a `Double`), which threw `XamlParseException` when the window opened;
  it now takes `PaddingSection`. The top-right `Close` button is gone (the title bar and `Esc` dismiss the
  window) and the printing help moved into the window header, where each page's view model answers it.
- Files: `Views/View_Shared_PrintWindow.xaml(.cs)`,
  `Views/Controls/PrintWindow/Control_Shared_PrintWindowStrip.xaml`,
  `ViewModels/PrintWindow/ViewModel_Shared_PrintWindowPage.cs`,
  `ViewModels/PrintWindow/ViewModel_Shared_PrintWindowPageSettings.cs`,
  `Views/Controls/Control_Shared_PrintControl.xaml(.cs)`, `Views/View_Receiving_Workflow.xaml` (scope caption).

## 2026-12-10 - A receipt whose part takes a lot code prints its cards in the same window

- **The card page follows the save.** `ViewModel_Receiving_Workflow` offers `Print Lot Code Cards` and, with
  it, the window's `Cards` page whenever a load just saved carries a lot number and a shape code and its part
  still receives a marking — the same rule the saved-label control uses. A receipt whose part needs no card
  never shows the page, and the choice is withdrawn when the entry step starts again or a save begins.
- **A choice can arrive after the control is built.** `ViewModel_Shared_PrintControl.SetSurfaceItem` adds or
  withdraws one surface choice by its action key, keeping the surface's order with the fallbacks last, and
  `WindowPages` is now read when the window opens instead of being fixed at construction.
- **The cards print from the window they belong to.** `ShowReceiptLotCodeCardsAsync` opens the existing lot
  code card window for the loads the save wrote, so the marking is cut out beside the tags it matches rather
  than from a different button.
- **Nothing spills outside the shell.** The action rows wrap inside the body, the result row scrolls instead
  of running past the edge, the busy text and the scope text are width-bound, and every right-aligned value
  in the page grids wraps.
- Files: `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`,
  `Module_Shared/ViewModels/PrintWindow/ViewModel_Shared_PrintWindowPageCards.cs`,
  `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml`,
  `Module_Shared/Views/View_Shared_PrintWindow.xaml`, `Module_Shared/Views/Controls/PrintWindow/*`.
- Tests: the card page arriving and being withdrawn with the choice, and the fallback staying last.

## 2026-12-10 - The print control is a button that opens the one print window

- **The control is a button again, and only a button.** `Control_Shared_PrintControl` is one `Print`
  button, one icon-only printing-help button and the scope text; the `SplitButton`, its `MenuFlyout` and the
  inline result strip are gone, so a print can no longer rearrange the page it was pressed on. The row keeps
  one height in every state, and the scope text collapses when it has nothing to say.
- **The window is the shell, and it has three bands.** `View_Shared_PrintWindow` is a header naming the job
  and its pages, a navigation pane beside a scrolling page body, and a footer holding `Preview` and the
  accent `Print` that never scrolls with the page. It is centred on `MainWindow`, sized from
  `Helper_WindowExtensions`, and a second press for the same job raises the window that is already open.
- **One page per scenario, each with its own words.** `Labels` leads with the count and the stock;
  `Mini labels` is a compact tag-and-stock page with none of the label page's card chrome; `Document` leads
  with the document's identity and points at `Preview`; `Cards` lists the count and the grouping; and
  `Print settings` is a set of `SettingsCard` rows. Each page has its own view model, so the wording, the
  count and the single-page replacement ("Print one label" or "Print one card") follow the kind of print.
- **A choice about another kind of print shows its page.** `Model_PrintControlItem.OpensPage` lets the
  mini-label choice open the `Mini labels` page instead of sending the job blind, and that page's Print sends
  the surface's own mini-label action.
- **The strip is one calm result, with the fallbacks demoted.** `Control_Shared_PrintWindowStrip` shows the
  job's own actions in the surface's order, the `IsFallback` choices (LABELVIEW) below them, then one result
  sentence with `Print again`, the reconfigure pair, the single-page replacement and `Details`, whose long
  printer text is bounded and scrolls. Actions are disabled while a job is in flight rather than hidden, and
  the progress sits beside them in the footer.
- Files: `Views/Controls/Control_Shared_PrintControl.xaml(.cs)`, `Views/View_Shared_PrintWindow.xaml(.cs)`,
  `Views/Controls/PrintWindow/*`, `ViewModels/PrintWindow/*`, `ViewModels/ViewModel_Shared_PrintControl.cs`,
  `Models/Printing/Model_PrintControlItem.cs`, `Models/Printing/Model_PrintWindowPageDefinition.cs`,
  `Enums/Enum_PrintWindowPage.cs`, `Contracts/IService_SharedPrintWindowLauncher.cs`,
  `Services/Service_SharedPrintWindowLauncher.cs`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`,
  `ViewModel_Receiving_Workflow`, `ViewModel_Reprint_ModuleBase`.
- Tests: `ViewModel_Shared_PrintWindowTests` covers the page a requester opens on, the mini-label page a
  choice adds, a choice moving the operator to that page, the wording a card run prints with, and the window
  opening through the launcher.

## 2026-12-09 - The print control is a window with one Close button

- **The control is a page in its own window.** `View_Shared_PrintSavedLabelsDialog` is now a plain window
  hosting `View_Shared_PrintSavedLabelsPage`, instead of a `WindowedContentDialog`. That host drew its own
  command bar under the page, so the footer's Close and a second, larger Close sat one above the other; the
  page's Close is the only one now, and it closes the window because the page raises `CloseRequested` when
  the view model's completion task finishes.
- **A window is built per press.** A window cannot be shown twice, so the surfaces take a
  `Func<View_Shared_PrintSavedLabelsDialog>` from the container and build a fresh window, with a fresh view
  model, each time the control is opened. Receiving, Dunnage and Volvo all follow that.
- **The wait has a progress bar.** Preparing the pages before the preview opens takes a moment, so the
  control now says what it is doing under an indeterminate `ProgressBar`: reading the saved rows, or
  "Preparing N row(s) on the normal label. The preview opens when the pages are ready…". The bar is the
  control's `IsBusy`, and both print buttons are held while it shows, so a second press cannot start a
  second job.
- Files: `Views/View_Shared_PrintSavedLabelsPage.xaml(.cs)`, `Views/View_Shared_PrintSavedLabelsDialog.cs`,
  `ViewModels/ViewModel_Shared_PrintSavedLabels.cs`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`,
  `ViewModel_Receiving_Workflow`, `ViewModel_Dunnage_WorkFlowViewModel`, `ViewModel_Volvo_ShipmentEntry`.
- Tests: the print work running with the control busy and saying what it prepares; the convention guards
  cover the new page markup.

## 2026-12-10 - The print control offers a marked lot's cards, and the preview closes once it has printed

- **A spooled job closes the preview.** `ViewModel_Shared_PrintPreview.PrintAsync` dismisses the window as
  soon as the launcher reports the job sent; a send that failed keeps the window open on the reason with the
  same button as a second attempt, so a refused printer is still fixable where it failed. The outcome is
  recorded in the job log either way, which is what the strip used to be for.
- **A row can say its label needs a lot code.** `Model_PrintSavedLabelRow.RequiresLotCode` lets a module flag
  the rows whose lot carries a marking. When at least one ticked row is flagged, the shared control shows a
  **Lot Code Cards** action in its footer and hides it again when the last such row is cleared, so a run of
  unmarked parts never sees it.
- **The module supplies the window.** `InitializeAsync` and `ShowAsync` take an optional
  `showLotCodeCards` delegate; the control knows nothing about cards beyond handing over the ticked rows, and
  a module that passes nothing shows no button at all.
- Files: `ViewModels/ViewModel_Shared_PrintPreview.cs`, `ViewModels/ViewModel_Shared_PrintSavedLabels.cs`,
  `Models/Printing/Model_PrintSavedLabelRow.cs`, `Views/View_Shared_PrintSavedLabelsDialog.xaml(.cs)`,
  `Settings/LabelCatalog.cs` (the card sheet's label entry).
- Tests: the preview closing on a sent job and staying open on a failed one, and the cards action appearing
  only for a ticked row that needs one.

## 2026-12-09 - The preview opens as one page: title, one toolbar, the sheet, and a footer

- **The header names the job and the build.** The title sits with the application version beside it, and one
  line under it names where the job goes — printer, paper, orientation, copies — with the page count left to
  the pager, which is the only place it is step-able. `Helper_SharedPrintJobSummaryText.DescribeDestination`
  renders that line; `Describe` keeps its existing wording for every other surface.
- **The toolbar is one card.** Printer, Greyscale, Pages, From and To, and **Print setup...** share a single
  rounded surface, and the range boxes carry compact spinners so the span is adjustable without a keyboard.
- **The page has a zoom that does something.** The slider sets `ZoomPercent` (25% … 400%) and the readout
  says what it is; the page is then drawn at its own size times that zoom and the surface scrolls, while
  **Fit to window** hands the size back to the surface. `PageDisplayWidth`/`PageDisplayHeight` turn the
  raster's 150 dpi pixels back into the sheet's physical size first, so 100% is the sheet's real size.
- **The notices take no room when they have nothing to say.** The printer warning, the table controls and
  the outcome sentence sit in stacks whose collapsed children leave no gap, so a label job shows the header,
  the toolbar, the sheet and the footer and nothing else.
- Files: `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml(.cs)`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`,
  `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs` (passes the application version),
  `Module_Shared/Helpers/Helper_SharedPrintJobSummaryText.cs`.
- Tests: the destination line with and without a paper, the zoom scaling the page and leaving fit-to-window,
  the version line, and the fit toggle now asserting the page size it hands over.

## 2026-12-10 - The saved-label control reads like a table, not a form

- **The control opens as a page, not as a stack of fields.** A title with the module's name in a chip
  beside it, a line saying what the list is for, then a toolbar card holding the two counts
  (`3 saved row(s)`, `1 selected`), the **Show labels for the current user** switch, a search box that
  narrows on label, part, location and PO, and **Refresh**. Rows draw as cards under a caption row, so
  the columns line up and the quantity sits right-aligned where an operator looks for it.
- **Select all and Deselect all are separate buttons** instead of one button that renamed itself, and the
  two print buttons are named for the label they print rather than carrying a count. Both print buttons
  and both selection buttons stay disabled while the list holds nothing.
- Files: `Module_Shared/Views/View_Shared_PrintSavedLabelsDialog.xaml`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintSavedLabels.cs`.
- Tests: the search narrowing the list and clearing it again, and Select all / Deselect all driving the
  selection count and the print buttons.
- **The window threw before it drew.** The toolbar card's `Padding` named `SpacingDefault`, a double, where a
  thickness belongs; the markup compiler cannot see a resource's type, so this compiled and threw
  `XamlParseException` the first time the control was opened — which the operator saw as the app exiting with
  no message. `ConventionGuardTests` now pairs `Padding`/`Margin` with a thickness token and every spacing
  property with a spacing one, and the rows sit in a bounded `ScrollViewer` over an `ItemsControl` so the
  table never asks a virtualising list to lay out against an unbounded height.

## 2026-12-09 - Print Saved Labels lights up only when there is something to print

- **The buttons are disabled while the table they read is empty.** Receiving and Dunnage fill the shell
  slot from the same `CanClearLabelData` the Clear Label Data button uses (which is
  `HasActiveLabelDataAsync()`, refreshed with the step and after a save or clear), minus the Shift-click
  behaviour; Volvo's page button rides `HasActiveQueueRows` through its command's `CanExecute`. The two
  buttons can no longer disagree about whether the queue holds rows.
- **The control lists the signed-in operator's rows by default.** `ViewModel_Shared_PrintSavedLabels` gained
  a **Show labels for the current user** switch, on by default, which filters the loaded rows by operator;
  turning it off lists every operator's rows. The choice is kept per operator as
  `Printing.PrintSavedLabels.CurrentOperatorOnly` (Bool, default `true`), so it survives the next visit, and
  the switch is hidden from an operator-less preview. Filtering replaces the collection instance and keeps
  each row's tick, so the list redraws once.
- Files: `Module_Shared/ViewModels/ViewModel_Shared_PrintSavedLabels.cs`,
  `Module_Shared/Models/Printing/Model_PrintSavedLabelRowViewModel.cs`,
  `Module_Shared/Views/View_Shared_PrintSavedLabelsDialog.xaml`,
  `Module_Settings.Core/Defaults/settings.manifest.json`, `ViewModel_Receiving_Workflow`,
  `ViewModel_Dunnage_WorkFlowViewModel.ShellActions`, `ViewModel_Volvo_ShipmentEntry` and its page.
- Tests: the filter on and off, the default when nothing is stored, the stored value being opened on, and
  the switch being written back for the operator.

## 2026-12-09 - Startup says which print types have no printer, and opens the page that fixes it

- **The shell checks the print setups once at startup.** `IService_SharedPrintSetupReadiness` reads every
  print type's saved setup for the signed-in operator and names the ones with no printer; a store that
  cannot be read counts as unconfigured, because the print would fail for the same reason.
- **The operator is told, then taken to Printing settings.** On the first activation `MainWindow` shows
  "Printers are not configured", listing the missing print types, with a single **OK**; acknowledging it
  enters settings mode on `View_Settings_Printing`, so the fix is in front of them instead of being
  discovered when the first label fails to print (FR-006, FR-041). Nothing is shown when every print type
  has a printer.
- Files: `Module_Shared/Contracts/IService_SharedPrintSetupReadiness.cs`,
  `Module_Shared/Services/Service_SharedPrintSetupReadiness.cs`, `MainWindow.xaml.cs`,
  `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.
- Tests: `Service_SharedPrintSetupReadinessTests` (nothing configured, everything configured, only some
  missing, and an unreadable store).

## 2026-12-09 - One control prints labels already saved on a label data table

- **`View_Shared_PrintSavedLabelsDialog`** (with `ViewModel_Shared_PrintSavedLabels`) is the one control for
  a module's saved label rows: it lists them, ticks the ones to send, and offers **Print Normal Label** and
  **Print Mini Label** — the second hidden for a module without a miniature tag (Volvo). The module supplies
  the rows and the print itself, so the shared code never knows what a dunnage, receiving or Volvo tag is.
- **The shell action bar gained a Print Saved Labels position**
  (`Model_ShellActionBarState.PrintSavedLabels`, projected by `ViewModel_Shared_ShellActionBar`, drawn by
  `MainWindow`) that sits immediately left of Print Master Label. Receiving and Dunnage fill it; Volvo has
  the same button on its shipment page.
- Files: `Module_Shared/Models/Printing/Model_PrintSavedLabelRow.cs` and its row view model,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintSavedLabels.cs`,
  `Module_Shared/Views/View_Shared_PrintSavedLabelsDialog.xaml` and its code-behind,
  `Module_Core/Models/UI/Model_ShellActionBarState.cs`, `MainWindow.xaml`,
  `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.
- Tests: `ViewModel_Shared_PrintSavedLabelsTests` (listing, select-all, only ticked rows sent, mini flag
  passed through, nothing sent with nothing ticked, mini hidden for Volvo).

## 2026-12-09 - The preview shows the whole sheet, on paper

- **The preview window was showing one corner of a 6599-pixel-wide image.** `View_Shared_PrintPreviewWindow`
  converted the page with `new Bitmap(page)`. A preview page is a metafile recorded in the printer's device
  pixels — Letter at 600 dpi is 6599 x 5112 — and its resolution becomes 96 once it is a bitmap, so WinUI
  took those as device-independent pixels. Inside a `ScrollViewer` with auto scrolling the image is measured
  at its natural size, `Stretch=Uniform` has nothing to fit, and the operator saw the top-left corner of the
  page (the logo, part of one blue letter) with no paper under it, because a metafile replays transparent.
- **`Helper_PreviewPageImage` rasterises the page for a screen.** It sizes the bitmap from the page's
  physical size (`Width / HorizontalResolution`) at 150 dpi, holds the long edge under 4000 px, paints the
  paper white and draws the metafile into the whole sheet, so the preview looks like the page the printer
  receives rather than a frame around a corner of it.
- **`Fit to window` now fits.** A `ScrollViewer` that keeps auto scrolling hands its content infinite room,
  so `Uniform` never shrank anything. The view model exposes `PageScrollMode` and
  `PageScrollBarVisibility`: scrolling is off while the page is fitted, and on when it is shown at its own
  size.
- Files: `Module_Shared/Helpers/Helper_PreviewPageImage.cs` (new),
  `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml` and its code-behind,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`.
- Tests: page size follows the sheet rather than the driver's pixels, a very large sheet is held under the
  pixel cap, the rendered image is the sheet's size, the paper is opaque white, and content keeps the place
  the page put it.

## 2026-12-09 - The master label dialog filters by the shared date flyout

- **Print Master Label no longer holds two bare date pickers.** The filter row opens
  `Control_Shared_DateRangeFlyout` from a button that names the range it is showing
  (`ViewModel_Shared_MasterLabelDialog.DateRangeText`), so the dialog matches every other date filter in
  the app and a later change to the shared body reaches it too. The shared control already lived in
  `Module_Shared/Views/Controls`; this dialog now draws its range with it instead of two pickers of its
  own.
- **The dialog's surface is a `ContentTemplate`, so the flyout is not a field in code-behind.** The
  button hands the flyout it opened over on `Click`, and the flyout's `Applied` action closes it and
  reloads the part suggestions — what the old per-picker `DateChanged` handler did. The old handler took
  a `CalendarDatePicker`; the filter itself still follows `FilterFrom`/`FilterTo` as before.
- Files: `Module_Shared/Views/View_Shared_MasterLabelDialog.xaml` and its code-behind,
  `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`.
- Tests: `DateRangeText` names both ends of a chosen range, says `Any date` while an end is missing, and
  notifies the button when an end changes.

## 2026-12-09 - Print and Preview stop failing on a printer that spells paper its own way

- **A driver's own spelling of a paper is now matched.** The receiving printer reports its Letter sheet
  as `8 1/2x11`, while the setup names `Letter`, so `ApplyToJob` found no paper, returned false, and the
  caller raised `InvalidOperationException: The saved setup for '\\mtmanu-dc01\Receiving Printer Expo'
  could not be applied.` The Print button reported the failure and Preview never rendered a page.
  Paper and tray matching now lives in `Helper_PrinterMediaMatch`: a name is matched as written, then as
  the standard size that name refers to, then by the page dimensions the setup carries, and a tray is
  matched by name or by the driver's number. `Resolve` uses the same matching, so the validator no longer
  refuses a setup whose paper is simply named differently.
- **A saved driver block, paper or tray the printer will not take is skipped, not fatal.** `ApplyToJob`
  now returns false only when the printer is not installed. A block that will not re-apply, or a paper or
  tray the queue no longer offers, is left to the printer's defaults; the preview has already told the
  operator which saved setting no longer fits (FR-062). The three callers that turned false into an
  exception now name the missing printer instead of the setup.
- **`Preview` on a surface that prints itself no longer does nothing.**
  `ViewModel_Shared_PrintControl.ShowPreviewAsync` returned silently when the surface had a launcher but
  built no request, which is the shape `ForSurface` creates (the report surfaces). It now runs that
  surface's own print action, which already opens the one preview, so Preview and Print show the same
  pages and nothing is sent until the operator presses Print (FR-001, FR-002).
- Files: `Module_Shared/Helpers/Helper_PrinterMediaMatch.cs` (new),
  `Module_Shared/Services/Service_SharedPrinterCapabilities.cs`,
  `Module_Shared/Contracts/IService_SharedPrinterCapabilities.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`,
  `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`,
  `Module_Shared/Services/Service_SharedPrintTestPage.cs`,
  `Module_LabelPrinting/Services/Service_LabelPrinting.cs`.
- Tests: `Helper_PrinterMediaMatchTests` (paper found by the driver's spelling, by the name ignoring
  spacing, by preference for the named paper, not found when the page is not offered, unnamed padded
  entries ignored; tray found by name ignoring spacing, not found when not offered or unnamed) and the
  `PrintControl` preview-fallback case.

## 2026-12-10 - The preview opens on a broken printer, and a repeat outlives a failure

- **A wrong printer no longer keeps the preview shut.** `ShowCoreAsync` used to run the whole validator
  before the window existed, so a first run with no saved setup, a stale saved printer, or a machine with
  no printer was refused away instead of shown. The validator now answers two questions rather than one:
  `FindDocumentRefusal` is the print type's own rules, which the operator cannot fix in the window, and
  `FindPrinterRefusal` is the printer alone. Only the first stops the job. The launcher resolves a usable
  printer from the installed ones for the render, drops the saved driver block when the printer changed
  because that block describes the printer that is gone, and opens the window on it. `FindRefusal` still
  composes both, which is what the direct path without a preview needs.
- **The navigation buttons grey out at the ends of a job.** `GoToFirst`, `GoToPrevious`, `GoToNext` and
  `GoToLast` now carry `CanExecute` and are told when the page changes, so First and Previous are disabled
  on the first page and Next and Last on the last (US1/AC2).
- **The preview centres on its owner.** `ShowWindowAsync` places the window over the middle of the window
  that asked for it, using the handle the request already carried for the print setup dialog (FR-015). A
  caller with no owner handle leaves the placement to Windows.
- **The preview renders off the UI thread.** The first render runs on a worker with the job's own token, so
  opening it never freezes the calling window, and every redraw does the same with the pages replaced back
  on the thread that asked. A redraw the operator has moved past, or a job cancelled underneath it, is
  abandoned rather than replacing the pages on screen (FR-069).
- **`Print again` survives a failure, and every host has a repeat path.** The strip offers the repeat after
  a job that failed, not only after one that went out, because that is the moment an operator wants it, and
  it always re-sends the retained request rather than building a new one. The three hosts whose own path
  prints labels (`ViewModel_Receiving_Workflow`, `ViewModel_Reprint_ModuleBase` and its three pages, and
  `ViewModel_Shared_MasterLabelDialog`) now feed the strip the request they used, or a delegate that
  repeats the snapshot the label service kept through the new
  `IService_LabelPrinting.PrintRetainedJobAsync`. No repeat reads a queue again (FR-057, FR-058, FR-071).
- **`Reconfigure` and `Use printer defaults` exist where the refusal names them.** A saved setup that no
  longer applies is tagged `RecommendsReconfigure` on the result, and the strip shows both answers:
  reconfigure runs the surface's print action again, and the defaults write the print type's own setup
  through `ApplyDefaultsAsync` (FR-062).
- **The legacy per-label setups are moved for real.** `MigrateLegacySetupsAsync` had no caller, so FR-044
  never ran. It is now tried from the first read of an operator's print settings, once per session in
  memory and once per operator through the seeded `Printing.Migration.Completed` guard. A migration that
  cannot run never fails the read it rode in on.
- **`Test print` proves the row the operator is looking at.** `PrintOnePageAsync` takes the setup instead of
  re-reading the store, so a printer chosen in the row and not yet saved is the one the test page goes to
  (FR-042, US7/AC2).
- **`PrintLabelsNativelyCommand` is gone.** Nothing had bound it since the Shift-click path left in US9.
  The five tests behind it now drive the control's own print action, which is the path an operator takes.
- Files: `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`,
  `Module_Shared/Services/Service_SharedPrintJobValidator.cs`,
  `Module_Shared/Services/Service_SharedPrintSettings.cs`,
  `Module_Shared/Services/Service_SharedPrintTestPage.cs`,
  `Module_Shared/Contracts/IService_SharedPrintTestPage.cs`,
  `Module_LabelPrinting/Contracts/IService_LabelPrinting.cs`,
  `Module_LabelPrinting/Services/Service_LabelPrinting.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`,
  `Module_Shared/Models/Printing/Model_PrintJobResult.cs`,
  `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml` and its code-behind,
  `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml` and its code-behind,
  `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`,
  `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs` and its three pages,
  `Module_Settings.Core/ViewModels/ViewModel_Settings_Printing.cs`.
- **The result strip is on every surface that has a print action of its own.** Nine report surfaces now
  host the one control and feed it the request they send: the delivery schedule, the receiving analytics,
  lot marking, the material availability board, the two material availability dialogs, the end-of-day
  report and the batch report. Each does the same three things: it holds a `PrintControl` built with
  `ViewModel_Shared_PrintControl.ForSurface`, it sends through `PrintControl.SendAndReportAsync(request)`
  so the strip keeps the request a repeat re-sends rather than re-running the query behind it, and it shows
  the control where its print button was. The control's own action runs that surface's print, so the
  button is never inert. Each surface keeps its own status sentence as well; the strip is an addition, not
  a replacement. Two surfaces are exempt and named: `Dialog_DunnageBookPreview` and
  `Dialog_Receiving_BatchReport` print from a modal dialog's primary button, so a strip inside the dialog
  would either duplicate the accept action or be gone by the time it had something to report; both keep
  their existing reporting and their document is unchanged.
- Feature: the unified print refactor (T134, T135, T136–T142).

## 2026-12-10 - The preview states its outcome, and the table controls are reachable

- **The preview no longer closes on the Print click.** `ViewModel_Shared_PrintPreview.PrintAsync` saves the
  setup, sends the job through the launcher's `SendJob`, and then leaves the window open with the outcome in
  the strip: `Sent 3 pages to Receiving Printer`, or the failure with its reason. The accent button reads
  `Print` until a job actually goes out and `Close` once it has, so a failed send is retried from the same
  button rather than by reopening the preview. Dismissing is `Dismiss()`, which answers `WasPrinted`, so a
  window closed after a successful send is never reported as a cancellation. The launcher returns
  `viewModel.LastResult ?? Cancel(result)`: the sentence the operator read and the entry in the log are the
  same object (FR-011).
- **A preview with no printer says so instead of failing at the spooler.** `IsPrinterMissing` is true only
  when the caller listed the printers and the list was empty; a preview whose caller listed none is in an
  unknown state, not a broken one, which is what a test or a bare preview is. `CanPrint` follows it, and the
  reason sits under the printer row in caution colour. A saved printer the machine no longer has is replaced
  by the machine default with the swap named on screen (FR-006, spec Edge Cases).
- **The result strip's three actions are reachable.** `Print again` repeats the retained job, `Details` opens
  the diagnostic sentence, and the single-label replacement prints one label of a multi-label job. Each is
  offered only when it can work: repeat after a job that went out, replacement when the retained job has more
  than one page. A window whose controls exist but cannot be reached is not a delivered surface (FR-011).
- **The table shaping is bound, and only where it belongs.** The preview window hosts the visible-column list
  with its ticks and `Move up` / `Move down`, the sort column and direction, the corrections column, the page
  count that follows each change, and `Export to Excel` through the same options that draw the pages. The
  window binds to the preview view model's own members rather than through the table's optional parent, so a
  label job binds to one empty list instead of a missing one. The panel shows only when the print type is
  table-shaped **and** the document filled the table slot, which is what keeps a chart-and-summary report of
  the same print type free of columns it has none of (FR-026 … FR-031, SC-004).
- Files: `Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_PrintControl.cs`,
  `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml` and its code-behind,
  `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml` and its code-behind,
  `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs`.
- Feature: the unified print refactor (T128–T131).

## 2026-12-10 - What the shared print stack settled, and what it deliberately did not do

- **The mediator deviation is waived, with a name and a date.** The four contracts a view model consumes
  directly, `IService_SharedPrintSettings`, `IService_SharedPrinterCapabilities`,
  `IService_SharedPrintJobValidator` and `IService_SharedPrintExcelExporter`, are plain services rather than
  MediatR handlers. The reason is in `plan.md` and holds: a preview window keeps state across many operator
  actions and a print job is one long cancellable operation, so a handler per action would put window state
  in the request pipeline without ever owning the `PrintDocument`. Owner: the repository maintainer
  (`JDKoll1982`). Expiry: **2027-06-30**, or earlier if the print stack moves onto handlers, re-checked at the
  next constitution audit. Settings persistence did not need the waiver: it still goes through
  `GetSettingQuery` and `SetSettingCommand`, which reuses `sp_SettingsCore_User_Upsert` and
  `sp_SettingsCore_User_GetByCategory`.
- **The mirror is a cache, never a store of record.** `Helper_SharedPrintSetupMirror` writes the operator's
  last-used setup to a local JSON file so a preview opens fast and a shop PC keeps each operator's own
  choice. The MySQL settings row is authoritative; the mirror carries `SavedAt` only so the newer copy can win
  and be written back to both. Losing the mirror costs one round trip, nothing else.
- **One dependency was added:** `ClosedXML`, for the Excel export the print control offers. WebView2 ships with
  Windows App SDK and is **not** the printing path: no print surface renders through a browser any more, and
  `Helper_PrintDocumentHtml` and `Helper_HtmlReportExport` were deleted once the grep showed no caller.
  The PDF export goes through QuestPDF, which the application already referenced, rendering the same block
  body the preview draws and the printer receives.
- **No stored procedure was added or edited, and no schema changed**, in MySQL or in SQL Server. Settings
  writes reuse the two existing procedures above; Infor Visual stayed read-only.
- Feature: the unified print refactor (T123).

## 2026-12-08 - Document orientation, uncalled HTML builders, and a label layout holds its own size

- `Model_PrintDocument` gained an optional `PreferLandscape`, meaning what the report reads best as rather than what it must be. A surface that prints fine either way leaves it null.
- `IService_SharedPrintSettings.GetForJobAsync(printTypeKey, preferredLandscape)` is now what a job reads its setup through. A saved setup always wins, because the operator's own choice outranks the author's (FR-007). Only an unsaved setup defers to the document, and only when the document says something.
- That refines the spec's "Letter portrait when nothing is saved" assumption to **the document's preference, portrait by default**. The print type's own `DefaultLandscape` still decides for a document that says nothing.
- Landscape is now asked for by three documents that cannot hold their columns in portrait: the **delivery schedule** (13 columns), the **material availability transaction sheet** (13 columns, eight of them blank for the operator to write into) and, once it exists, any table of the same width. The **batch report was checked and does not need it**: its widest table is five columns, two of them flexible, and it reads properly in portrait.
- This fixes trimmed PO numbers and dates on the delivery schedule honestly, instead of leaving an operator to discover that they must widen the page themselves.
- **Known residue for the deletion pass, now paid.** `IService_Tool_MaterialAvailabilityBoard.FormatBoardForPrintAsync` and its implementation built an HTML report nothing called; both went in the polish pass, with the sixteen tests that described them, once a grep confirmed no caller.
- **Reading of a scope-count requirement.** FR-067 asks each surface to name the scope its print action uses, with the count beside the name; it does not ask for one panel aggregating every scope. `Model_ReceivingQueueScopeCounts` holds `This receipt`, `Selected reprint batch` and `Shared receiving queue` as three separate named counts with no total, and each surface shows the ones it can vouch for. A single panel showing all three would make the receiving module read the reprint module's queue, which the module boundaries push against and nothing in the spec requires. If a combined panel is ever wanted, it is its own small feature.
- Feature: the unified print refactor (US11 and the US6 follow-ups).

## 2026-12-08 - Shared print stack

- Added the one print-type catalogue (`PrintTypeCatalog`) and the per-label lifecycle catalogue (`LabelCatalog`), with `normal labels`, `mini labels` and `normal print paper` as the only three print types and six label entries.
- Added the print models: `Model_PrintTypeDefinition`, `Model_LabelDefinition`, `Model_PrintDocument` (label pages or an ordered body of text, image and table blocks), `Model_PrintBlock`, `Model_PrintColumn`, `Model_PrintOptions`, `Model_PrintPageRange`, `Model_PrintPreviewRequest`, `Model_PrintJobResult`, `Model_PrintJobSummary`, `Model_PrinterCapabilities` and `Model_PrintResolution`. `Model_PrintSetup` gained `SavedAt` (UTC) and its remark now describes print types rather than a label, a card sheet or an overlay.
- Added the four shared contracts and their implementations: `Service_SharedPrintSettings` (one store keyed by print type and operator, with a local JSON mirror carrying `SavedAt` so the newer copy wins and is written back to both), `Service_SharedPrinterCapabilities` (the one owner of installed printers, offered paper and trays, resolution, and applying a setup to one job), `Service_SharedPrintJobValidator` (the print type's rules plus the printer's health, answering with the failing check named and never throwing) and `Service_SharedPrintJobLogger` (one structured entry per job).
- Added `PrintValidationRules`, the one rule table with an entry per print type: required part number per tag, barcode values Code 128 can encode, the copies ceiling, table rows and document title, and a printer that reports no printable area. Optional label fields are never refused.
- Added `Helper_SharedPrintSetupMirror` and `Helper_SharedPrintResultText` (a result reads as sent, never as printed).
- `Helper_PrinterDevMode.TryApply` now refuses a block that is not structurally a `DEVMODE` or that names another printer, which its own remark already promised; `SetHdevmode` accepts such a buffer without complaint.
- Settings writes reuse `sp_SettingsCore_User_Upsert` through `IService_SettingsCoreFacade`; no stored procedure was added and no schema changed. The `Printing` settings category, its three print-type keys and the migration guard are seeded in `settings.manifest.json`.
- **Legacy setup migration decision.** The settings registry only accepts keys the manifest declares, so the one-time migration could not read anything: `GetSettingAsync("LabelPrinting", …)` answered `Unknown setting` and every operator's saved printer would have been silently ignored. The manifest now declares the `LabelPrinting` category with one `<LabelKey>.PrintSetup` key per label (`Receiving`, `ReceivingMini`, `Master`, `Dunnage`, `DunnageMini`, `Volvo`), so the migration reads the real rows and moves each to its print type. Nothing is deleted, no table, column or procedure changed, and a target that already holds a newer value still wins. A key with no stored row reads its empty default, which the migration treats as "nothing to move".
- Feature: the unified print refactor (Foundational phase, T004–T027).

## 2026-12-07 - Shared master label dialog

- One `View_Shared_MasterLabelDialog` serves Receiving, Dunnage and Volvo. It is a `DevWinUI.WindowedContentDialog` whose surface is a `ContentTemplate` over `ViewModel_Shared_MasterLabelDialog`, because the dialog root is not a `FrameworkElement` and page-root `x:Bind` is rejected there.
- Row selection uses one `DevWinUI.CheckBoxWithDescriptionControl` per source row, each pending label is a `DevWinUI.Card` with a remove action, `Save & Print` is a `DevWinUI.ProgressButton` with a `DevWinUI.LoadingIndicator`, and results surface through `DevWinUI.GrowlHost`.
- Piece quantity is a read-only total of the rows' `WeightQuantity`. There is no quantity input, and the pipe lot string and the newline row text never reach the visual tree; they exist for LabelView only.
- Label indices count up from 1 per session and never renumber. Removing a card releases its rows.
- Feature: `specs/019-master-label-print`.

## 2026-12-04 - Shared date range controls

- Added `Views/Controls/Control_Shared_DateRangeRow`, the one date range row in the app: an optional caption above each box, two boxes that stretch to the width they are given, and a `to` connector centred in the auto middle column with equal gaps either side.
- Added `Views/Controls/Control_Shared_DateRangeFlyout`, the one popup body that hosts that row, plus an optional preset area, an optional footer note, the apply action, and an optional secondary action.
- Each page keeps its own shortcuts through `PresetContent`, so no filter lost a preset; the page code-behind only closes the flyout on `Applied` or `SecondaryClicked`.

## 2026-12-01 - Private field naming

- Renamed 4 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - File-scoped namespaces

- Converted 5 files to the file-scoped namespace form (`namespace X;`) and de-indented each body by one level.
- Whitespace and the namespace declaration only. No type, member, using, or preprocessor directive changed; each conversion was proven by comparing the whitespace-free token stream before and after.
- Source: `convention-violations.json` rule `layout.file-scoped-namespace`, applied by spec `009-convention-file-scoped-namespaces`. No accepted deviations.

## 2026-12-01 - One padding-rule parser and a canonical lookup value

- Added `Model_SharedLookupPrefixPaddingRule.ParseMany`, the single reader of the stored part-number padding rules. It replaces three view-level copies across Receiving and Scanner.
- Added `Model_SharedLookupValidationResult.CanonicalValue`, the "resolved unless blank, else formatted, trimmed" rule the lookup controls had duplicated.
- Source: `convention-violations.json` rule `mvvm.thin-codebehind`, applied by spec `012-convention-codebehind-thinning`.


## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 014, 015)

- `xaml.spacing-scale`: 30 finding(s) resolved.
- `xaml.no-raw-fontsize`: 12 finding(s) resolved.
- `layout.file-scoped-namespace`: 5 finding(s) resolved.
- `mvvm.thin-codebehind`: 5 finding(s) resolved.
- `naming.static-field-s`: 4 finding(s) resolved.
- `async.no-async-void`: 1 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.

