# Research: `async void` Triage

**Date**: 2026-12-01
**Input**: `convention-violations.json` rule `async.no-async-void` (16 rows)
**Method**: for each row, read the declaring method, then search for `+=` registration and for the
method name in the paired `.xaml`. The rule's own statement — "`async void` is used only for an
event handler" — is the test.

## True defects — 6

| Method | Location | Why it is a defect |
| --- | --- | --- |
| `ViewModel_Receiving_POEntry.InitializeAsync` | `Module_Receiving/ViewModels/ViewModel_Receiving_POEntry.cs:907` | Private view-model method, not registered anywhere. Awaits `TryAutoFillPartAsync()` and a PO lookup; a throw escapes to `SynchronizationContext`. |
| `ViewModel_Tool_LotMarking.ActivateView` | `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_LotMarking.cs:309` | View-model activation; called from the tool host, not a delegate. |
| `ViewModel_Tool_WeldedCoils.ActivateView` | `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_WeldedCoils.cs:93` | Same shape. |
| `ViewModel_Volvo_ShipmentEntry.UpdatePartSuggestions` | `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs:360` | Mutates a suggestion collection bound to the UI; no awaiter. |
| `ViewModel_Volvo_ShipmentEntry.AddPart` | `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs:533` | Mutates the shipment line collection; a mid-way failure leaves it half-applied. |
| `ViewModel_Volvo_ShipmentEntry.RemovePart` | `Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs:653` | Same. |

## False findings — 10 verified event handlers, keep `async void`

| Handler | Location | Registration |
| --- | --- | --- |
| `NavView_SelectionChanged` | `MainWindow.Search.cs:155` | `<NavigationView … SelectionChanged="NavView_SelectionChanged">` · `MainWindow.xaml:211` |
| `TitleBarSearchBox_QuerySubmitted` | `MainWindow.Search.cs:976` | `TitleBarSearchBox_QuerySubmitted` · `MainWindow.xaml:195` |
| `OnMonitoringTimerTick` | `Module_Core/Services/Versioning/Service_SoftwareVersionMonitor.cs:92` | `_monitoringTimer.Tick -= OnMonitoringTimerTick;` at `:87` (and `+=` in `StartMonitoring`) |
| `OnPrimaryButtonClick` | `Module_Dunnage/Views/View_Dunnage_ChangeTypeDialog.xaml.cs:296` | `OnPrimaryButtonClick` in `View_Dunnage_ChangeTypeDialog.xaml` |
| `OnConfirmClick` | `Module_Dunnage/Views/View_Dunnage_Dialog_NonPOEntry.xaml.cs:113` | `OnConfirmClick` in `View_Dunnage_Dialog_NonPOEntry.xaml` |
| `OnConfirmClick` | `Module_Receiving/Views/View_Receiving_Dialog_NonPOEntry.xaml.cs:107` | `OnConfirmClick` in `View_Receiving_Dialog_NonPOEntry.xaml` |
| `OnPrimaryButtonClick` | `Module_Shared/Views/View_Shared_SharedTerminalLoginDialog.xaml.cs:44` | `PrimaryButtonClick += OnPrimaryButtonClick;` at `:33` |
| `OnDialogOpened` | `Module_Volvo/Views/View_Volvo_EmailPreviewDialog.xaml.cs:47` | `Opened += OnDialogOpened;` at `:25` |
| `OnDialogOpened` | `Module_ShipRec_Tools/Dialogs/Dialog_DunnageBookPreview.xaml.cs:35` | `Opened += OnDialogOpened;` at `:31` |
| `OnReprintCompleted` | `Module_Reprint/Views/View_Reprint_ModulePage.xaml.cs:53` | `ViewModel.ReprintCompleted += OnReprintCompleted;` at `:32` |

A framework event subscription is the exact shape the rule permits. Converting any of these to
`async Task` would force every delegate to change type or force a discard, and would make the
failure path strictly worse: an `EventCallback`-style `async void` is already the framework's
contract, whereas `Func<object?, object?, Task>` is not what `Tick`, `Opened`, or
`PrimaryButtonClick` accepts.

## Cross-spec note

`ViewModel_Volvo_ShipmentEntry.cs` is also edited by spec 010 (removing `FormatRecipientsFromJson`)
and spec 008 (field renames). 010 runs first, so the line numbers in this spec are read **after**
010 lands. Every task below re-locates by member name, not by the line number in the finding.

## Severity note

The scan rates all sixteen `high`. In practice the ten handler rows are noise and the six
view-model rows are genuine: they are the ones that can crash the process. Converting only the
six is the correct scope, and the ten are documented rather than changed.
