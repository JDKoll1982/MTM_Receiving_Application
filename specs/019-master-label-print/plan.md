# Implementation Plan: Print Master Label

## Scale note

This change spans roughly thirty-four files across three modules, three settings modules, the shared core and shared UI, plus a new table and three stored procedures. Read the Call paths section first: the dialog is written once and each module only reads its own rows, resolves a path, and opens it.

## Summary

Three label-printing modules get one shared `Print Master Label` action. It opens a single reusable `DevWinUI.WindowedContentDialog` that lists the signed-in operator's rows from that module's current label data, lets the operator tick rows into pending master labels, and writes them on one `Save & Print` action. Piece quantity is never editable; it is the exact sum of the selected rows' `WeightQuantity` and the dialog says so. Rows are stored in a new `master_label_data` table in plain columns that LabelView 2022 reads directly over ODBC, and each module's existing clear-label-data path also clears its master rows.

Two findings from the code shape this plan and are recorded in `research.md`. The views the spec names do not contain `Print Label` or `Print Mini Label` buttons today; printing lives in the MainWindow footer strip, so `Print Master Label` is added to each named view's end-of-workflow area and nothing is moved. Volvo has no mini label button and no `OpenMiniVolvoLabelCommand`, so that removal is satisfied by absence rather than by a deletion.

## Project Structure

The new shared code lives in `Module_Core`, the dialog lives in `Module_Shared`, and the three modules only read their own rows and open the dialog.

```text
Database/
  Database_Deployment/Sql_Files/
    Schemas/53_Table_master_label_data.sql                        new
    StoredProcedures/Master/
      sp_MasterLabelData_Insert.sql                               new
      sp_MasterLabelData_GetByOperator.sql                        new
      sp_MasterLabelData_ClearByOperator.sql                      new
Module_Core/
  Models/Master/Model_MasterLabel.cs                              new
  Models/Master/Model_MasterLabelSourceRow.cs                     new
  Helpers/Master/Helper_MasterLabelPayload.cs                     new
  Contracts/Services/IDao_MasterLabelData.cs                      new
  Contracts/Services/IService_MasterLabelData.cs                  new
  Data/Dao_MasterLabelData.cs                                     new
  Services/Service_MasterLabelData.cs                             new
Module_Shared/
  Views/View_Shared_MasterLabelDialog.xaml(.cs)                   new
  ViewModels/ViewModel_Shared_MasterLabelDialog.cs                new
Module_Settings.Core/
  Models/Model_SettingsLabelPathRequest.cs                        new
  Interfaces/IService_SettingsLabelPathResolver.cs                new
  Services/Service_SettingsLabelPathResolver.cs                   new
  Defaults/settings.manifest.json                                 changed
Module_Receiving/
  Settings/ReceivingSettingsKeys.cs                               changed
  Contracts/IService_ReceivingUserLabelSettings.cs                changed
  Services/Service_ReceivingUserLabelSettings.cs                  changed
  Services/Service_ReceivingWorkflow.cs                           changed
  ViewModels/ViewModel_Receiving_Workflow.cs                      changed
  Views/View_Receiving_Workflow.xaml                              changed
Module_Dunnage/
  Settings/DunnageSettingsKeys.cs                                 changed
  Contracts/IService_DunnageUserLabelSettings.cs                  changed
  Services/Service_DunnageUserLabelSettings.cs                    changed
  Services/Service_DunnageWorkflow.cs                             changed
  ViewModels/ViewModel_Dunnage_WorkFlowViewModel.ShellActions.cs  changed
  Views/View_Dunnage_WorkflowView.xaml                            changed
Module_Volvo/
  Settings/VolvoSettingsKeys.cs                                   changed
  Contracts/IService_VolvoUserLabelSettings.cs                    changed
  Services/Service_VolvoUserLabelSettings.cs                      changed
  Handlers/Commands/ClearLabelDataCommandHandler.cs               changed
  ViewModels/ViewModel_Volvo_ShipmentEntry.cs                     changed
  Views/View_Volvo_ShipmentEntry.xaml                             changed
Module_Settings.Receiving/  Views + ViewModels/*LabelPaths*        changed
Module_Settings.Dunnage/    Views + ViewModels/*LabelPaths*        changed
Module_Settings.Volvo/      Views + ViewModels/*LabelPaths*        changed
Infrastructure/DependencyInjection/ModuleServicesExtensions.cs    changed
MTM_Receiving_Application.Tests/Unit/...                          new + changed
```

**Structure Decision**: shared master-label data access and payload rules go in `Module_Core` because all three modules need them and none of them owns them. The dialog goes in `Module_Shared` because it is presentation used by three modules. Path resolution goes in `Module_Settings.Core` because only that assembly can reach the footer button settings, the user-scoped settings DAO, and the system-scoped facade without a circular reference.

## Call paths

The dialog is opened from three places but implemented once. Saving and clearing both cross module boundaries into `Module_Core`.

```calls Receiving opens the dialog, then writes and prints
  OpenReceivingLabelAsync() @ Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:947
+   OpenMasterLabelDialogAsync() @ Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs:947
    GetCurrentLabelDataAsync() @ Module_Receiving/Services/Service_MySQL_Receiving.cs:281
+   ResolveMasterLabelPathAsync() **new** @ Module_Settings.Core/Services/Service_SettingsLabelPathResolver.cs
+   ShowAsync() **new** @ Module_Shared/Views/View_Shared_MasterLabelDialog.xaml.cs
+   SaveAndPrintCommand **new** @ Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs
+     SaveAsync() **new** @ Module_Core/Services/Service_MasterLabelData.cs
+       InsertAsync() **new** @ Module_Core/Data/Dao_MasterLabelData.cs
+         sp_MasterLabelData_Insert **new** @ Database/Database_Deployment/Sql_Files/StoredProcedures/Master/sp_MasterLabelData_Insert.sql
```

note: Dunnage and Volvo repeat the open path with GetActiveLabelDataAsync and the Volvo generated-label rows; the print step calls the existing `IService_LabelViewLauncher.LaunchLabelAsync`.

```calls Clear Label Data also clears master rows
  ResetLabelDataAsync() @ Module_Receiving/Services/Service_ReceivingWorkflow.cs:895
+   ClearAsync() **new** @ Module_Core/Services/Service_MasterLabelData.cs
+     ClearByOperatorAsync() **new** @ Module_Core/Data/Dao_MasterLabelData.cs
+       sp_MasterLabelData_ClearByOperator **new** @ Database/Database_Deployment/Sql_Files/StoredProcedures/Master/sp_MasterLabelData_ClearByOperator.sql
```

note: Dunnage hooks `Service_DunnageWorkflow.ClearLabelDataAsync` and Volvo hooks `ClearLabelDataCommandHandler.Handle`.

## Code pins

The one line worth pinning is the record join, because the newline and the field order are the contract LabelView splits on.

```csharp sketch Module_Core/Helpers/Master/Helper_MasterLabelPayload.cs hl=4
public static string BuildRowData(IEnumerable<Model_MasterLabelSourceRow> rows)
{
    return string.Join('\n', rows.Select(row =>
        $"{Clean(row.LoadNumber)}|{FormatQuantity(row.WeightQuantity)}|{Clean(row.HeatLotNumber)}|{Clean(row.InitialLocation)}"));
}
```
pin 4: Field order and separators are the LabelView contract; `Clean` replaces `|`, carriage return and line feed with one space.

## States

One dialog session has a small lifecycle. Nothing is written until `Save & Print`, and cancelling from any state writes nothing.

```states one master label dialog session
Browsing: Source rows listed; none reserved. (start) shows master
Pending: One or more rows reserved under a pending card.
Saving: Every pending label is being written.
Saved: Rows written and LabelView launch attempted. (final)
Cancelled: Dialog closed with nothing written. (final)
Browsing -> Pending: Add Master Label
Pending -> Browsing: remove card
Browsing -> Saving: Save & Print
Pending -> Saving: Save & Print
Saving -> Saved: rows written
Saving -> Pending: write fails
Browsing -> Cancelled: cancel
grid:
Browsing | Pending  | Saving
Saved    | Cancelled| .
.        | .        | .
```

note: Cancel closes from any state; a failed write reports through the Growl toast and returns to Pending.

## Screens

One screen changes: the shared dialog. It is wide enough for the tick list beside the pending column, and it shows totals only.

```screen master Print Master Label
title: Print Master Label
row:
  text: Counts of unassigned rows and pending master labels (new) (1)
  list: Source rows, one tickable line naming load, part, quantity and lot (new) (2)
row:
  button: Add Master Label (new) (3)
  button: Save & Print (new) (4)
  button: Cancel
list: Pending master label cards, one per pending label (new) (5)
```
1: **Counts.** Unassigned rows and pending labels stay visible so the operator knows how much is left.
2: **Tick list.** One `CheckBoxWithDescriptionControl` per row; no grid; rows already reserved are disabled.
3: **Add.** Consumes the ticks into exactly one pending label and clears the ticks.
4: **Save and print.** One `ProgressButton` with a `LoadingIndicator` while writing and launching; a `Growl` reports the result.
5: **Cards.** Each card shows row count, the fixed piece total, and its lots, with a remove action that returns the rows to the list.

## Constitution Check

Gate assessed against `.specify/memory/constitution.md` before research and re-checked after the design artifacts.

| Principle | Assessment | Notes |
|---|---|---|
| I. MVVM and View Purity | PASS | Dialog is view to view model to service to data access; `x:Bind` only; code-behind keeps only the dialog host and Browse pickers, which the instruction files name as legitimate. |
| II. Data Access Integrity | PASS | All MySQL writes go through `sp_MasterLabelData_Insert` and `sp_MasterLabelData_ClearByOperator`; the DAO is instance-based and returns `Model_Dao_Result` / `Model_Dao_Result<T>`; Infor Visual is untouched. |
| III. CQRS + Mediator First | VIOLATION (justified) | The spec fixes the layering as view to view model to service to data access and places the shared service in `Module_Core`. A MediatR request per master-label save would add a handler, a request type, and a pipeline hop with no cross-cutting behaviour to gain. |
| IV. Dependency Injection and Modular Boundaries | PASS | Everything is constructor-injected and registered once in `ModuleServicesExtensions.cs`. The shared service is cross-module infrastructure, not module-specific logic. |
| V. Validation, Errors, and Structured Logging | PASS | The builder returns typed failures with operator-facing messages; the service logs and returns `Model_Dao_Result`; no exception reaches the UI. |
| VI. Security and Session Discipline | PASS | Operator identity comes from the session; clear-all keeps each module's existing Admin/Developer gate unchanged. |
| VII. Library-First Reuse | PASS | No new package. DevWinUI 11.2.0, Windows App SDK 2.7.0 and CommunityToolkit.Mvvm are already referenced. |

### Complexity Tracking

| Violation | Why needed | Simpler alternative rejected |
|---|---|---|
| Principle III (MediatR for every workflow) | The spec's change-level rules pin view to view model to service to data access and place the master-label service in `Module_Core`; Receiving and Dunnage already call services directly for label work. | Wrapping save, read, and clear in three MediatR requests plus handlers: more types, no behaviour gained, and it would diverge from the two modules that already bypass MediatR for this exact area. |
