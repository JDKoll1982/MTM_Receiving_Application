# Implementation Plan: Unified Print Preview

**Scale note (oversized).** This change spans about 72 files across nine modules plus the shared print stack: one new preview window, three shared services, two catalogues, one settings page, eighteen migrated print surfaces, and the deletion of the Label Overlay. Read **Call paths** before the design sections, because it shows where the seams are, and treat the **Surface migration** table as the checklist that decides when the work is finished. The specification is the authority: 79 requirements and 19 success criteria, with `P-01`…`P-21` carried by the register in `spec.md`. Each P-id has one anchoring requirement named here: P-05 is anchored by FR-041, P-06 by FR-023, P-07 by FR-033, P-08 by FR-050 and P-09 by FR-067; the register lists the requirement set for every other P-id.

## Summary

One WinUI 3 window and one view model replace both previews that exist today. Labels keep their millimetre-exact GDI+ drawing and table documents are paginated by one shared page renderer; both are shown and printed from the same document, the same page calculations and the same printer-aware printable area, so a page cannot differ between screen and paper. Print setups move from per label to per print type, held in the settings core and mirrored to a local JSON copy for offline and last-used reads, validated against the printer's real capabilities, and applied to the job only. Every surface in FR-002 is re-pointed at that window through one print control, the direct-print path gains the complete saved setup and stops spooling on the UI thread, and the Label Overlay is removed.

`ClosedXML` is added for the table export. It is the only new package; `QuestPDF` stays until the saved end-of-day PDF can be produced from the shared document without losing content, and `WebView2` (which ships with the Windows App SDK) is not on the printing path at all.

## Project Structure

```text
Module_Shared/
  Contracts/
    IService_SharedPrintPreviewLauncher.cs      new
    IService_SharedPrintSettings.cs             new
    IService_SharedPrinterCapabilities.cs       new
  Enums/
    Enum_PrintTypeShape.cs                      new
    Enum_PrintBlockKind.cs                      new
    Enum_PrintDocumentKind.cs                   new
    Enum_PrintTextStyle.cs                      new
    Enum_PrintJobOutcome.cs                     new
  Models/Printing/
    Model_PrintSetup.cs                         changed: SavedAt, print-type key, no label wording
    Model_PrintPreviewOutcome.cs                kept: the pinned existing outcome type
    Model_PrintDialogChoice.cs                  kept: the Print setup exception path
    Model_PrintTypeDefinition.cs                new
    Model_LabelDefinition.cs                    new
    Model_PrintDocument.cs                      new: title, label pages, or an ordered body of blocks
    Model_PrintBlock.cs                         new: one text line, image or table
    Model_PrintColumn.cs                        new
    Model_PrintControlItem.cs                   new: one menu item of the print control
    Model_PrintOptions.cs                       new
    Model_PrintPageRange.cs                     new: the three range choices and their refusal
    Model_PrintResolution.cs                    new: what a capability resolution concluded
    Model_PrintJobResult.cs                     new
    Model_PrintPreviewRequest.cs                new
    Model_PrinterCapabilities.cs                new
    Model_PrintJobSummary.cs                    new
  Settings/
    PrintTypeCatalog.cs                         new
    LabelCatalog.cs                             new
    PrintValidationRules.cs                     new: the one rule table, one entry per print type
  Helpers/
    Helper_PrintPreview.cs                      removed
    Helper_PrintDialog.cs                       kept: reuse for Print setup only
    Helper_PrinterDevMode.cs                    kept: the DEVMODE interop, reused not duplicated
    Helper_SharedPrintTablePageRenderer.cs      new
    Helper_SharedPrintSetupMirror.cs            new
    Helper_SharedPrintJobSummaryText.cs         new: the one-line summary
    Helper_SharedPrintResultText.cs             new: the result sentence
  Services/
    Service_SharedPrintPreviewLauncher.cs       new
    Service_SharedPrintSettings.cs              new
    Service_SharedPrinterCapabilities.cs        new
    Service_SharedPrintJobValidator.cs          new
    Service_SharedPrintJobLogger.cs             new
    Service_SharedPrintExcelExporter.cs         new
  ViewModels/
    ViewModel_Shared_PrintPreview.cs            new
    ViewModel_Shared_PrintTableOptions.cs       new: composed into the preview view model
  Views/
    View_Shared_PrintPreviewWindow.xaml         new (+ .xaml.cs, window only)
  Views/Controls/Control_Shared_PrintControl.xaml   new (+ .xaml.cs, one control per surface)

Module_LabelPrinting/
  Labels/
    Receiving/Label_ReceivingTemplate.cs        kept: parity anchor, unchanged geometry
    ReceivingMini/Label_ReceivingMiniTemplate.cs        new
    Master/Label_MasterTemplate.cs                      new
    Dunnage/Label_DunnageTemplate.cs                    new
    DunnageMini/Label_DunnageMiniTemplate.cs            new
    Volvo/Label_VolvoTemplate.cs                        new
  Services/Service_LabelPrinting.cs             changed: print-type setup, worker thread, result model
  Services/Service_LabelPrintSettings.cs        changed: label key resolves to a print type, delegating to the shared store
  Services/Helper_LabelPageRenderer.cs          kept
  Contracts/IService_LabelPrinting.cs           changed: returns Model_PrintJobResult
  Contracts/IService_LabelPrintSettings.cs      kept: label key to print type to setup

Module_Settings.Core/
  Views/View_Settings_Printing.xaml             new (+ .xaml.cs, navigation only)
  ViewModels/ViewModel_Settings_Printing.cs     new
  Views/View_Settings_CoreNavigationHub.xaml    changed: Printing card
  Views/View_Settings_CoreWindow.xaml.cs        changed: header mapping
  Defaults/settings.manifest.json               changed: Printing category, three type keys, overlay keys removed

Module_Receiving/            Label Overlay removed; finish page and batch report re-pointed
Module_Reprint/              reprint pages: one print control, scope, Print again
Module_Dunnage/Module_Volvo/ label actions re-pointed at native layouts
Module_ShipRec_Tools/        lot marking, board and dialogs, dunnage book, delivery schedule, analytics
Module_Core/                 Helper_PrintDocumentHtml removed: no surface opens a browser
Module_Reporting/            end-of-day report into the preview, PDF output kept
MainWindow.xaml              Overlay action slot removed
Infrastructure/DependencyInjection/ModuleServicesExtensions.cs   registrations added and removed

MTM_Receiving_Application.Tests/Unit/
  Module_Shared/Printing/                      new: catalogue, setup merge, capabilities, validator
  Module_LabelPrinting/Labels/                 new: one fixture and reference rendering per label
  Module_Shared/ViewModels/                    changed: preview view model
  Module_ShipRec_Tools/ViewModels/             new: delivery schedule and receiving analytics print tests
  Module_Receiving/Module_Reprint/             changed: overlay tests removed, surface tests re-aimed
```

**Structure Decision**: one project, modules as folders, so the shared print stack lives in `Module_Shared` under the `*_Shared*` naming the module already uses. Label *drawing* stays in `Module_LabelPrinting/Labels` because the specification makes that the parity anchor. The shared layer owns documents, options, jobs, capabilities and the window; it never computes label geometry, but it does hold a label document's pages as the `Model_LabelLayout` values the label templates produced, so `Module_Shared` reads that type from `Module_LabelPrinting` and one project keeps that reference a folder reference, not a module boundary crossing.

## 1. The preview window and view model

`View_Shared_PrintPreviewWindow` is one WinUI 3 `Window` with `ViewModel_Shared_PrintPreview` as its only view model, opened by `IService_SharedPrintPreviewLauncher` and centred on the owning window's `AppWindow`. The window is a shell: a `ScrollViewer` holding one page image, a navigation and zoom strip, the printer and option controls, the optional table controls, the job summary, and the result strip. No drawing happens in XAML, so there is one layout in the codebase rather than a preview layout beside a print layout.

The optional table controls are `ViewModel_Shared_PrintTableOptions`, composed into `ViewModel_Shared_PrintPreview` and bound in the window, so the preview view model owns the one instance a surface is looking at. They are shown only when the print type is table-shaped and the document it is sending holds at least one table block, and that pair of conditions is the only rule that decides them: the visible columns in order with their visibility ticks and `Move up` and `Move down`, the sort choice, the corrections column and `Export to Excel`. On a label print type they are absent, and on a table print type whose document is a chart and a few summary lines they are absent too, because there is nothing for them to shape (FR-026, FR-027, FR-028, FR-030, FR-031, SC-004).

Everything the window shows comes from `Model_PrintDocument`, which is either label-shaped or table-shaped, decided by the print type's catalogue entry and never by inspecting the content:

- **Label-shaped.** The surface supplies `Model_LabelLayout` pages already built by its template (`Label_ReceivingTemplate.Create` and the new templates beside it). The launcher renders them with the same `System.Drawing.Printing.PrintDocument` the job uses, under a `PreviewPrintController`, so the pages the operator pages through are the pages `PrintPage` produced, at the printer's own resolution and printable area.
- **Table-shaped.** The surface supplies an ordered body of `Model_PrintBlock` in `Model_PrintDocument`: text lines, images and, where the surface has one, a table of columns, rows and a footer. `Helper_SharedPrintTablePageRenderer` flows that body into pages using `Model_PrintOptions`, which carries the visible columns in order, the sorted rows, the corrections column and the page range. A table splits between rows; a line or an image never splits, and a block can start its own page. `Service_SharedPrintExcelExporter` writes the same columns and rows with `ClosedXML`. Blocks are there because three of the nine table-shaped surfaces are more than a table: the receiving analytics report is a chart image with four summary lines and no table at all, the dunnage book is a cover, a contents page and card sections, and the end-of-day report puts stored photos on its pages. All three express themselves in the same body, so none needs a second renderer or a second preview.

**Parity (FR-078) is structural once T002 proves the combination.** Preview and print share one document, one `PrintDocument`, one `ApplySheet`/printable-area calculation and one set of page options. The preview runs the job's own controller pipeline with `PreviewPrintController`, which builds a metafile per page instead of spooling; `Print` re-runs the identical document with `StandardPrintController`. Because both paths ask the printer for the same paper, margins and orientation, a clipping, scale or orientation difference between screen and paper is not reachable by construction. The preview rasterises each metafile for display only; that raster is never the source of a printed page.

Navigation shows the current page and total (FR-004), zoom includes fit-to-window (FR-005), orientation and colour are saved defaults that open already chosen (FR-007, FR-008), and the page range offers all pages, current page and a custom range that is refused when its last page is before its first or beyond the count (FR-009). Closing without printing sends nothing (FR-012) because nothing is spooled until `Print` is pressed. The window carries the document title and is resizable (FR-015). `Print setup` is a separate action that calls the existing `Helper_PrintDialog` for one job; the ordinary `Print` path never reaches it (FR-013).

**Grayscale decision.** Colour or grayscale is applied to the job through the printer settings rather than by re-colouring the drawing, so the label's own brush colours are never altered and the receiving tag cannot drift. The preview desaturates its display raster to match. The choice is therefore applied to the job and to nothing else; driver compliance is not assumed, and the physical acceptance checklist records per printer whether its driver honours the flag (T122, FR-075). This is recorded in `research.md` with the alternative that was rejected.

## 2. The direct-print path (P-01, P-17, P-18)

`Service_LabelPrinting.PrintReceivingLabelsAsync` is the defect the review names: it builds a throwaway `Model_PrintSetup` from a printer name, calls `document.Print()` on the caller's thread, and reports success itself. It becomes the same path the preview uses, minus the window:

1. resolve the print type from `LabelCatalog` for the label being printed;
2. read the complete saved setup with `IService_SharedPrintSettings.GetAsync(printTypeKey)` — printer, paper, tray, orientation, copies and the DEVMODE block, not a name alone;
3. run `Service_SharedPrintJobValidator` (FR-064, FR-065) and `IService_SharedPrinterCapabilities.Resolve` (FR-062, FR-063) and refuse the job if either fails, naming the failing setting;
4. build the document, then `await Task.Run(() => document.Print(), cancellationToken)` with `StandardPrintController`, so preparation and spooling leave the UI thread and closing the surface cancels them (FR-069);
5. return `Model_PrintJobResult` carrying the job identifier, print type, label key and template revision, printer, copies, page count, operator and outcome (FR-056, FR-073);
6. record the effective setup against the print type so the next job opens on it (FR-039), and keep the retained job data for `Print again` (FR-057).

Cancellation is a parameter on the service. `PrintDocument` has no token, so the token is tested in `QueryPageSettings` and `PrintPage` and the print is abandoned between pages; a cancelled job reports `Cancelled`, never `Sent`. UI updates are marshalled with `DispatcherQueue`; no WinUI control, dialog or window is created on the worker thread.

One active job per surface (FR-070) is a single `IsPrintActive` flag on the surfaces' view models, set before preparation and cleared when the result is known. While it is set the print action is disabled and the surface's strip shows that a job is active, so the disabled state always has a visible reason; Ctrl+P and the button both test the same flag, which is one observable behaviour rather than two. An uncertain submission is never retried automatically (FR-071): the result is `Failed` with a reason, and the strip offers an explicit `Print again`.

`Print again` repeats the retained job — the same label data and the setup that was used — and never reads the shared queue (FR-058); single-label replacement is a second choice beside it on the same strip and prints exactly one page (FR-057).

## 3. The print-type and label catalogue (P-07, P-21)

`PrintTypeCatalog` is the one definition every surface, settings screen and test reads (FR-033). Each entry is a `Model_PrintTypeDefinition`: stable key, display name exactly as pinned, label-shaped or table-shaped, default paper, default orientation, whether it uses a tray, and whether colour is offered. The three required entries are `normal labels` (label-shaped, tray, landscape on the label stock), `mini labels` (label-shaped, the Zebra type, `UsesTray` false so a saved tray is ignored — FR-035) and `normal print paper` (table-shaped, Letter, portrait, tray).

`LabelCatalog` carries the per-label lifecycle FR-076 asks for: label key, the label's display name, the print type it prints as, template revision, whether a native layout is ready, whether the LABELVIEW fallback is still offered, and the name of the verification fixture that proves it. A label is retired from LABELVIEW per label, after its data, visual and physical checks and its owner's sign-off (FR-077); the fallback stays in the print control's menu, named, until then (FR-054). The seven catalogue fields are also what makes the menu honest: a surface asks the catalogue, never a hard-coded list.

Settings keys are derived from the catalogue, not written twice: category `Printing`, key `{printTypeKey}.PrintSetup`, where the key is `normal-labels`, `mini-labels`, `normal-print-paper`. The display names are the pinned strings; the keys are the stable identifiers.

## 4. Settings (P-04, P-05)

`IService_SharedPrintSettings` is the one store contract, keyed by print type and operator (FR-036). Reads are total: an unreadable or missing value returns defaults and never blocks printing (FR-045). Writes go through `IService_SettingsCoreFacade.SetSettingAsync`, which already reaches the database through `SetSettingCommand` and `sp_SettingsCore_User_Upsert`; **no new stored procedure is needed and none is proposed** (FR-046). `sp_SettingsCore_User_GetByCategory` serves the category read. The three print-type keys are added to `settings.manifest.json` under a new `Printing` category so `InitializeDefaultsAsync` seeds them and the settings hub can display them.

`Model_PrintSetup` gains `SavedAt` (UTC, ISO 8601) because the mirror merge has nothing to compare without it. `Helper_SharedPrintSetupMirror` writes `print-setups.local.json` under the application's local data folder, one entry per `{operatorId}|{printTypeKey}`, in the style of the existing `Helper_LocalAppConfigFile`. On read the newer `SavedAt` wins and the winner is written back to both stores (FR-038); the mirror is a cache, never a second source, and the settings core stays the truth (FR-037). A repair made while the core is unreachable lands in the mirror and is written back when the core returns.

Migration (FR-044) runs once per operator, guarded by a `Printing.Migration.Completed` key. That key is a fourth row in the same `Printing` category of `settings.manifest.json`, seeded by `InitializeDefaultsAsync` and written through the same facade (T026), so the guard is created by a task rather than assumed. It reads the existing `LabelPrinting` category rows (`{LabelKey}.PrintSetup`), maps each label to its print type through `LabelCatalog`, and writes the setup to that type unless the target already holds a more recent value, in which case the older one is logged as superseded. It deletes nothing: the old rows are left in place as the recorded evidence, and their removal is not part of this change.

`Model_LabelOverlayPrintSettings` carries a remark that says the values live in a local file while the code stores them as per-user settings rows (FR-079). The correction is recorded where the reader will actually land after the removal: the change log entry for Receiving, the `Service_SharedPrintSettings` remark, and `Model_PrintSetup`'s own remark, which will no longer describe a "label, card sheet or overlay".

The in-preview controls save what the operator used as that print type's setup (FR-043), and the setup saved from the preview applies to the next job of that type without the operator entering it again (FR-039). The `Printing` settings page (FR-041) lists one row per catalogue entry with its saved device setup, its page and orientation defaults, `Test print` (FR-042) and its own save, which writes through the same store. Both read the same catalogue and the same service, so a value saved in either place is the value the other shows.

## 5. Shared printer capabilities and health checks (P-13, P-14)

`IService_SharedPrinterCapabilities` owns what five pieces of code currently do separately:

- installed printers and the machine default (`PrinterSettings.InstalledPrinters`);
- validity of a saved printer (`PrinterSettings.IsValid`);
- the paper sizes and paper sources a printer offers;
- the resolution of a saved selection against those options;
- the application of one setup to one job, whole or not at all.

The DEVMODE interop is not rewritten: `Helper_PrinterDevMode.TryApply` and `ReadDevMode` are reused, and the duplicate copy under `Module_Receiving` leaves with the overlay. A setup is applied to the job's `PrinterSettings` and `DefaultPageSettings`, which is what the current code already does, so the printer's own saved defaults are never written (FR-040).

Health checking (FR-062, FR-063) runs before the setup is applied: the printer must still exist and the saved settings block must apply to it. When either fails, the saved values are kept as a recoverable backup, the failing setting is named, and the operator chooses `Reconfigure` or `Use printer defaults`. A partially applied setup is never used and no other printer is ever chosen on the operator's behalf. `Reconfigure` opens the same `Print setup` path for one job and saves the result; `Use printer defaults` clears the printer-specific fields and leaves the print type's own defaults intact.

One behaviour the current code hides and the new service must not: `ApplySheet` skips paper selection entirely when a DEVMODE block exists, so a stale paper name can survive inside a saved setup. The resolver therefore checks the saved paper and tray against the printer's offered media every time, and reports a mismatch as a failed check rather than letting the DEVMODE win silently.

## 6. Validation, summary, status and tracing (P-15, P-19)

`Service_SharedPrintJobValidator` runs per print type before the job is sent, and before the window opens wherever the document alone decides the answer (FR-064, FR-065): required data, barcode values that cannot be encoded, paper and tray support from the capabilities service, orientation support, the copies cap of 50, and whether the rendered content fits the printable area. A failing check refuses the job with the specific reason and nothing is sent; optional label fields stay optional. A job with no pages is refused before the window opens (FR-018). The rules are one table, one entry per print type, held as data in `PrintValidationRules` and applied by the validator, so no surface carries its own copy (FR-064):

| Print type | Required fields | Barcode rules | Paper, tray, orientation, copies | Optional, so never refused |
|---|---|---|---|---|
| `normal labels` | At least one tag; every tag's `PartId` non-empty, because the tag would otherwise print a blank Standard ID line | `Material Barcode` encodes `PartId` and `Barcode2` encodes the quantity value, both as Code 128 subset B through `Helper_Code128`. A value that is empty, or that holds a character outside printable ASCII, refuses the job naming the element and the tag | Label stock, landscape, a tray is required; each page must fit the printer's printable area; copies 1 to 50 | Description, vendor, PO number, heat or lot number, scrap type, the lot mark (`LotMarkGlyph` empty means no mark), the user-set variable, package details |
| `mini labels` | At least one tag; every tag's `PartId` non-empty | The barcode element the mini layout declares, encoded the same way; a layout with no barcode element has no barcode rule | The Zebra's own stock, portrait; no tray, so a saved tray is ignored rather than checked; each page must fit; copies 1 to 50 | As `normal labels` |
| `normal print paper` | At least one block, at least one row in every table block, and a document title | None. A table document carries no barcode, so no barcode refusal can arise on this type | Letter, portrait by default with the orientation choice available; a tray is required; every page must fit the printable area; copies 1 to 50 | Column visibility, sort and corrections, which change the pages rather than refuse the job |

The job summary (FR-066) is `Model_PrintJobSummary` rendered as one compact line — count, printer, paper, orientation, copies — shown in the preview before `Print` and in `Test print`'s result.

One result strip serves every surface (FR-059): success reads `Sent 12 labels to Receiving Printer` with `Print again` and `Details`; cancellation reads as cancelled and sent nothing; failure names the printer or setting and offers another attempt. Wording claims only what the application knows (FR-072): `Print()` returning means the spooler accepted the job, so the strip says sent, never printed, until completion evidence exists, which this change does not obtain.

Every job carries an identifier (FR-073): `Model_PrintJobResult.JobId`, one per submitted job, present in the structured log entry alongside print type, label key, template revision, printer, copies, page count, operator and outcome. The log goes through the existing `IService_LoggingUtility`; if it exposes only message strings, one overload taking structured properties is added there rather than a second logger being introduced.

## 7. Surface migration (P-02, P-12, P-16)

Every surface in FR-002 exposes one print control: a `SplitButton` whose primary action is the ordinary print and whose menu offers `Preview`, the mini label where the surface has one, and the LABELVIEW fallback where a label has none yet. The existing action labels `Print Label`, `Print Mini Label` and `Print Master Label` keep their wording (FR-055). No modifier key reaches anything (FR-016), and Ctrl+P runs the same control on the receiving finish page and the reprint pages, listed in settings and explained in the printing help topic (FR-060).

| # | Surface | Today | Path after the change |
|---|---|---|---|
| 1 | Receiving label | finish page preview behind Shift-click | `ViewModel_Receiving_Workflow` → label layout → preview |
| 2 | Receiving mini label | LABELVIEW file | `Label_ReceivingMiniTemplate` → preview, `mini labels` type |
| 3 | Master label | LABELVIEW after save | `Label_MasterTemplate` → preview, save-then-send order kept (FR-053) |
| 4 | Dunnage label | `ViewModel_Dunnage_WorkFlowViewModel.OpenLabelAsync` | `Label_DunnageTemplate` → preview |
| 5 | Mini dunnage label | LABELVIEW file | `Label_DunnageMiniTemplate` → preview, `mini labels` type |
| 6 | Volvo label | `ViewModel_Volvo_ShipmentEntry.OpenLabelAsync` | `Label_VolvoTemplate` → preview |
| 7 | Receiving reprint | `ViewModel_Reprint_Receiving` native path behind Shift | one control, `Selected reprint batch` scope |
| 8 | Dunnage reprint | `ViewModel_Reprint_ModuleBase` LABELVIEW path | native layout → preview |
| 9 | Volvo reprint | `ViewModel_Reprint_ModuleBase` LABELVIEW path | native layout → preview |
| 10 | Lot marking | `View_Tool_LotMarking.xaml.cs` HTML to browser | table document → preview, `normal print paper` |
| 11 | Material availability board | `View_Tool_MaterialAvailabilityBoard.xaml.cs` HTML to browser | table document → preview |
| 12 | Incoming-details dialog | prints through the board | table document → preview |
| 13 | Work-order-details dialog | prints through the board | table document → preview |
| 14 | Dunnage book preview | `Dialog_DunnageBookPreview`: HTML in an embedded WebView, then HTML to browser | report document (cover, contents, card sections) → preview, embedded preview removed |
| 15 | Edit-mode batch report | `ViewModel_Receiving_BatchReport`: HTML in an embedded WebView, then HTML to browser | table document → preview, embedded preview removed |
| 16 | End-of-day report | `View_Reporting_Main` own preview page and PDF | shared document → preview, saved PDF kept (FR-051) |
| 17 | Delivery schedule tool print | `View_Tool_DeliverySchedule` hand-builds a thirteen-column HTML table, then opens it in the browser | table document → preview, `normal print paper` |
| 18 | Receiving analytics tool print | `View_Tool_ReceivingAnalytics` builds a chart image and four summary lines in HTML, then opens it in the browser | report document → preview, `normal print paper`; the chart and its lines are kept |

Scope is named and counted wherever a print action can reach more than one record (FR-067): `This receipt` on the finish page, `Selected reprint batch` on the reprint pages, `Shared receiving queue` on the queue panel, each with its count beside it. No action includes rows outside its name, and printing never clears or marks queue rows (FR-068). The queue panel shows the three counts as separate numbers rather than one ambiguous total, which settles open decision 3.

All six surfaces that today show a page outside the application are now in FR-002: lot marking, the material availability board, the dunnage book preview, the edit-mode batch report, the delivery schedule tool and the receiving analytics tool. Five of them build that page through `Helper_PrintDocumentHtml`; the material availability board writes its own temporary file and starts a process itself. All six are converted, so the browser hand-off ends everywhere and no surface is left writing a temporary `.html` file (FR-017). Two of those surfaces also show their own HTML in an embedded `WebView2` (`Dialog_Receiving_BatchReport`, `Dialog_DunnageBookPreview`); that embedded preview goes with the print action, because a surface showing an HTML approximation beside the paginated window is the parity defect FR-003 and FR-014 exist to remove. With the last caller gone, `Helper_PrintDocumentHtml` and `Helper_HtmlReportExport` have no purpose and leave in the polish phase; `Model_FormattedReportDocument` stays, because the reporting service and the Volvo email preview still use it.

Work that today lives in `.xaml.cs` (HTML build and `Process.Start` in the material availability board, lot marking and the dunnage book dialog) moves behind the view model's print command, because the constitution forbids business logic in code-behind and because a second window cannot be opened from a static view helper.

## 8. Overlay removal (P-04, spec FR-047 … FR-050, FR-079)

Every item below is deleted, and nothing replaces it: the receiving tag draws its lot mark from the load's own shape and colour code through `Helper_ReceivingLabelContent` and `Label_ReceivingTemplate`, which is the check FR-048 requires and it is recorded with the change.

- **Surfaces**: `View_Receiving_LabelOverlayWindow`, `View_Receiving_LabelOverlayDialog`, `View_Receiving_LabelOverlayAdvancedWindow`, `View_Receiving_LabelOverlayAdvancedDialog`, `ViewModel_Receiving_LabelOverlay`.
- **Services and helpers**: `Service_ReceivingLabelOverlay`, `Service_ReceivingLabelOverlaySettings`, `Helper_LabelOverlayPrinter`, `Helper_LabelOverlayPrintPreview`, `Helper_LabelOverlayPrintDialog`, and the duplicated `Module_Receiving/Helpers/Helper_PrinterDevMode`.
- **Models and contracts**: `Model_LabelOverlayPrintSettings` (with its misleading storage remark, FR-079), `Model_LabelOverlayCard`, `Model_LabelOverlayListFilter`, `Model_LabelOverlayPaperOption`, `Model_LabelOverlayPaperSourceOption`, `Model_LabelOverlayPrintProgress`, `Model_ReceivingLabelOverlayItem`, `Enum_LabelOverlayPrintFormat`, `IService_ReceivingLabelOverlay`, `IService_ReceivingLabelOverlaySettings`.
- **Wiring**: the dependency-injection registrations in `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`; the shell action-bar slot and its `Overlay` mode in `ViewModel_Shared_ShellActionBar` and `MainWindow.xaml`; the commands that set it in `ViewModel_Receiving_Workflow` (the two command factories at 1301–1420 and 1473–1477) and their handlers in `View_Receiving_Workflow.xaml.cs` (49, 97, 395–439); the review page's overlay button and its handler (`View_Receiving_Review.xaml:595`, `View_Receiving_Review.xaml.cs:32–55`, `ViewModel_Receiving_Review.cs:347–500`); and the hidden assignment Dunnage makes to the same slot (`ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs:561`). Receiving offers the action and Dunnage assigns it hidden; both go with the feature.
- **Settings**: the five keys under `Receiving.LabelOverlay.*`, `ReceivingSettingsKeys.LabelOverlay`, and `Receiving.UiText.Shell.Overlay` with its manifest entry and its literal default in `ReceivingSettingsDefaults.cs:27`. There are no overlay buttons in `Module_Settings.Receiving`; the manifest keys and the defaults entry are the real hooks and they leave.
- **Tests**: the overlay helper, model and view-model tests, and the reprint test that asserts the Shift-click caption.
- **Not touched**: any MySQL table, column or stored procedure. The settings rows the overlay wrote stay until the owner approves their removal as a separate follow-up, which is recorded in the plan and in the change log (FR-049). The cut-out card sheet is retired, not moved (FR-050).

The removal lands after the native receiving and mini labels are proven, so the workspace is never left without a way to print a tag.

## 9. Regression pack (P-20)

`MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/` gains, per label, a fixed sample payload prefixed `TEST-`, a fixture that asserts page size, orientation, element bounds and barcode output against the template, and a stored reference rendering compared pixel for pixel (FR-074). The receiving tag's reference rendering is produced from the renderer *before* the change, so FR-021 and SC-003 are testable rather than remembered. `Helper_LabelPageRenderer` and the new table renderer are covered directly, including the printable-area fit, because that is where a clipping regression would hide.

The physical side is a checklist per printer, driver and media combination (FR-075): correct tray, no clipped edges, readable text, a scannable barcode, the right copy count, and cut lines where a label has them. It cannot be automated and it gates `P-21`; the list of combinations is open decision 5 and comes from the owner. The checklist lives beside the fixtures so a label's sign-off and its tests sit together.

## 10. Dependencies

- **`ClosedXML`** — the one approved package, added to `MTM_Receiving_Application.csproj`. Latest stable at plan time is `0.105.1`; pin whatever version the restore resolves and record it, verifying its target frameworks against `net10.0-windows10.0.22621.0` at add time.
- **`QuestPDF` `2025.7.1`** — unchanged and not removed. `Service_ReportingPdf` keeps producing the saved end-of-day PDF until that output can be generated from the shared document.
- **Windows App SDK `2.7.0`, .NET 10** — unchanged. WebView2 ships with the SDK and is not used for preview or printing; the printing stack stays `System.Drawing.Printing`.
- **No new stored procedure and no schema change.** Settings writes reuse `sp_SettingsCore_User_Upsert` through the existing facade.
- **No second print framework.** `Microsoft.UI.Xaml.Printing.PrintDocument` with `PrintManager` is deliberately rejected; the reasons are in `research.md`.

## Call paths

```calls label print through the preview
  PreviewReceivingLabelsAsync() @ Module_LabelPrinting/Services/Service_LabelPrinting.cs:48
~   GetAsync() @ Module_LabelPrinting/Services/Service_LabelPrintSettings.cs:43
+   GetAsync() **new** @ Module_Shared/Services/Service_SharedPrintSettings.cs
+   Resolve() **new** @ Module_Shared/Services/Service_SharedPrinterCapabilities.cs
+   Validate() **new** @ Module_Shared/Services/Service_SharedPrintJobValidator.cs
~   CreateDocument() @ Module_LabelPrinting/Services/Service_LabelPrinting.cs:246
+   ShowAsync() **new** @ Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs
+   RepeatLastJobAsync() **new** @ Module_Shared/ViewModels/ViewModel_Shared_PrintPreview.cs
~   RememberChoiceAsync() @ Module_LabelPrinting/Services/Service_LabelPrinting.cs:216
-   Show() @ Module_Shared/Helpers/Helper_PrintPreview.cs:27
```
note: the WinForms helper goes with the window it belongs to; `Helper_PrintDialog` stays, reachable only from the `Print setup` exception path (FR-013). The launcher owns the window, the page images and the press-to-print.

```calls table print replaces the browser hand-off on every HTML surface
  OpenPrintDocumentAsync() @ Module_ShipRec_Tools/Views/View_Tool_MaterialAvailabilityBoard.xaml.cs:259
~   OpenExportDocumentAsync() @ Module_ShipRec_Tools/Views/View_Tool_DeliverySchedule.xaml.cs:62
~   OpenExportDocumentAsync() @ Module_ShipRec_Tools/Views/View_Tool_ReceivingAnalytics.xaml.cs:84
+   BuildPrintDocument() **new, no line pin** @ Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoard.cs
~   BuildExportDocument() @ Module_ShipRec_Tools/ViewModels/ViewModel_Tool_DeliverySchedule.cs:243
+   ShowAsync() **new** @ Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs
+     ExportAsync() **new** @ Module_Shared/Services/Service_SharedPrintExcelExporter.cs
-   BuildPage() @ Module_Core/Helpers/Helper_PrintDocumentHtml.cs:20
```
note: the helper and `Helper_HtmlReportExport` leave with their last caller, so no surface can quietly reopen the browser hand-off.

```calls direct print uses the whole saved setup
  PrintReceivingLabelsAsync() @ Module_LabelPrinting/Services/Service_LabelPrinting.cs:119
~   document.Print() @ Module_LabelPrinting/Services/Service_LabelPrinting.cs:146
+   Resolve() **new** @ Module_Shared/Services/Service_SharedPrinterCapabilities.cs
+   ApplyToJob() **new** @ Module_Shared/Services/Service_SharedPrinterCapabilities.cs
+   RecordJobAsync() **new** @ Module_Shared/Services/Service_SharedPrintSettings.cs
```
note: the spooling moves inside `Task.Run` and the token is tested between pages, so the caller's thread no longer waits on the spooler.

## Code pins

```csharp Module_LabelPrinting/Services/Service_LabelPrinting.cs:145-146
            using var document = CreateDocument(layouts, setup);
            document.Print();
```
pin 146: called before the task completes, so the caller's thread carries the spooler; this line is what FR-069 changes.

```csharp Module_Shared/Helpers/Helper_PrintPreview.cs:72-84
        printButton.Click += (_, _) =>
        {
            var chosen = Helper_PrintDialog.Show(form.Handle, setup);

            if (chosen is null)
            {
                return;
            }

            try
            {
                ApplyChoice(document, chosen);
                document.Print();
```
pin 74: the preview's only print action opens the printer's own dialog, which is the second dialog FR-010 removes; note the pages were already built from the pre-choice setup, which is the parity gap FR-078 forbids.

```csharp Module_ShipRec_Tools/ViewModels/ViewModel_Tool_ReceivingAnalytics.cs:481-486
        return new Model_FormattedReportDocument
        {
            DocumentTitle = "Receiving Analytics",
            HtmlFragment = html.ToString(),
            PageCss = "@page { margin: 0.4in; } body { font-family: Segoe UI, sans-serif; }",
        };
```
pin 483: the printed content is an HTML fragment, so nothing on this path can be paginated, measured against the printable area, or previewed in the application; the same four lines and the chart become blocks in `Model_PrintDocument`.

## States

```states print job
Idle: The surface has no job. (start) shows preview
Preparing: Pages are rendered, checks and the profile resolution run.
Refused: A pre-print check or the profile health check failed; nothing was sent. (final)
Ready: The preview is open and the job can be sent. shows preview
Sending: The spooler has been handed exactly one job.
Sent: The strip reports sent to the printer with the job identifier. shows preview
Cancelled: The operator closed the preview or cancelled preparation. (final)
Idle -> Preparing: print control activated
Preparing -> Ready: pages and checks pass
Preparing -> Refused: a check or the profile fails
Ready -> Preparing: a column, sort, range or orientation change moves the page count
Ready -> Sending: Print
Ready -> Cancelled: close
Sending -> Sent: the spooler accepts the job
Sending -> Refused: the spooler refuses or the outcome is uncertain
Sent -> Preparing: Print again
grid:
Idle | Preparing | Ready | Sending
Sent | Refused | Cancelled | .
```
note: `Print again` re-enters through `Preparing`, so a repeat can never bypass validation or the profile check.

## Screens

```screen preview Print preview
title: Print preview
text: Document title
button: Print (new) (1)
button: Print setup (new) (2)
button: Export to Excel (new) (3)
field: Printer list (new)
field: Orientation portrait or landscape (new)
field: Colour colour or grayscale (new)
field: Zoom fit to window (new)
field: Page range all, current or custom (new)
field: Sort column and corrections column (new) (5)
text: Job summary (new) (4)
list: Columns with their visibility ticks and move actions (new) (5)
text: Result strip (new)
```
1: **Disabled while a job is active.** Sends to the chosen printer with no application or printer dialog.
2: **The exception path only.** Opens the printer's own setup for this one job and offers the result back as the saved setup.
3: **Table types only.** Absent on label print types, and absent on a report whose document holds no table, with the column list, sort and corrections.
4: **One line.** Count, printer, paper, orientation and copies, shown before Print.
5: **Table types only, and only when the document holds a table block.** The column list carries the visibility ticks and `Move up`/`Move down`, beside it the sort choice and the corrections column; the last visible column cannot be hidden, and none of the three appears on a label type or on a table type whose document has no table.

```screen printing Printing
title: Printing
row:
  text: One row per print type from the catalogue (new)
  field: Saved device setup (new)
  field: Page and orientation defaults (new)
  button: Test print (new) (1)
```
1: **Outcome reported in place.** `Test print` produces one page and states the result on the page without leaving it.

## Constitution Check

| Principle | Assessment |
|---|---|
| I. MVVM and View Purity | PASS. One window and one view model, `x:Bind` only. The surface work moves the print logic that sits in `.xaml.cs` today (material availability board, lot marking, dunnage book dialog) into view models and services, so this change reduces existing violations rather than adding one. |
| II. Data Access Integrity | PASS. No MySQL write is added outside the stored-procedure path: settings reuse `sp_SettingsCore_User_Upsert` through `SetSettingCommand`. Infor Visual is untouched. The local JSON mirror is a cache, not a data store of record, and carries no database write. |
| III. CQRS + Mediator First | JUSTIFIED DEVIATION, WAIVED UNTIL 2027-06-30. Settings persistence already runs through `GetSettingQuery`/`SetSettingCommand`. The print services themselves are services rather than command handlers, matching the print stack that exists today (`IService_LabelPrinting`, `IService_LabelPrintSettings`); a preview window that holds state while a person pages through a document does not fit a command/response shape. The deviation covers the four contracts the view models consume directly: `IService_SharedPrintSettings`, `IService_SharedPrinterCapabilities`, `IService_SharedPrintJobValidator` and `IService_SharedPrintExcelExporter`. Owner, expiry and the refused alternative are tracked below. |
| IV. Dependency Injection and Modular Boundaries | PASS. Registrations go in `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`; services are singleton, `ViewModel_Shared_PrintPreview` is transient per window; geometry stays in `Module_LabelPrinting`, and `Module_Core` gains nothing module-specific. |
| V. Validation, Errors, and Structured Logging | PASS. `Service_SharedPrintJobValidator` carries the rules, failures return typed results and never throw to the UI, and every job writes one structured log entry keyed by the job identifier. |
| VI. Security and Session Discipline | PASS. Print setups are per user; the operator comes from the session; no secret or connection string is involved; nothing changes Infor Visual access. |
| VII. Library-First Reuse | PASS. `ClosedXML` is approved for the export and no second spreadsheet library is introduced; `Helper_PrinterDevMode`, `Helper_LabelPageRenderer` and `Helper_PrintDialog` are reused instead of rewritten. |

### Complexity Tracking

| Violation | Why needed | Simpler alternative rejected | Owner | Expiry |
|---|---|---|---|---|
| Print and printer-capability services are plain services, not MediatR handlers (Principle III): `IService_SharedPrintSettings`, `IService_SharedPrinterCapabilities`, `IService_SharedPrintJobValidator`, `IService_SharedPrintExcelExporter` | The preview window keeps state across many operator actions and the print job is a long, cancellable operation with progress; a handler per action would put the window's state in the request pipeline. Settings writes keep going through the mediator. | Wrapping every print action in a command was rejected: it adds a second state machine beside the view model and still leaves `PrintDocument` outside the handler, so the pipeline cannot own the job. | The repository maintainer (`JDKoll1982`), who signs the waiver off | 2027-06-30, or earlier if the print stack is moved onto handlers; re-checked at the next constitution audit |
