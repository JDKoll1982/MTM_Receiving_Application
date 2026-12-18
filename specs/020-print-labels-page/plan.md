# Implementation Plan: Print Labels Directory Page

## Scale note

This change spans roughly 30 files across Module_LabelPrinting (new catalog, gate helper, document service, seven modal dialogs, rewritten page), Module_Core's window service (one safe route-navigation method), MainWindow navigation/search text, DI registration, and tests. Watch the dependency boundaries: the document service may depend on other modules' public contracts and helpers, but no new code may live outside Module_LabelPrinting except the DI registration, MainWindow nav/search text, the route-navigation service method, and tests.

## Summary

Rework the existing Other Labels hub into a Print Labels directory page built from eight collapsed Expander panels, each listing buttons that open a label page, window, dialog, or modal print flow. Add simple modal dialogs in Module_LabelPrinting for the Reporting End of Day Report and six ShipRec Tools documents; each modal collects the tool's print inputs, validates them, builds the same document through the existing contracts/helpers, and opens the shared print preview window. Gate operator- and queue-dependent buttons from a pure, testable helper evaluated asynchronously on page load, and route top-level navigation through one new safe method on the existing window service.

## Project Structure

```text
Module_LabelPrinting/
  Models/
    Model_PrintLabelsItem.cs               (new: observable item with key, title, IsEnabled, DisabledReason)
    Model_PrintLabelsPanel.cs              (new: panel title + items)
    Model_PrintLabelsGateInputs.cs         (new: gate inputs record)
    Model_PrintLabels_EndOfDayReportInput.cs        (new)
    Model_PrintLabels_DeliveryScheduleInput.cs      (new)
    Model_PrintLabels_ReceivingAnalyticsInput.cs    (new)
    Model_PrintLabels_PartDossierInput.cs           (new)
    Model_PrintLabels_TransactionSheetInput.cs      (new)
    Model_PrintLabels_HeatLotInput.cs               (new)
    Model_PrintLabels_BookInput.cs                  (new)
  Helpers/
    Helper_PrintLabelsCatalog.cs           (new: 8 panels + item keys/titles)
    Helper_PrintLabelsGate.cs              (new: disable reasons)
    Helper_PrintLabelsDocumentInputs.cs    (new: validation)
    Helper_PrintLabels_Documents.cs        (new: document builders for reporting/tools)
  Contracts/
    IService_LabelPrinting_PrintDocuments.cs  (new)
  Services/
    Service_LabelPrinting_PrintDocuments.cs   (new: builds + opens shared preview)
  Dialogs/
    Dialog_LabelPrinting_EndOfDayReport.xaml(.cs)             (new)
    Dialog_LabelPrinting_DeliverySchedule.xaml(.cs)           (new)
    Dialog_LabelPrinting_ReceivingAnalytics.xaml(.cs)         (new)
    Dialog_LabelPrinting_PartDossier.xaml(.cs)                (new)
    Dialog_LabelPrinting_TransactionSheet.xaml(.cs)           (new)
    Dialog_LabelPrinting_HeatLotReport.xaml(.cs)              (new)
    Dialog_LabelPrinting_NonInventoriedBook.xaml(.cs)         (new)
  ViewModels/
    ViewModel_LabelPrinting_OtherLabels.cs          (rewritten)
    ViewModel_LabelPrinting_*Dialog.cs              (new, 7)
  Views/
    View_LabelPrinting_OtherLabels.xaml(.cs)        (rewritten)
    View_LabelPrinting_HomeLocation.xaml(.cs)       (tab selection support)
Module_Core/
  Contracts/Services/IWindowService.cs       (changed: NavigateToRouteTagAsync)
  Services/Service_Window.cs                 (changed: delegate to MainWindow)
MainWindow.xaml / MainWindow.xaml.cs / MainWindow.Search.cs (changed: Print Labels text + public route method)
Infrastructure/DependencyInjection/ModuleServicesExtensions.cs (changed: registrations)
MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/... (new tests)
```

**Structure Decision**: Every new artifact lives under Module_LabelPrinting; the only outside edits are the shared safe route-navigation method, MainWindow display strings, DI registration, and tests.

## Call paths

```calls open print labels page
  NavigateToPage @ MainWindow.xaml.cs:1291
~   NavigateToLabel @ Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs:75
+     CreatePanels **new** @ Module_LabelPrinting/Helpers/Helper_PrintLabelsCatalog.cs
+     Apply **new** @ Module_LabelPrinting/Helpers/Helper_PrintLabelsGate.cs
+     NavigateToRouteTagAsync @ Module_Core/Services/Service_Window.cs:26
```
note: Gates evaluate asynchronously and degrade to disabled reasons on service failures.

```calls open document modal and print
  NavigateToLabel @ Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs:75
+   OpenDocumentAsync @ Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs:75
+     Dialog_LabelPrinting_EndOfDayReport **new** @ Module_LabelPrinting/Dialogs/Dialog_LabelPrinting_EndOfDayReport.xaml
+     PreviewEndOfDayReportAsync **new** @ Module_LabelPrinting/Services/Service_LabelPrinting_PrintDocuments.cs
+       CreateEndOfDayDocument **new** @ Module_LabelPrinting/Helpers/Helper_PrintLabels_Documents.cs
+       ShowAsync @ Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs:97
```

## Code pins

```csharp sketch Module_LabelPrinting/Helpers/Helper_PrintLabelsGate.cs hl=1
public static string? ResolveDisabledReason(string itemKey, Model_PrintLabelsGateInputs inputs)
```
pin 1: Pure function so the gating rules can be unit tested without services.

## States

```states print labels page
Directory: Eight panels shown collapsed. (start) shows printlabels
Hosted: A location label page replaces the panels.
Directory -> Hosted: open Rack, Home, or Die
Hosted -> Directory: Back to Print Labels
grid:
Directory | Hosted
.         | .
```
note: Gate evaluation runs on entering Directory and never blocks the page.

## Screens

```screen printlabels Print Labels
title: Print Labels
row:
  text: Choose a label or document to print. (changed)
  button: Receiving Label, Mini Receiving Label, Master Receiving Label, Lot Code Cards, Blank Labels (new) (1)
  button: Non-Inventoried Label, Mini Non-Inventoried Label, Master Non-Inventoried Label, Mini Part Labels (new) (2)
  button: Volvo Label, Master Volvo Label (new)
  button: Rack Label, Home Location Label, Die Location Label (new)
  button: Print Saved Labels (Receiving), Print Saved Labels (Non-Inventoried), Reprint Labels (new)
  button: End of Day Report (new)
  button: Delivery Schedule, Receiving Analytics, Stock & Supply Report, Stock & Supply Transaction Sheet (new)
  button: Heat / Lot Management Report, Non-Inventoried Book (new)
list: Receiving Labels | Non-Inventoried Labels | Volvo Labels | Location Labels | Saved & Reprint | Reporting | Analysis | Utilities
```
1: **Gated buttons.** Disabled buttons carry a tooltip naming the reason.
2: **Expander panels.** All eight start collapsed.

## Constitution Check

| Principle | Assessment |
|---|---|
| I. MVVM and View Purity | PASS: views bind with x:Bind, code-behind only forwards clicks; dialogs and the page use view models. |
| II. Data Access Integrity | PASS: no new SQL; reads go through existing services/contracts (MySQL services, MediatR queries, Infor Visual tool services). |
| III. CQRS + Mediator First | PASS: Volvo data and history/suggestion loaders use existing MediatR queries; other modules' existing service contracts are reused for reads. |
| IV. Dependency Injection and Modular Boundaries | PASS: registrations live in `ModuleServicesExtensions.AddLabelPrintingModule`; one safe navigation method added to the existing window service; module logic stays in Module_LabelPrinting. |
| V. Validation, Errors, and Structured Logging | PASS: modal input validation is pure and tested; service failures return refusal results or disabled reasons; exceptions are caught and logged. |
| VI. Security and Session Discipline | PASS: sign-in gating mirrors the workflows; Infor Visual stays read-only. |
| VII. Library-First Reuse | PASS: existing helpers, contracts, dialogs, and the shared preview launcher are reused; no new dependency. |

No violations; no Complexity Tracking needed.

## Phase 0 research

See `research.md`.

## Phase 1 design

See `data-model.md`.
