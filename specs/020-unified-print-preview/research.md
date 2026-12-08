# Research: Unified Print Preview

Planning date 2026-12-08. Every source below was requested on that date; the status column records what the response was, so a later reader knows which links were checked and which were not. Appendix A of `Print_Unification_Expanded_Recommendations.docx` supplied the reading list; its hyperlink targets are quoted from the document's own relationship table rather than guessed.

## Verified repository state

Read from `MTM_Receiving_Application.csproj` on this branch:

- `TargetFramework` is `net10.0-windows10.0.22621.0`.
- `Microsoft.WindowsAppSDK` is `2.7.0`; `Microsoft.WindowsAppSDK.ML` and `Microsoft.Windows.AI.MachineLearning` are pinned beside it; `WindowsAppSDKSelfContained` is `true`.
- `QuestPDF` is `2025.7.1`.
- **`ClosedXML` is not referenced.** No spreadsheet package is present, so FR-032's library is an addition, not an upgrade.
- Also present and relevant: `CommunityToolkit.Mvvm 8.4.2`, `Serilog 4.4.0` with `Serilog.Sinks.File`, `MySql.Data 9.7.0`, `Microsoft.Data.SqlClient 7.1.2`.

Read from the print stack on this branch:

- `Module_LabelPrinting/Services/Service_LabelPrinting.cs` — `PreviewReceivingLabelsAsync` (line 48), `PrintReceivingLabelsAsync` (line 119), `document.Print()` (line 146), `Validate` (line 199), `RememberChoiceAsync` (line 216), `CreateDocument` (line 246), `ResolvePrintableArea` (line 298), `ApplySheet` (line 328), `ResolvePrinterName` (line 370).
- `Module_Shared/Helpers/Helper_PrintPreview.cs` — a WinForms `Form` hosting a `PrintPreviewControl` (line 39) whose only print action opens `Helper_PrintDialog.Show` (line 74).
- `Module_Shared/Helpers/Helper_PrinterDevMode.cs` — the DEVMODE interop that already exists and is reused.
- `Module_LabelPrinting/Services/Service_LabelPrintSettings.cs` — category `LabelPrinting` (line 19), `GetAsync` (line 43), `SaveAsync` (line 67), `KeyFor` (line 115).
- `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs` — the Shift-click hint text (lines 800–801) and `PrintQueuedLabelsNativelyAsync` (line 819).
- `Module_Settings.Core/Services/Service_SettingsCoreFacade.cs` — `GetSettingAsync` (line 33) and `SetSettingAsync` (line 42) both send through the mediator, so settings persistence already honours the CQRS rule.
- `Module_Settings.Core/Data/Dao_SettingsCoreUser.cs` — the write procedure is `sp_SettingsCore_User_Upsert` (line 102) and the category read is `sp_SettingsCore_User_GetByCategory` (line 65). No new procedure is needed for the settings work.

## Sources: verified status

| Source | URL | Applies to | Status on 2026-12-08 |
|---|---|---|---|
| Printing sample (code samples page) | `https://learn.microsoft.com/en-us/samples/microsoft/windowsappsdk-samples/printing/` | WinUI 3 desktop with Windows App SDK | **Verified 200.** Page `updated_at` 2026-10-13T22:04Z. Appendix A said October 12; that is the same edit seen a day apart in UTC, so the date is not a discrepancy in the source, only in the citation. |
| Printing sample source | `https://github.com/microsoft/WindowsAppSDK-Samples/tree/main/Samples/Printing` | WinUI 3 desktop | **Verified 200.** The C# project lives in `Samples/Printing/cs-winui`; `PrintingSample.csproj` targets `net8.0-windows10.0.19041.0` and takes its Windows App SDK version centrally. **Version mismatch with this repository** (net10.0-windows10.0.22621.0, SDK 2.7.0): read it for lifecycle and registration, not for package versions. |
| Print from your app | `https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/print-from-your-app` | Windows App SDK, `Windows.Graphics.Printing` and `Microsoft.UI.Xaml.Printing` | **Verified 200.** Page `updated_at` 2026-11-17T16:49Z. Confirms the model: register a `PrintManager` per active window, unregister on exit, and it points at the sample's `PrintHelper` for the window-handle association. |
| `System.Drawing.Printing.PrintDocument` | `https://learn.microsoft.com/en-us/dotnet/api/system.drawing.printing.printdocument` | .NET 10 (`windowsdesktop-10.0` view) | **Verified 200**, `view=windowsdesktop-10.0` also verified 200. The bare URL redirects to the Windows Desktop 11.0 view; append `?view=windowsdesktop-10.0` when citing for this project. |
| `PrintDocument.PrintPage` | `https://learn.microsoft.com/en-us/dotnet/api/system.drawing.printing.printdocument.printpage` | .NET 10 | **Verified 200** (redirects to the desktop 11.0 view; same substitution applies). |
| `PrintDocument.Print()` | `https://learn.microsoft.com/en-us/dotnet/api/system.drawing.printing.printdocument.print` | .NET 10 | **Verified 200** (same view substitution). |
| `PrinterSettings` | `https://learn.microsoft.com/en-us/dotnet/api/system.drawing.printing.printersettings` | .NET 10 | **Verified 200** (same view substitution). |
| `PrinterSettings.IsValid` | `https://learn.microsoft.com/en-us/dotnet/api/system.drawing.printing.printersettings.isvalid` | .NET 10 | **Verified 200** (same view substitution). This is the API behind the printer-health check. |
| `DocumentProperties` | `https://learn.microsoft.com/en-us/windows/win32/printdocs/documentproperties` | Win32 printing, all supported Windows versions | **Verified 200.** |
| `DEVMODE` structure | `https://learn.microsoft.com/en-us/windows/win32/printdocs/devmode` | Win32 printing | **MOVED: 404.** Replacements verified 200: `https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-devmodew` and `https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-devmodea`. Cite `ns-wingdi-devmodew`; the project's interop uses the wide character structure. |
| Keep the UI thread responsive | `https://learn.microsoft.com/en-us/windows/apps/develop/performance/keep-ui-thread-responsive` | WinUI 3, Windows App SDK | **Verified 200.** |
| `CancellationToken` | `https://learn.microsoft.com/en-us/dotnet/api/system.threading.cancellationtoken` | .NET 10 | **Verified 200**, `view=net-10.0` also verified 200. |
| Buttons and SplitButton | `https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/buttons` | WinUI 3 | **Verified 200.** Source for the one-control decision. |
| Keyboard accelerators | `https://learn.microsoft.com/en-us/windows/apps/develop/input/keyboard-accelerators` | WinUI 3 | **Verified 200.** Source for Ctrl+P. |
| InfoBar | `https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/infobar` | WinUI 3 | **Verified 200.** Source for the one result strip. |
| XAML theme resources | `https://learn.microsoft.com/en-us/windows/apps/develop/platform/xaml/xaml-theme-resources` | WinUI 3 | **Verified 200.** |
| Options pattern | `https://learn.microsoft.com/en-us/dotnet/core/extensions/options` | .NET 10 | **Verified 200.** Background only: the repository's settings core is the authority and is not replaced. |
| Dependency injection | `https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection` | .NET 10 | **Verified 200, redirects to** `.../dependency-injection/overview`. Cite the `/overview` URL. |
| Channels | `https://learn.microsoft.com/en-us/dotnet/core/extensions/channels` | .NET 10 | **Verified 200.** Not adopted: the receiving queue is database-backed and stays that way. |
| Logging in C# | `https://learn.microsoft.com/en-us/dotnet/core/extensions/logging` | .NET 10 | **Verified 200, redirects to** `.../logging/overview`. This project logs through Serilog 4.4.0, so the article is background for scoped properties only. |
| Testing in .NET | `https://learn.microsoft.com/en-us/dotnet/core/testing/` | .NET 10 | **Verified 200.** |

Additional pages consulted while deciding the API question, checked in this run:

| Source | URL | Applies to | Status |
|---|---|---|---|
| `Microsoft.UI.Xaml.Printing.PrintDocument` | `https://learn.microsoft.com/en-us/windows/windows-app-sdk/api/winrt/microsoft.ui.xaml.printing.printdocument` | Windows App SDK (`windows-app-sdk-2.0` view, matching 2.7.0) | **Verified 200.** Note the `/dotnet/api/...` form of this URL is a **404**: the WinRT surface lives under `/windows/windows-app-sdk/api/winrt/`. |
| `Windows.Graphics.Printing.PrintManager` | `https://learn.microsoft.com/en-us/uwp/api/windows.graphics.printing.printmanager` | WinRT, Windows 10 1809+ | **Verified 200.** |

## Decision: which `PrintDocument`

**Decision.** Keep `System.Drawing.Printing.PrintDocument` as the drawing and sending engine. Render the preview from the same document with a `PreviewPrintController` and send with a `StandardPrintController`. Do not adopt `Microsoft.UI.Xaml.Printing.PrintDocument` with `PrintManager`.

**Rationale.**

1. **The preview is the confirmation; the WinUI model brings its own print experience.** The spec's central promise (FR-010, FR-013, SC-002) is zero application or printer dialogs after the preview is open. The `PrintManager` model is a system print experience: the app registers a `PrintManager` per window and hands pages to `PrintTask`s, and the platform draws the printing UI. That is the second surface the owner ruled out, and adopting it would replace the preview rather than sit behind it.
2. **The labels are GDI+ drawings, and must not change.** FR-020 and FR-021 fix the receiving tag's geometry to the millimetre. `Microsoft.UI.Xaml.Printing` prints XAML visual trees; expressing six millimetre-exact label templates as XAML would change the drawing, which is the one thing the spec forbids.
3. **Parity becomes structural.** `PreviewPrintController` (the same family as `PrintController`, already in the framework) runs `PrintDocument.Print()` without spooling and produces one metafile per page. The preview therefore *is* the printed page, produced by the same `PrintPage` handler, the same paper, the same margins and the same orientation. FR-078 cannot be violated by a drifting second layout because there is no second layout.
4. **Reuse over rewrite.** `Helper_PrinterDevMode`, `ApplySheet`, `ResolvePrintableArea` and the six label templates all survive. The WinUI model would strand them.
5. **The migration cost is real and buys nothing the spec asks for.** `PrintManager` requires window-level registration and unregistration per page and a packaged/unpackaged story, which the sample itself treats as a feature to demonstrate. The repository is unpackaged-capable and prints from many dialogs, so registration would have to be threaded through every surface — for a printing UI the owner has excluded.

**Alternatives considered.**

- **`Microsoft.UI.Xaml.Printing.PrintDocument` + `PrintManager`** — rejected on 1, 2 and 3 above. It is the right model for printing XAML content through the Windows print experience, and the wrong one for a custom, dialog-free, GDI-drawn label job.
- **Render the preview with a second, approximate renderer** (draw to a bitmap from the layout model independently of the print path) — rejected: it is exactly the divergence FR-078 and SC-003 forbid, and it is how the current preview ends up showing pages built from a setup the operator then changes in the dialog.
- **Show the preview by embedding a WinForms `PrintPreviewControl` in a WinUI window** — rejected: the current helper already does this inside a WinForms form, is unthemed, and offers no orientation, zoom, range, colour, or table controls. Wrapping it would preserve the look the spec calls "nothing like the application".
- **Print through a PDF intermediate** (render pages, then print the PDF) — rejected: it adds a rendering dependency and a spooler hop, and loses the printer's own paper and tray resolution.

## Decision: how the window renders a page

**Decision.** Run the job's own `PrintDocument` under `PreviewPrintController` on a background thread, take the per-page metafiles, rasterise them for display, and re-run the identical document under `StandardPrintController` when the operator presses `Print`.

**Rationale.** It is the only approach that makes "the page shown is the page printed" true by construction rather than by test, and it keeps every existing millimetre constant untouched. Rendering happens off the UI thread, which is where FR-069 wants it; the token is tested in `QueryPageSettings`/`PrintPage` so closing the window abandons preparation.

**Alternatives considered.** Rendering pages one at a time straight into a WinUI `Image` via `Graphics.FromImage` was rejected because `Graphics` obtained from a bitmap does not reproduce the printer's device context; the fit around `VisibleClipBounds` would differ from the job. Deferring all rendering until `Print` was rejected because the operator must see pages before paper is spent.

## Decision: grayscale

**Decision.** Colour or grayscale is a job setting applied through the printer settings, and the preview shows its raster desaturated to match. The label drawing keeps its own colours.

**Rationale.** Re-colouring the drawing would touch label geometry-adjacent code for a preference, and the receiving tag's blue created-by line is one of the six verified attributes. A monitor-side desaturation is honest about what the job will do if the driver honours the setting.

**Alternatives considered.** Drawing in grey inside `PrintPage` was rejected as a parity risk on labels and as dishonest on printers that ignore the flag; hiding the choice on label types was rejected because the spec offers it to every print type (FR-008).

## Decision: one setup store, one contract, and the label-keyed face

**Decision.** `IService_SharedPrintSettings` is the store contract, keyed by print type. `IService_LabelPrintSettings` is kept, because the specification pins it as an existing contract and label surfaces legitimately address a setup by label key; it resolves the label to its print type through `LabelCatalog` and delegates. Both read and write the one store.

**Rationale.** The change-level rule is one setup store, and this keeps one. Deleting the label-keyed contract would contradict the spec's verbatim list; a second store or a second cache would contradict the change-level rule.

**Alternatives considered.** Two independent stores (rejected: two answers to one question, the defect the spec is removing); deleting `IService_LabelPrintSettings` outright (rejected as a spec-level contradiction for no gain); keying everything by label again (rejected: FR-036 is explicit).

## Decision: local mirror and most-recent-wins

**Decision.** `Model_PrintSetup` gains `SavedAt` (UTC ISO 8601). `Helper_SharedPrintSetupMirror` writes `print-setups.local.json` under the application's local data folder, one entry per `{operatorId}|{printTypeKey}`. On read the newer `SavedAt` wins and the winner is written back to both.

**Rationale.** FR-037 and FR-038 require a timestamp to decide; nothing in the current model carries one, and a file's own mtime is not trustworthy across copies. The local-file style already exists in `Module_Settings.Core/Helpers/Helper_LocalAppConfigFile.cs`, including the tolerant read the spec wants for an unreadable value.

**Alternatives considered.** Mirroring in the registry (rejected: invisible, hard to support); a second MySQL row per PC (rejected: new schema for a cache); reusing `appsettings.local.json` (rejected: that file holds the database target and a print setup has no business in it).

## Decision: migration and the five legacy keys

**Decision.** A one-time, per-operator migration reads the existing `LabelPrinting` rows (`{LabelKey}.PrintSetup`), maps label to print type through the catalogue, and writes the result to the print type unless the target already holds a newer `SavedAt`, in which case the older value is logged as superseded. Nothing is deleted.

**Rationale.** FR-044 asks for the values to move and the more recent one to win; FR-049 forbids destructive database work in this change. Leaving the old rows makes the migration auditable and reversible without a schema change.

**Alternatives considered.** Deleting the old rows after migration (rejected: an unapproved destructive write); skipping migration (rejected: FR-044 and every operator's saved printer would be lost).

## Decision: what `Print again` repeats, and the queue panel

**Decision.** `Print again` repeats the retained job — its label data and the setup actually used — and single-label replacement is a second choice on the same result strip. The queue panel shows the three scopes as separate counts.

**Rationale.** FR-057 and FR-058 fix the first behaviour; the presentation is the plan's decision per open decision 2. Open decision 3 asks which counts the panel shows; three named, separate counts is the only shape that satisfies "unmistakable" while keeping one panel.

**Alternatives considered.** Re-deriving the job from the queue (rejected by FR-058 and by the queue-is-shared reality); a single "waiting" number (rejected: the ambiguity P-16 exists to remove).

## Decision: print-type keys

**Decision.** Display names are the pinned strings `normal labels`, `mini labels`, `normal print paper`. Keys are `normal-labels`, `mini-labels`, `normal-print-paper`, so the settings key reads `Printing.{key}.PrintSetup` in category `Printing`.

**Rationale.** The spec fixes the display names and leaves the storage keys to the plan. Space-free keys keep the category/key shape consistent with the existing `{LabelKey}.PrintSetup` convention.

**Alternatives considered.** Using the display name as the key (rejected: spaces in a settings key invite quoting mistakes and drift from the sanitised label keys); one key per label (rejected: that is the arrangement being replaced).

## Targeted searches worth keeping

Appendix A's phrases, with the versions this repository actually uses appended. Prefer Microsoft Learn and the Windows App SDK sample, then the printer vendor's documentation for driver behaviour.

- `"System.Drawing.Printing" PrintDocument PrinterSettings Copies PaperSource DEVMODE DocumentProperties per-job C# .NET 10 Windows App SDK 2.7`
- `WinUI 3 SplitButton MenuFlyout keyboard accelerators Ctrl+P settings page .NET 10`
- `WinUI 3 .NET per-user application settings settings service strongly typed settings dependency injection registry catalogue`
- `WinUI 3 printing PrintManager Microsoft.UI.Xaml.Printing.PrintDocument preview versus System.Drawing.Printing.PrintDocument shared renderer label template Windows App SDK 2.7`
- `PreviewPrintController PrintDocument PrintController preview metafile .NET 10`
- `database-backed print queue batch isolation selected records shared queue operator workflow C#`
- `WinUI 3 background work DispatcherQueue Task.Run printing async UI responsive disable duplicate submit idempotency`
- `Serilog structured logging scope correlation ID print job result sent to spooler completion status Windows desktop`
- `C# PrintDocument label layout tests page bounds printable area barcode rendering golden image regression test printer acceptance`
- `[exact printer model] driver manual supported media paper source tray label stock calibration printable area`

## Decision: a report body of blocks, not a table alone

**Decision.** A table-shaped document carries an ordered list of `Model_PrintBlock`: a text line, an image or a table. The shared renderer flows them onto pages, splits a table between rows and starts a new page where a block asks for one.

**Rationale.** Three of the eighteen surfaces are not a bare table. `ViewModel_Tool_ReceivingAnalytics` builds four summary lines and a SkiaSharp chart rendered to a PNG, with no table anywhere; the dunnage book builds a cover with a logo, a contents page whose page numbers it computes itself, and card sections holding part photos; the end-of-day report adds its stored photos to its pages. Expressing any of them as columns and rows would change the content the spec forbids changing, and giving each its own renderer would break the one-preview rule. Lines, images and tables cover every one of the eighteen.

**Alternatives considered.** Columns and rows with an optional header block (smaller, but cannot express a contents page followed by card sections). Keeping a separate HTML path for the analytic, book and end-of-day reports (rejected: FR-017 forbids showing pages outside the application, and FR-003 needs one paginated rendering). Rendering the chart to a table of numbers (rejected: it loses the chart, which the report is for).

## Verified facts and assumptions

**Verified in this run.**

- Target framework, Windows App SDK, QuestPDF and the absence of ClosedXML, all from `MTM_Receiving_Application.csproj`.
- The line-level locations of the current preview, the direct-print spool call, the Shift-click hint, the settings category and key shape, and the settings write and read procedures.
- Sixteen of seventeen Appendix A Microsoft links resolve; `devmode` moved and its replacement is recorded above.
- `PreviewPrintController` and `StandardPrintController` are public `System.Drawing.Printing` types in the same assembly as `PrintDocument`; this is the mechanism the plan relies on.

**Assumptions, to confirm at implementation time.**

- `ClosedXML 0.105.1` (latest stable at plan time, from the NuGet flat container) restores cleanly for `net10.0-windows10.0.22621.0`. Verified: the version exists. Not verified: its declared target frameworks against this project. Pin and record the resolved version when it is added.
- `PreviewPrintController` produces usable metafiles for the label documents as this codebase builds them (`OriginAtMargins = false`, zero margins, a DEVMODE applied). The controller path is documented; this *combination* is not, so the first implementation step proves it on the receiving tag before anything else is built on it.
- The printer honours the grayscale flag through its own settings on the printers in use. If a driver ignores it, the preview's desaturation would overstate the job; the physical acceptance checklist records this per printer.
- The physical list of printers, drivers, label stock, tray names and paper sizes does not exist in the repository and comes from the owner (open decision 5). No label is retired from LABELVIEW until that list is filled in and each combination is checked.
- The deployed overlay settings rows are per-user settings rows, as the code shows, not a per-PC file. The spec records this under Assumptions and FR-079 corrects the model's remark; nothing on disk is deleted.

**Corrected after the spec amendment.** An earlier run recorded that the delivery schedule and receiving analytics tools print through `Helper_PrintDocumentHtml` and were not named in FR-002, so they would keep the browser hand-off. FR-002 now names both, taking the surface count from sixteen to eighteen, and SC-001, SC-002, SC-005 and verification step 4 were updated with it. Both convert with the other table surfaces, so FR-017 now covers every surface and `Helper_PrintDocumentHtml` and `Helper_HtmlReportExport` lose their last caller. Reading the two builders turned up one thing that bullet hid: the delivery schedule builds a thirteen-column table, but the receiving analytics report builds a chart image plus four summary lines and no table at all. That is why the document body is a list of blocks rather than columns and rows alone.
