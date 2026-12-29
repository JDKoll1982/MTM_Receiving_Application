# Contract: Shared Master Label Dialog

One dialog serves Receiving, Dunnage and Volvo. The module supplies rows, a resolved path and the command that opens it; the dialog owns everything a person sees (FR-002, SC-008).

## Files

| File | Role |
|---|---|
| `Module_Shared/Views/View_Shared_MasterLabelDialog.xaml` | Root element `dev:WindowedContentDialog` with `x:Class`. |
| `Module_Shared/Views/View_Shared_MasterLabelDialog.xaml.cs` | Host only: `InitializeAsync`, `ShowAsync`, `XamlRoot`/owner guard. No business logic. |
| `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs` | All decisions: selection, pending labels, save, launch. |

Both are registered transient in `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.

## Surface

The dialog is a `DevWinUI.WindowedContentDialog` (`xmlns:dev="using:DevWinUI"`), resizable and window-styled, wide enough to hold the tick list beside the pending column (FR-026). It is shown with `await ShowAsync()`; it hosts its own window, so no `XamlRoot` assignment is required. DevWinUI 11.2.0, Windows App SDK 2.7.0 and `net10.0-windows10.0.22621.0` are already referenced; no package is added (FR-031).

The dialog is opened from a module view model that receives it by constructor injection:

```csharp
Task ShowAsync(
    string module,
    int operatorEmployeeNumber,
    string operatorName,
    IReadOnlyList<Model_MasterLabelSourceRow> rows,
    string masterLabelPath);
```

`masterLabelPath` is resolved before the dialog opens; an empty value is allowed and is reported at save time, not at open time.

## Controls the contract pins

| Purpose | Control | Count |
|---|---|---|
| One selectable source row | `DevWinUI.CheckBoxWithDescriptionControl`; description line names load number, part id, quantity and lot | one per row (FR-027) |
| One pending master label | `DevWinUI.Card`; row count, piece total, lots, distinct parts and PO numbers, and a remove action | one per pending label (FR-028) |
| Add the current ticks | `Button` labelled `Add Master Label` | one |
| Save and print | `DevWinUI.ProgressButton` labelled `Save & Print`, with `DevWinUI.LoadingIndicator` while working | one (FR-030) |
| Result toast | `DevWinUI.Growl` | one |
| Close | `Button` labelled `Cancel` | one |

No `DataGrid` appears anywhere in the dialog (FR-027).

## View model members a test codes against

```csharp
ObservableCollection<Model_MasterLabelSourceRowViewModel> SourceRows
ObservableCollection<Model_MasterLabelPendingViewModel>   PendingLabels
int  UnassignedCount
int  PendingCount
bool IsSaving
string StatusMessage

IAsyncRelayCommand AddMasterLabelCommand
IRelayCommand<Model_MasterLabelPendingViewModel> RemovePendingLabelCommand
IAsyncRelayCommand SaveAndPrintCommand
```

A row view model exposes `IsSelected`, `IsAssigned`, `Description`, and the underlying source row. A pending view model exposes `Rows`, `Lines`, `SourceRowCount`, `PieceQuantity`, `LotNumbersDisplay`, `PartsDisplay`, `PoNumbersDisplay`, and `LabelIndex`.

## Invariants

1. `PieceQuantity` is never editable. It equals the exact sum of the pending label's rows' `WeightQuantity`, and the card carries a caption saying it cannot be changed (FR-008 as superseded by the recorded `quantity-computed` decision, US1 scenario 3).
2. `Add Master Label` with no ticks creates nothing and sets `StatusMessage` to a message requiring a selection (FR-022).
3. A ticked row already in a pending label is not offered for selection, and `Add Master Label` never takes it (FR-006).
4. A selection whose rows disagree on PO number, part number, location, work date or operator is accepted into one pending label; the pending label carries the distinct part and PO values and `Helper_MasterLabelLines.Group` prints one line per distinct part and PO pair (FR-025).
5. `LabelIndex` starts at 1 for the first pending label of the session and increments by one per added label (FR-012).
6. `RemovePendingLabelCommand` returns the card's rows to unassigned and never renumbers the remaining cards.
7. `SaveAndPrintCommand` with zero pending labels writes nothing and launches nothing (FR-022).
8. `SaveAndPrintCommand` writes every pending label first. If the resolved path is empty or invalid, the rows are still saved and the toast reports that the master label file is not configured (US4 scenario 3). If a write fails, the toast reports failure and the pending labels remain.
9. The dialog never renders the `|` lot string, the newline per-row text, or the newline line text. Cards show a human-readable lot list (lots joined with `, `) and the distinct parts and PO numbers; the stored strings never reach the visual tree (FR-029).
10. All bindings are `x:Bind`. No `{Binding}` is introduced (FR-031).

## Module responsibilities

Each module does exactly three things:

1. Read its own current queue, filtered to the signed-in operator, and project it into `Model_MasterLabelSourceRow` values.
2. Resolve its master label path with `IService_SettingsLabelPathResolver` in the order footer button, user key, system key (FR-019).
3. Expose one command that opens the dialog: `OpenMasterLabelDialogCommand` in Receiving and Dunnage, and the equivalent in Volvo.

Button placement, all inside the views the spec pins:

| Module | View | Placement |
|---|---|---|
| Receiving | `Module_Receiving/Views/View_Receiving_Workflow.xaml` | completion label panel, beside the existing "Print the symbol over" action |
| Dunnage | `Module_Dunnage/Views/View_Dunnage_WorkflowView.xaml` | overlay row shown on the Review step, since the shell draws that page's other actions |
| Volvo | `Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml` | bottom action row, beside `Complete Shipment` |

Button text is exactly `Print Master Label` (FR-001). Volvo's row also gains `Print Label` bound to the existing `OpenVolvoLabelCommand`; `Print Mini Label` and `OpenMiniVolvoLabelCommand` do not exist in the repo, so FR-020's removal is satisfied by absence (see `../research.md`, D9).

## Settings field contract

Each module's label path page gains a `Master Label` field with a `Browse...` button, mirroring the existing `Mini-Receiving Label` field:

| Module | View / view model | User key | System fallback |
|---|---|---|---|
| Receiving | `Module_Settings.Receiving` label paths page | `Receiving.UserLabels` / `MasterLabelPath` | `Receiving.Labels.MasterReceivingLabelPath` |
| Dunnage | `Module_Settings.Dunnage` label paths page | `Dunnage.UserLabels` / `MasterLabelPath` | `Dunnage.Labels.MasterDunnageLabelPath` |
| Volvo | `Module_Settings.Volvo` label paths page | `Volvo.UserLabels` / `MasterLabelPath` | `Volvo.Labels.MasterVolvoLabelPath` |

An empty value is allowed on save, matching the existing label and mini-label fields. A non-empty value must pass `IService_LabelViewLauncher.IsLabelFilePathValid`.
