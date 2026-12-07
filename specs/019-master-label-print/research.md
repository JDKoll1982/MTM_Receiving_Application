# Phase 0 Research: Print Master Label

All findings below were read from this working tree on branch `019-master-label-print`. Line numbers are from the files as read in this run.

## D1. Volvo's source rows come from `volvo_generated_label_data`, not `volvo_label_data`

**Decision**: Volvo master labels are built from rows in `volvo_generated_label_data`.

**Rationale**: `volvo_label_data` is a shipment header. Its schema (`Database/Database_Deployment/Sql_Files/Schemas/28_Table_volvo_label_data.sql`) declares only `shipment_date`, `shipment_number`, `po_number`, `receiver_number`, `employee_number`, `notes`, `status` and archive flags, so it cannot supply a part or a quantity per row. `volvo_generated_label_data` (`.../Schemas/36_Table_volvo_generated_label_data.sql`) is the per-skid queue and carries `shipment_id`, `shipment_number`, `shipment_date`, `part_number`, `quantity`, `skid_number`, `total_skids` and `employee_number`. That is the table the Volvo print path reads: `GenerateLabelsAsync` queues with `GenerateLabelQuery` (`Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs:796`), the review dialog loads through `GetVolvoGeneratedLabelDataQuery` (`Module_Volvo/Handlers/Queries/GetVolvoGeneratedLabelDataQueryHandler.cs:37` calling `GetActiveLabelDataAsync()`), and clearing archives the same table (`Module_Volvo/Handlers/Commands/ClearLabelDataCommandHandler.cs` in its `ClearToHistoryAsync` call).

**Alternatives considered**: Using `volvo_label_data` and inventing per-row values has no basis in the schema. Joining `volvo_shipment_line` would add a second source of truth that the label path does not use, so the printed rows and the selectable rows could disagree.

## D2. Per-row mapping for the fixed four-field record

**Decision**: Every module maps its own row into the fixed order `LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation`; a field the module does not have keeps its position as an empty string.

| Module | Source table | LoadNumber | WeightQuantity | HeatLotNumber | InitialLocation |
|---|---|---|---|---|---|
| Receiving | `receiving_label_data` | `load_number` | `weight_quantity` | `heat` | `initial_location` |
| Dunnage | `dunnage_label_data` | `label_number` | `quantity` | *(empty)* | `location` |
| Volvo | `volvo_generated_label_data` | *(empty)* | `quantity` | *(empty)* | *(empty)* |

The master label's own identity fields map as: PO from `po_number` (`volvo_label_data.po_number` via `shipment_id` for Volvo), part from `part_id` / `part_number`, location from `initial_location` / `location` / *(empty)*, work date from `transaction_date` / `DATE(received_date)` / `shipment_date`, operator from `employee_number`.

**Rationale**: `receiving_label_data` has all four columns (`heat`, not `heat_lot_number`, per `.../Schemas/11_Table_receiving_label_data.sql`). `dunnage_label_data` has `quantity`, `location` and `label_number` but no heat column and no integer load number (`.../Schemas/31_Table_dunnage_label_data.sql`). Volvo has `quantity` and nothing else in the set. Writing `label_number` into the `LoadNumber` position keeps Dunnage's row identifiable without renaming the field; leaving Volvo's first field empty is honest because `skid_number` is a position within a part, not a row identity.

**Alternatives considered**: Substituting `quantity` for `weight_quantity` in Receiving's integer column was rejected because both columns exist and `weight_quantity` is what the spec pins. Filling absent fields with a sentinel such as `0` was rejected because it would make a missing heat lot look like real data.

## D3. The path resolver is created in `Module_Settings.Core`

**Decision**: Add `IService_SettingsLabelPathResolver` and `Service_SettingsLabelPathResolver` to `Module_Settings.Core` (interfaces and services folders), taking a small request model `Model_SettingsLabelPathRequest` with `Module`, `FooterButtonId`, `UserCategory`, `UserKey` and `SystemKey`. Resolution order: footer button, then user key, then system key.

**Rationale**: `IService_SettingsLabelPathResolver` does not exist anywhere in the repo. The three inputs it needs all live in `Module_Settings.Core`: the footer button list is `IService_SettingsUserLabelButtons` in the same assembly, the user-scoped read is `Dao_SettingsCoreUser` in the same assembly, and the system-scoped read is `IService_SettingsCoreFacade` in the same assembly. Every module already references `Module_Settings.Core` for its user label settings service, so placing it there adds no project reference. Placing it in `Module_Core` would make the shared assembly depend on the settings assembly, which is backwards.

**Alternatives considered**: Extending `Service_SettingsUserLabelButtons` was rejected because that service owns the footer button list and its one-time legacy migration, not general path resolution; adding three-way resolution to it would mix two responsibilities. A per-module resolver was rejected because it would be copied three times, which is exactly what FR-019 asks to avoid.

## D4. The footer-button layer is consulted, but no master button is added to the footer

**Decision**: The resolver reads the configured footer buttons by id and uses a non-empty `LabelPath`. No master button is added to `BuildDefaultButtons()`, and the existing defaults (and their 4-per-page footer paging) are unchanged.

**Rationale**: `Service_SettingsUserLabelButtons.BuildDefaultButtons()` returns four buttons (`receiving`, `mini-receiving`, `dunnage`, `volvo`) and `MigrateLegacyPathsIfNeededAsync` maps button ids to user-scoped keys. FR-019 says "footer button, if one exists"; today no master footer button exists, so that layer simply produces nothing until someone configures one, and the resolver is ready if they do. Adding default buttons would change every user's footer and the paging math, which the spec does not authorise.

**Alternatives considered**: Adding a `master-receiving`, `master-dunnage`, `master-volvo` default button trio was rejected as unrequested surface area. Skipping the footer layer entirely was rejected because FR-019 names it.

## D5. Separators inside a value are replaced with a space, and that substitution is documented

**Decision**: Before joining, each field value is trimmed and any literal `|`, carriage return, or line feed inside it is replaced with a single space. Commas are left alone because they are not separators.

**Rationale**: The spec's assumption says values are "passed through unchanged", while the spec's edge case says a value containing a separator "must not silently merge two records". Both cannot hold. The edge case protects data integrity and the assumption is a premise about the input domain, so the edge case wins. Replacing with a space keeps one character in place of one character, keeps the entry count equal to the row count, and needs no unescaping in a LabelView formula. To keep it from being *silent*, the rule is written into `contracts/master-label-payload.md`, tested, and recorded in `.github/instructions/architecture/labelview-mainwindow-user-label-buttons.instructions.md`.

**Alternatives considered**: Passing values through unchanged (the spec assumption) breaks the record boundary. Backslash escaping would require every LabelView formula to unescape, which the formulae do not do today. Rejecting the row outright would block an operator over a stray character in a lot field.

## D6. Quantity text uses invariant culture with trailing zeros trimmed

**Decision**: `WeightQuantity` is written with `CultureInfo.InvariantCulture` and the format `0.##`, so `48` stays `48` and `48.5` stays `48.5`.

**Rationale**: The stored record is parsed by a LabelView formula, so a locale decimal comma would break the field split. Trailing zeros add nothing for an operator and would make `48.00` and `48` two shapes of the same number. The summed `piece_quantity` column stays `DECIMAL(18,2)` so arithmetic and ODBC reads are unaffected.

**Alternatives considered**: Fixed two decimals (`48.00`) was rejected as visual noise on the printed label. `ToString()` with the current culture was rejected because it varies by machine.

## D7. The dialog is a XAML-rooted `WindowedContentDialog`, resolved from DI

**Decision**: `View_Shared_MasterLabelDialog` declares `dev:WindowedContentDialog` as its root element with `x:Class`, mirroring how `Module_Core/Dialogs/Dialog_FuzzySearchPicker.xaml` roots a `ContentDialog`. It is registered transient in `ModuleServicesExtensions.cs` and injected into each module view model as an optional constructor parameter, which is how `View_Volvo_GeneratedLabelDataDialog` is already supplied to `ViewModel_Volvo_ShipmentEntry` (`Module_Volvo/ViewModels/ViewModel_Volvo_ShipmentEntry.cs:44`).

**Rationale**: DevWinUI's `WindowedContentDialog` derives from `ContentDialog` and is shown with `await dialog.ShowAsync()`; it hosts its own window, so no `XamlRoot` is required. It is the first use of the control in this repo, which is why the plan names it explicitly rather than leaving the surface implicit. Injecting the view follows the one existing precedent for a dialog that a view model opens.

**Alternatives considered**: Building the dialog in code-behind like `Dialog_FuzzySearchPicker` was rejected because the content is a two-column list plus cards that belong in XAML. A plain `ContentDialog` was rejected by FR-026. A separate `Window` was rejected because it would lose modal behaviour and the dialog conventions the repo states.

## D8. `Print Master Label` is added to each named view; nothing is moved

**Decision**: Add one `Print Master Label` button in each of the three views the spec names. In Receiving it joins the completion label panel beside the existing "Print the symbol over" action (`Module_Receiving/Views/View_Receiving_Workflow.xaml:213-266`). In Dunnage it is an overlay row in `View_Dunnage_WorkflowView.xaml`, visible on the Review step, because that view draws no navigation row of its own (its header comment at line 15-16 says the shell draws Back, Next, Clear All Labels and Help). In Volvo it joins the action row beside `Complete Shipment` (`Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml:370-404`).

**Rationale**: No XAML anywhere in the repo contains `Print Label` or `Print Mini Label`; the only label-printing surface is the MainWindow footer strip driven by `Service_SettingsUserLabelButtons`. FR-020 nevertheless requires Volvo's action row to end up with `Print Label` present, so Volvo also gets a `Print Label` button bound to the existing, currently unbound `OpenVolvoLabelCommand` (`ViewModel_Volvo_ShipmentEntry.cs:946-947`). The command's behaviour is untouched, so the non-goal about existing print actions still holds. Receiving and Dunnage do not gain a duplicate `Print Label`: their printing is already reachable from the footer.

**Alternatives considered**: Adding `Print Label` and `Print Mini Label` to all three views to make the spec's premise true was rejected as unrequested duplication. Putting `Print Master Label` in the shared shell action bar was rejected because `Model_ShellActionBarState` has fixed Back, Next, ClearLabelData and Help positions (`Module_Core/Models/UI/Model_ShellActionBarState.cs`), and widening it would change every page.

## D9. Volvo's mini-button removal is satisfied by absence

**Decision**: Delete nothing for FR-020's removal clause. Record in the change log that the Volvo mini label button and `OpenMiniVolvoLabelCommand` do not exist in the code, so the requirement is met by absence.

**Rationale**: A repo-wide search for `Print Mini Label` and `OpenMiniVolvoLabelCommand` in every `.xaml` and `.cs` file returns no matches. `View_Volvo_ShipmentEntry.xaml` has only `View Label Data` (line 88) and `Complete Shipment` (line 393) buttons, and `ViewModel_Volvo_ShipmentEntry` exposes `OpenVolvoLabelCommand` with no mini counterpart. Inventing a removal would mean editing code that is not there.

**Alternatives considered**: Treating the MainWindow footer's `mini-receiving` button as the target was rejected: it belongs to Receiving, not Volvo, and removing it would change a working surface.

## D10. Clear hooks call the shared service after the existing clear succeeds

**Decision**: Each module keeps its own clear path and its own role gate unchanged. After the existing label clear returns success, the module calls `IService_MasterLabelData.ClearAsync(module, employeeNumber, clearAllRows)`. Receiving hooks `Service_ReceivingWorkflow.ResetLabelDataAsync` at the point where `ClearLabelDataToHistoryAsync` has succeeded (`Module_Receiving/Services/Service_ReceivingWorkflow.cs:929`). Dunnage hooks `Service_DunnageWorkflow.ClearLabelDataAsync` (`Module_Dunnage/Services/Service_DunnageWorkflow.cs:412`). Volvo hooks `ClearLabelDataCommandHandler.Handle` after its `ClearToHistoryAsync` call, so the Admin/Developer gate for `ClearAllRows` is reused exactly as it is.

**Rationale**: The existing clear procedures own their own transaction and move rows to a history table; master rows have no history table, so their clear is a genuine `DELETE` and cannot join that transaction without changing the archive contract. Calling the shared service after success keeps each module's gate and messaging intact. The role check that selects the clear-everything form is already computed before the DAO call in all three modules, so no new role check is introduced.

**Alternatives considered**: Adding the master delete inside each `*_ClearToHistory` procedure would make it atomic but would mix two table lifecycles in three procedures and put master-label rules into module-specific SQL. A separate MediatR command in Volvo was rejected because the handler already holds the shared service dependency it needs.

## D11. Piece quantity is computed and never editable

**Decision**: The pending master label's quantity is always the exact sum of its rows' `WeightQuantity`. The card shows it as a fixed total with a caption saying it cannot be changed. The `FR-008` sentence about editing is superseded by the recorded `quantity-computed` decision in `.spec-context.json`.

**Rationale**: The user's confirmed UI decision overrides the earlier wording, and the spec's own acceptance scenario now says the card "offers no way to change it". Keeping an editable field would also reopen FR-023, because a hand-edited zero could pass the builder.

**Alternatives considered**: Keeping the field editable but warning on mismatch was rejected: two sources for the same number is exactly the defect the change avoids.

## D12. Modules supply rows; `Module_Core` never reads a module's table

**Decision**: Each module reads its own current label data, filters to the signed-in operator's `EmployeeNumber`, and maps into `Model_MasterLabelSourceRow` before opening the dialog. The shared service only writes, reads back master rows, and clears them.

**Rationale**: FR-003 and FR-024 are about the operator's own current rows. Each module already has the reader: `IService_MySQL_Receiving.GetCurrentLabelDataAsync`, `IService_MySQL_Dunnage.GetActiveLabelDataAsync`, and the Volvo generated-label query. A shared source reader would need to know three table shapes and would put module rules in `Module_Core`, which the constitution's Principle IV warns against.

**Alternatives considered**: A single `sp_MasterLabelData_GetSourceRows(module)` procedure that branches on the module name was rejected: it centralises three unrelated schemas in one procedure and still needs three different column mappings in C#.

## Exact contract strings

| Item | Value |
|---|---|
| Table | `master_label_data` |
| Schema file | `Database/Database_Deployment/Sql_Files/Schemas/53_Table_master_label_data.sql` |
| Insert procedure | `sp_MasterLabelData_Insert` |
| Read procedure | `sp_MasterLabelData_GetByOperator` |
| Clear procedure | `sp_MasterLabelData_ClearByOperator` |
| Procedure folder | `Database/Database_Deployment/Sql_Files/StoredProcedures/Master/` |
| User-scoped keys | `MasterLabelPath` under `Receiving.UserLabels`, `Dunnage.UserLabels`, `Volvo.UserLabels` |
| System-scoped keys | `Receiving.Labels.MasterReceivingLabelPath`, `Dunnage.Labels.MasterDunnageLabelPath`, `Volvo.Labels.MasterVolvoLabelPath` |
| Modules | `Receiving`, `Dunnage`, `Volvo` |
| Field separator | `\|` |
| Record separator | newline (`\n`, no trailing newline) |
| Per-row field order | `LoadNumber\|WeightQuantity\|HeatLotNumber\|InitialLocation` |

## Concerns carried forward

1. The spec's premise that `Print Label` and `Print Mini Label` exist in the three named views is false; D8 records what is built instead. Implement must not add duplicate print buttons to Receiving or Dunnage.
2. `Dao_ReceivingLoad.ClearLabelDataToHistoryAsync(string archivedBy)` at `Module_Receiving/Data/Dao_ReceivingLoad.cs:553` calls `sp_Receiving_LabelData_ClearToHistory` with only `p_archived_by`, while the procedure requires `p_employee_number` and `p_clear_all`. No caller was found. It is left untouched by this change and should be removed separately.
3. Only Receiving and Volvo user-label settings services are registered at `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs:511-518`; Dunnage's is registered separately at line 327. All three gain a master-label pair of methods, so all three registration blocks stay as they are.
