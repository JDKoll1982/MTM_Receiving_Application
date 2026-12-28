# Source audit and architectural map

**Evidence:** pinned GitHub commit `25beecc12f02377ff73732a38431ea97dc1fb1ba` on [Module_Receiving-MultiFix-Branch](https://github.com/JDKoll1982/MTM_Receiving_Application/tree/25beecc12f02377ff73732a38431ea97dc1fb1ba). Reviewed the catalog, routing, modal XAML/code-behind, input VMs, saved/reprint paths, report builders, actual label templates, shared preview, print models, GDI and QuestPDF table rendering, reference-book planning and repo conventions. This is source inspection, not a claim of successful Windows build or actual printer verification.

## Dispatch and ownership

The current implemented hub is `Module_LabelPrinting/Views/View_LabelPrinting_OtherLabels.xaml(.cs)` backed by `Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs`, `Helpers/Helper_PrintLabelsCatalog.cs`, `Helpers/Helper_PrintLabelsGate.cs`, and `Models/Model_PrintLabelsItem.cs`. Keep this hub; it already has 14 graphical actions. Retain existing gates, route dispatch and themes. Earlier catalog constants for other labels are not extra current hub actions.

| Key | Actual owner/entry | Output family |
|---|---|---|
| rack-label | Rack hosted page | Rack 6×4 |
| home-location-label | Home/Die hosted page, Home tab | Home 6×4 |
| die-location-label | Home/Die hosted page, Die tab | Die single/multi 6×4 |
| print-saved-labels-receiving | Shared saved window in Receiving mode | Receiving 11×8.5, mini 6×4, conditional lot cards/report |
| print-saved-labels-dunnage | Shared saved window in Dunnage mode | Dunnage 11×8.5, mini 6×4 |
| reprint-labels | Hosted module chooser and history | Shared Receiving/Dunnage/Volvo templates |
| end-of-day-report | EndOfDayReport ContentDialog | Table report |
| delivery-schedule | DeliverySchedule ContentDialog | Table report |
| receiving-analytics | ReceivingAnalytics ContentDialog | Stats and chart report |
| part-dossier | PartDossier ContentDialog | Per-part grouped Stock & Supply report |
| transaction-sheet | TransactionSheet ContentDialog | Handwrite Stock & Supply sheet |
| message-label | MessageLabel ContentDialog | Material tag 6×4 |
| heat-lot-report | HeatLotReport ContentDialog | Heat / Lot Markings table report |
| non-inventoried-book | NonInventoriedBook ContentDialog | Reference book |

4 hosted actions + 2 shared window modes + 8 ContentDialogs = 14. Shared print preview is not a fifteenth hub action. Receiving lot cards and the reprint history state are downstream screens.

## Existing paths

- `Module_LabelPrinting/Dialogs/Dialog_LabelPrinting_{EndOfDayReport,DeliverySchedule,ReceivingAnalytics,PartDossier,TransactionSheet,MessageLabel,HeatLotReport,NonInventoriedBook}.xaml(.cs)` and matching `ViewModels/ViewModel_LabelPrinting_*Dialog.cs` use input records and `Helper_PrintLabelsDocumentInputs.cs`. Primary click validates, dispatcher builds document, shared preview handles printing. The current dialog primary label “Print” can be clarified to “Preview & Print” where route actually previews; keep existing validation and default behavior.
- `Module_Shared/Views/View_Shared_PrintSavedLabelsDialog.cs`, `View_Shared_PrintSavedLabelsPage.xaml(.cs)`, `ViewModels/ViewModel_Shared_PrintSavedLabels.cs`: one window/page and two modes with conditional actions; do not duplicate.
- `Module_Reprint/Views/View_Reprint_Main.xaml`, `View_Reprint_ModulePage.xaml`, `ViewModel_Reprint_ModuleBase.cs` and module-specific Receiving, Dunnage, Volvo VMs: history selection and queue scope are separate from actual generation.
- `Module_LabelPrinting/Services/Service_LabelPrinting_PrintDocuments.cs` plus `Helpers/Helper_PrintLabels_Documents.cs` generate normal paper reports. Heat lot and book are sourced through `Module_ShipRec_Tools/Helpers/Helper_Tool_LotMarkingPrintDocument.cs` and `Helper_Tool_DunnageBookPrintDocument.cs`.
- `Module_LabelPrinting/Labels/*/Label_*Template.cs`, `Services/Helper_LabelPageRenderer.cs`: industrial label page geometry and actual barcode drawing.
- `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml(.cs)`, `ViewModels/ViewModel_Shared_PrintPreview.cs`, `Services/Service_SharedPrintPreviewLauncher.cs`: one shared preview, favorite selection, page navigation, options and output.
- `Module_Shared/Models/Printing/Model_PrintDocument.cs`, `Model_PrintBlock.cs`, `Model_PrintColumn.cs`, `Helper_SharedPrintTablePageRenderer.cs`, `Service_SharedPrintPdf.cs`: table plan shared by GDI/QuestPDF; actual renderers differ. `Helper_ReferenceBookPagePlanner.cs`, `Helper_ReferenceBookPageRenderer.cs`, `Helper_ReferenceBookStyle.cs` already implement specialized reference book layouts.
- `Module_Shared/Settings/PrintTypeCatalog.cs` maps Normal Labels, Mini Labels and Normal Print Paper. `Helper_PrinterFavoriteSettings.cs` is particularly important due to latest commit's orientation fix.

## Findings to validate on Windows

| Source-observed behavior | Design/refactor target |
|---|---|
| Modal width and field density vary; delivery has many filters, Message has existing preview; actual dialog sizing constrained | One shared visual grammar, appropriate different widths, sticky native footer, responsive content |
| Saved label and reprint interfaces manage groups/filter/queue, not only one print command | Prioritize row selection, module/queue context, primary action; keep exact filters and selection mechanics |
| Fixed line/row height, table text ellipsis and simple line separators in generic renderer | Measured wrapping, right-aligned numbers, printable high-contrast header, repeated headers, intentional row height; test page plan |
| A title/meta block can set content present before a first report block marked StartsNewPage, potentially causing title-only first page (source inference in EndOfDay/dossier) | Capture a failing specimen first; only move between real content sections; never produce title-only blank pages |
| Report sections can have a 500-row cap in EndOfDay while count is based on shaped rows | Don't silently change limit. Confirm existing behavior and display explicit printed count vs total when applicable |
| Transaction sheet has six write-in rows and generic row heights | Keep all six; allocate physically usable handwriting space; split at part boundary when possible |
| Image item caption is available in print model yet generic GDI DrawImageItem ignores it | If caption is meaningful, support consistently in shared plan and both renderers; prove analytics labels and pagination |
| Book already has a rich style, planner, cover, TOC, section cards and photos | Refine after comparing actual render; do not rebuild a generic table or duplicate book renderer |
| Preview and PDF share the plan but actual drawing code differs | Compare glyphs, column order, wrapping/page breaks, images/footers on both; preserve latest orientation fix |

Do not mark these as runtime-confirmed defects until baseline snapshots and tests support them. The mockups are proposals, not evidence of current output.
