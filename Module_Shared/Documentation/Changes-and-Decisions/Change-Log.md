<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-10
- Quick TOC:
  - Line 36-52: ## 2026-12-10 - The print window is gone: every page prints from its own buttons
  - Line 54-71: ## 2026-12-10 - The print window's buttons size to their words, and the setup page stops offering Print
  - Line 55-75: ## 2026-12-10 - A receipt whose part takes a lot code prints its cards in the same window
  - Line 77-108: ## 2026-12-10 - The print control is a button that opens the one print window
  - Line 110-129: ## 2026-12-09 - The print control is a window with one Close button
  - Line 131-148: ## 2026-12-10 - The print control offers a marked lot's cards, and the preview closes once it has printed
  - Line 150-170: ## 2026-12-09 - The preview opens as one page: title, one toolbar, the sheet, and a footer
  - Line 172-191: ## 2026-12-10 - The saved-label control reads like a table, not a form
  - Line 193-212: ## 2026-12-09 - Print Saved Labels lights up only when there is something to print
  - Line 214-228: ## 2026-12-09 - Startup says which print types have no printer, and opens the page that fixes it
  - Line 230-246: ## 2026-12-09 - One control prints labels already saved on a label data table
  - Line 248-269: ## 2026-12-09 - The preview shows the whole sheet, on paper
  - Line 271-286: ## 2026-12-09 - The master label dialog filters by the shared date flyout
  - Line 288-318: ## 2026-12-09 - Print and Preview stop failing on a printer that spells paper its own way
  - Line 320-388: ## 2026-12-10 - The preview opens on a broken printer, and a repeat outlives a failure
  - Line 390-421: ## 2026-12-10 - The preview states its outcome, and the table controls are reachable
  - Line 423-446: ## 2026-12-10 - What the shared print stack settled, and what it deliberately did not do
  - Line 448-457: ## 2026-12-08 - Document orientation, uncalled HTML builders, and a label layout holds its own size
  - Line 459-469: ## 2026-12-08 - Shared print stack
  - Line 471-477: ## 2026-12-07 - Shared master label dialog
  - Line 479-483: ## 2026-12-04 - Shared date range controls
  - Line 485-489: ## 2026-12-01 - Private field naming
  - Line 491-495: ## 2026-12-01 - File-scoped namespaces
  - Line 497-501: ## 2026-12-01 - One padding-rule parser and a canonical lookup value
  - Line 504-518: ## 2026-12-01 - Convention remediation (specs 008, 009, 011, 012, 014, 015)
[DOC-META-END]
-->

# Change Log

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
- Feature: `specs/020-unified-print-preview` (T134, T135, T136–T142).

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
- Feature: `specs/020-unified-print-preview` (T128–T131).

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
- Feature: `specs/020-unified-print-preview` (T123).

## 2026-12-08 - Document orientation, uncalled HTML builders, and a label layout holds its own size

- `Model_PrintDocument` gained an optional `PreferLandscape`, meaning what the report reads best as rather than what it must be. A surface that prints fine either way leaves it null.
- `IService_SharedPrintSettings.GetForJobAsync(printTypeKey, preferredLandscape)` is now what a job reads its setup through. A saved setup always wins, because the operator's own choice outranks the author's (FR-007). Only an unsaved setup defers to the document, and only when the document says something.
- That refines the spec's "Letter portrait when nothing is saved" assumption to **the document's preference, portrait by default**. The print type's own `DefaultLandscape` still decides for a document that says nothing.
- Landscape is now asked for by three documents that cannot hold their columns in portrait: the **delivery schedule** (13 columns), the **material availability transaction sheet** (13 columns, eight of them blank for the operator to write into) and, once it exists, any table of the same width. The **batch report was checked and does not need it**: its widest table is five columns, two of them flexible, and it reads properly in portrait.
- This fixes trimmed PO numbers and dates on the delivery schedule honestly, instead of leaving an operator to discover that they must widen the page themselves.
- **Known residue for the deletion pass, now paid.** `IService_Tool_MaterialAvailabilityBoard.FormatBoardForPrintAsync` and its implementation built an HTML report nothing called; both went in the polish pass, with the sixteen tests that described them, once a grep confirmed no caller.
- **Reading of a scope-count requirement.** FR-067 asks each surface to name the scope its print action uses, with the count beside the name; it does not ask for one panel aggregating every scope. `Model_ReceivingQueueScopeCounts` holds `This receipt`, `Selected reprint batch` and `Shared receiving queue` as three separate named counts with no total, and each surface shows the ones it can vouch for. A single panel showing all three would make the receiving module read the reprint module's queue, which the module boundaries push against and nothing in the spec requires. If a combined panel is ever wanted, it is its own small feature.
- Feature: `specs/020-unified-print-preview` (US11 and the US6 follow-ups).

## 2026-12-08 - Shared print stack

- Added the one print-type catalogue (`PrintTypeCatalog`) and the per-label lifecycle catalogue (`LabelCatalog`), with `normal labels`, `mini labels` and `normal print paper` as the only three print types and six label entries.
- Added the print models: `Model_PrintTypeDefinition`, `Model_LabelDefinition`, `Model_PrintDocument` (label pages or an ordered body of text, image and table blocks), `Model_PrintBlock`, `Model_PrintColumn`, `Model_PrintOptions`, `Model_PrintPageRange`, `Model_PrintPreviewRequest`, `Model_PrintJobResult`, `Model_PrintJobSummary`, `Model_PrinterCapabilities` and `Model_PrintResolution`. `Model_PrintSetup` gained `SavedAt` (UTC) and its remark now describes print types rather than a label, a card sheet or an overlay.
- Added the four shared contracts and their implementations: `Service_SharedPrintSettings` (one store keyed by print type and operator, with a local JSON mirror carrying `SavedAt` so the newer copy wins and is written back to both), `Service_SharedPrinterCapabilities` (the one owner of installed printers, offered paper and trays, resolution, and applying a setup to one job), `Service_SharedPrintJobValidator` (the print type's rules plus the printer's health, answering with the failing check named and never throwing) and `Service_SharedPrintJobLogger` (one structured entry per job).
- Added `PrintValidationRules`, the one rule table with an entry per print type: required part number per tag, barcode values Code 128 can encode, the copies ceiling, table rows and document title, and a printer that reports no printable area. Optional label fields are never refused.
- Added `Helper_SharedPrintSetupMirror` and `Helper_SharedPrintResultText` (a result reads as sent, never as printed).
- `Helper_PrinterDevMode.TryApply` now refuses a block that is not structurally a `DEVMODE` or that names another printer, which its own remark already promised; `SetHdevmode` accepts such a buffer without complaint.
- Settings writes reuse `sp_SettingsCore_User_Upsert` through `IService_SettingsCoreFacade`; no stored procedure was added and no schema changed. The `Printing` settings category, its three print-type keys and the migration guard are seeded in `settings.manifest.json`.
- **Legacy setup migration decision.** The settings registry only accepts keys the manifest declares, so the one-time migration could not read anything: `GetSettingAsync("LabelPrinting", …)` answered `Unknown setting` and every operator's saved printer would have been silently ignored. The manifest now declares the `LabelPrinting` category with one `<LabelKey>.PrintSetup` key per label (`Receiving`, `ReceivingMini`, `Master`, `Dunnage`, `DunnageMini`, `Volvo`), so the migration reads the real rows and moves each to its print type. Nothing is deleted, no table, column or procedure changed, and a target that already holds a newer value still wins. A key with no stored row reads its empty default, which the migration treats as "nothing to move".
- Feature: `specs/020-unified-print-preview` (Foundational phase, T004–T027).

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

