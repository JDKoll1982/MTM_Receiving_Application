# Feature Specification: Print Master Label

## User Scenarios & Testing

### User Story 1 - Create one master label from the rows an operator picks (Priority: P1)

An operator finishes entering label rows in Receiving, Dunnage, or Volvo and needs one summary label that covers several of those rows instead of one label per row. From the end-of-workflow action area they press `Print Master Label`. A dialog opens listing their own rows from that module's current label data. They tick the rows they want, press `Add Master Label`, review the combined totals, and press `Save & Print`. The master labels are written and the module's master label file opens in LabelView ready to print.

**Why this priority**: This is the whole feature. Without one working master label there is nothing to repeat and nothing to clear.

**Independent Test**: With a known set of label rows for the signed-in operator, open the dialog, select rows, add one master label, confirm, and verify exactly one master label row exists with the summed quantity and that LabelView opened the module's master file.

**Acceptance Scenarios**:

1. **Given** an operator with three unassigned rows in Receiving totaling 144 pieces, **When** they select all three, press `Add Master Label`, and confirm, **Then** one master label is saved with a piece quantity of 144, a source row count of 3, and the Receiving master label file opens in LabelView.
2. **Given** the dialog is open with nothing selected, **When** the operator presses `Add Master Label`, **Then** no pending master label is created and the operator is told a selection is required.
3. **Given** a pending master label of 144 pieces, **When** the operator looks at its pending card, **Then** the card shows 144 pieces as a fixed total and offers no way to change it.
4. **Given** a pending master label, **When** the operator cancels the dialog, **Then** nothing is saved, the source rows remain unassigned, and no label file opens.

---

### User Story 2 - Build several master labels in one session (Priority: P2)

One printing session can produce many master labels. The operator adds a first selection, then goes back and selects more unassigned rows for a second master label, and so on, until every row they care about is covered. The dialog keeps showing which rows are still unassigned and how many master labels are pending.

**Why this priority**: The confirmed real-world case is twenty bundles of GENFOAM 4 at 48 pieces, 960 pieces total, spread over five skids. That is five master labels of 192 pieces built in one sitting.

**Independent Test**: In one dialog session, select four rows and add a master label five times, then confirm. Verify five master labels exist with indices 1 through 5, each holding 192 pieces, and no source row appearing twice.

**Acceptance Scenarios**:

1. **Given** twenty rows of 48 pieces each for one part, **When** the operator builds five master labels of four rows each, **Then** five master labels are saved at 192 pieces each and every row belongs to exactly one of them.
2. **Given** rows already assigned to a pending master label, **When** the operator looks at the row list, **Then** those rows are shown as assigned and cannot be added to another pending master label.
3. **Given** three pending master labels, **When** the operator confirms, **Then** the dialog reports three master labels pending and all three are written with label indices 1, 2, and 3.

---

### User Story 3 - Master labels clear with the module's label data (Priority: P3)

When an operator clears label data for a module, the master labels they created for that module go with it, so yesterday's master rows never leak into today's printing. The existing "clear everything" path used for admins, developers, and quality roles keeps its current reach and clears every operator's master rows for that module.

**Why this priority**: Without it the master table grows without bound and stale rows could be printed. It is separable from building labels but unsafe to ship without.

**Independent Test**: As one operator, create master labels, run the module's clear action, and verify only that operator's master rows for that module are gone while another operator's rows remain. Repeat through the clear-everything path and verify all operators' rows for that module are gone.

**Acceptance Scenarios**:

1. **Given** two operators each with master labels in Receiving, **When** one runs the ordinary clear, **Then** only that operator's Receiving master rows are removed.
2. **Given** the same two operators, **When** the clear-everything path is used, **Then** both operators' Receiving master rows are removed and no other module's rows are touched.
3. **Given** master labels exist in Receiving and Dunnage, **When** Receiving's clear runs, **Then** Dunnage's master rows are unchanged.

---

### User Story 4 - Set the Master Label file per module (Priority: P4)

A user or administrator points each module at the correct master label file from that module's label path settings page, the same way the existing label and mini label paths are set, and the printing step then opens that file.

**Why this priority**: The dialog is useless if it cannot open the right label file, but a missing path only blocks printing, not building or saving.

**Independent Test**: On each of the three label path settings pages, set a master path, save, reopen, and confirm the value persisted and that printing opens that file.

**Acceptance Scenarios**:

1. **Given** the Receiving label path page, **When** the operator enters a master label file with Browse and saves, **Then** the value is stored for that user and survives reopening the page.
2. **Given** no user-scoped master path, **When** the printing step resolves the path, **Then** the system-wide master path is used.
3. **Given** neither a user nor a system master path, **When** the operator confirms a master label, **Then** the master row is still saved and the operator is told the master label file is not configured.

---

### User Story 5 - Volvo's mini label entry is gone (Priority: P5)

Volvo has no mini label. The `Print Mini Label` button and the command behind it are removed from the Volvo shipment entry action row, `Print Label` keeps working, and `Print Master Label` is added beside it.

**Why this priority**: It is a small cleanup that removes an action that can never produce a valid Volvo label. It does not block anything else.

**Independent Test**: Open the Volvo shipment entry view and confirm there is no mini label button, that `Print Label` still works, and that `Print Master Label` opens the shared dialog.

**Acceptance Scenarios**:

1. **Given** the Volvo shipment entry view, **When** the operator looks at the action row, **Then** `Print Mini Label` is absent, `Print Label` is present, and `Print Master Label` is present.
2. **Given** a Volvo shipment ready to print, **When** the operator presses `Print Label`, **Then** the existing Volvo label behaviour is unchanged.

---

## Edge Cases

- The operator selects nothing and presses `Add Master Label`: rejected with a clear message, no pending label created.
- Every listed row is already assigned to a pending master label: the dialog says so instead of offering an empty selection.
- The operator tries to add a row that is already in a pending master label: the row stays locked to its first master label.
- The selected rows sum to zero or less because their `WeightQuantity` values are zero or negative: the master label is rejected with a clear message rather than saved with a meaningless quantity.
- A ticked row is unticked before `Add Master Label`: it stays unassigned and is simply not part of the next master label.
- The operator removes a pending master label card: its rows return to the unassigned list so they can be selected again.
- The operator closes or cancels the dialog with pending master labels: nothing is written, rows stay unassigned, no label file opens.
- The operator confirms with zero pending master labels: nothing is written and no label file opens.
- A row's lot number is empty or repeats another row's lot: the combined lot string still preserves one entry per selected row.
- A lot number or location contains a comma, a pipe, or a line break: the chosen separators must stay unambiguous, and a value containing a separator must not silently merge two records.
- The operator's source rows span more than one PO number, part number, location, work date or operator: the master label is still created, records every distinct value, and prints one line per distinct part and PO pair.
- Label rows change while the dialog is open (another session, or the operator clears label data): confirming must not save a master label that references rows that no longer exist.
- There are many rows to choose from: the list stays usable and the assigned and unassigned counts stay accurate.
- Master labels already exist for the operator and module: a new session numbers its own master labels from 1 without disturbing the earlier ones.
- The module has no master label file configured: saving still succeeds, printing is reported as not configured.
- A row marked as a reprint appears in the source list: it is treated as an ordinary selectable row.
- More than nine master labels are pending in one session: the label index keeps counting upward and each stays distinguishable.

## Requirements

### Functional Requirements

- **FR-001**: Each of Receiving, Dunnage, and Volvo MUST show a `Print Master Label` action in its end-of-workflow action area, beside the existing `Print Label` action.
- **FR-002**: All three modules MUST use one shared master label dialog, implemented once and reused, with no module holding its own copy.
- **FR-003**: The dialog MUST list only the signed-in operator's own rows from the module's current label data, never from a history or saved table.
- **FR-004**: Pressing `Add Master Label` MUST turn the current selection into exactly one pending master label.
- **FR-005**: The operator MUST be able to repeat the selection and add step within one dialog session, producing several pending master labels.
- **FR-006**: A source row MUST belong to at most one pending master label, and the dialog MUST show which rows are still unassigned and how many master labels are pending.
- **FR-007**: Each pending and saved master label MUST record every distinct PO number, part number, and location of its rows, together with the operator and creation date.
- **FR-008**: A master label's piece quantity MUST be exactly the sum of its selected rows' `WeightQuantity`. The dialog MUST display it as a computed total and MUST NOT offer a way to change it.
- **FR-009**: A master label MUST record how many source rows it was built from.
- **FR-010**: A master label MUST record the selected rows' lot numbers combined into one string, with entries separated by `|`.
- **FR-011**: A master label MUST record each selected source row as one record, records separated by a newline, records' fields separated by `|` in the order `LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation`.
- **FR-011a**: A master label MUST record each printed line as one record, records separated by a newline, records' fields separated by `|` in the order `PartId|Quantity|PoNumber`.
- **FR-012**: Each master label created in one session MUST carry a label index, counting up from 1, so several master labels from that session are distinguishable.
- **FR-013**: Confirming MUST write one stored row per pending master label and then open the module's master label file in LabelView.
- **FR-014**: Master labels MUST be stored in a new table in the `mtm_receiving_application` schema, one row per master label, with plain queryable columns for module, operator id and name, work date, PO, part, location, piece quantity, source row count, the `|`-separated lot string, the per-row data text, the label index, creation time, and creator.
- **FR-015**: The new table MUST contain no JSON or other opaque blob columns, because LabelView 2022 queries it directly over ODBC and its column names and meanings must stay stable.
- **FR-016**: Saving, reading an operator's master labels, and clearing master labels MUST each be available as a stored procedure, and every write MUST go through a stored procedure.
- **FR-017**: A module's ordinary clear-label-data action MUST also remove that operator's master labels for that module; when that action runs in its clear-everything form, it MUST remove every operator's master labels for that module and nothing from other modules.
- **FR-018**: Each module MUST get its own user-scoped master label path setting, plus a matching system-scoped fallback in the settings manifest, and each module's label path settings page MUST show a `Master Label` field with Browse beside the existing label path fields.
- **FR-019**: The master label path MUST resolve in the order: settings-page footer button, then the user-scoped setting, then the system-scoped setting.
- **FR-020**: The Volvo shipment entry action row MUST drop the `Print Mini Label` button and its command binding, keep `Print Label`, and gain `Print Master Label`.
- **FR-021**: No part of this feature may persist label data to a file, CSV, or JSON on disk.
- **FR-022**: An empty selection MUST NOT create a pending master label, and confirming with zero pending master labels MUST write nothing and open no label file.
- **FR-023**: A master label whose summed piece quantity is zero or less MUST NOT be saved.
- **FR-024**: Reading an operator's master labels MUST return only that operator's rows for the requested module.
- **FR-025**: A master label MUST allow its rows to span different PO numbers, part numbers, locations, work dates, and operators. The saved row MUST record every distinct value, and the label MUST print one line per distinct part and PO-number pair, summing the pair's quantity.
- **FR-025a**: The master label MUST print a `PART ID`, `QUANTITY`, and `PO NUMBER` table, a `TOTAL` line naming the distinct part count and total quantity, and a divided footer with `Label Created on` and the vendor on the left and `Created By` with the operator number centered on the right.
- **FR-025b**: The row text MUST shrink so up to ten lines share one sheet; more than ten lines MUST continue on further balanced sheets carrying the same total and a sheet marker.
- **FR-026**: The dialog MUST be a windowed, resizable dialog (`DevWinUI.WindowedContentDialog`), not a `ContentDialog`, sized to hold both the source row list and the pending label column.
- **FR-027**: Source rows MUST be listed as one tickable entry each (`DevWinUI.CheckBoxWithDescriptionControl`), with the description line naming the load number, part id, quantity, and lot. A tabular grid MUST NOT be used.
- **FR-028**: Each pending master label MUST be shown as its own card (`DevWinUI.Card`) with its row count, piece total, lots, distinct part numbers, and distinct PO numbers, and MUST offer a remove action that returns its rows to the unassigned list.
- **FR-029**: The dialog MUST NOT display the pipe-separated lot string, the newline-separated per-row text, or the newline-separated line text. It shows totals only; those stored strings exist for LabelView.
- **FR-030**: Saving MUST be one deliberate `Save & Print` action (`DevWinUI.ProgressButton` showing `DevWinUI.LoadingIndicator` while it works) that writes every pending master label and then opens the module's master label file, and MUST report success or failure with a `DevWinUI.Growl` toast.
- **FR-031**: The dialog MUST follow the repository's existing dialog conventions for theming and binding (`x:Bind` only, no runtime `{Binding}`, no business logic in `.xaml.cs`). It MUST use `DevWinUI` only from the package already referenced; no new dependency is added.

## Dialog Design

Confirmed with the user, and verified against the installed DevWinUI 11.2.0 on Windows App SDK 2.7.0 (`net10.0-windows10.0.22621.0`):

- **Surface**: `dev:WindowedContentDialog`, resizable and window-styled, wide enough for the tick list beside the pending label column. Its own close button reads `Cancel` while rows are unsaved and `Close` once the labels are written.
- **Counts and state**: a header line showing how many rows are still available, how many master labels are pending, and one state line — a tone glyph plus the last outcome, replaced by `dev:LoadingIndicator` while a save runs.
- **Filters**: a part-number search box and a From/To date range above the two panels. The search box suggests part numbers as the operator types, drawn from the live queue and the archive for the selected range together, plus any row already listed. The range starts as the span the caller supplied and `Clear filter` restores it. `Load rows` asks the calling module for archived rows for the selected range and part, then merges them in without duplicating a row already listed. The dialog never says which table the rows came from.
- **Selection**: one `dev:CheckBoxWithDescriptionControl` per source row, tinted while ticked. The heading names the load number and part; the description line carries quantity, lot, and location. `Add Master Label` consumes the ticked rows and clears their ticks.
- **Pending labels**: one card per pending master label, with an accent rule, the label title, the computed total in large type, the source row count, the lots, the distinct parts and PO numbers, and a remove action. The amount is shown read-only: it is never an input and there is no control that can change it.
- **Multi-line label**: one line per distinct part and PO pair, each line carrying the pair's summed quantity rounded up; quantities and the grand total both print rounded up. The `Label Created on` date is today's date.
- **No payload preview**: totals only. The `|` and newline strings are written to storage for LabelView and are not surfaced in the dialog.
- **Save & Print**: `dev:ProgressButton` with `dev:LoadingIndicator` while writing rows and launching LabelView, and `dev:Growl` for the success or failure toast. When no master label file is configured, the toast carries a button that asks for the module's own label path settings page, which is where the master label file sits beside the other label files; the module opens that page once the dialog closes.

## Key Entities

- **Master Label** *(new)*: one saved summary of a set of selected label rows. Carries module, operator identity, work date, PO number, part number, location, piece quantity, source row count, the `|`-separated lot string, the newline-separated per-row data, a label index, and creation metadata. It has no relationship to a history table; it stands alone for LabelView to read.
- **Label Source Row** *(existing)*: a row in a module's current label data table that the operator can select. Contributes its load number, weight quantity, heat lot number, and initial location, plus its PO, part, and location, to the master label it is assigned to.
- **Pending Master Label**: the in-dialog, unsaved form of a master label. Exists only until the operator confirms or cancels, and is never written to storage on its own.
- **Operator** *(existing)*: the signed-in user whose rows are listed, whose master labels are readable and clearable, and whose user-scoped master label path setting is used.
- **Master Label Path Setting** *(new, per module)*: the location of the module's master label file, held at user scope with a system-level fallback.

## Success Criteria

### Measurable Outcomes

- **SC-001**: An operator can produce five master labels of 192 pieces from twenty rows of 48 pieces in one dialog session, with no manual database work.
- **SC-002**: Every saved master label's piece quantity equals the sum of its selected rows' `WeightQuantity`, checked across all rows in the verification scenario.
- **SC-003**: No source row appears in more than one master label, checked across the whole twenty-row example.
- **SC-004**: After an ordinary clear, 100 percent of that operator's master labels for the module are gone and 100 percent of other operators' rows for that module remain.
- **SC-005**: After a clear-everything, 100 percent of master labels for that module are gone, for every operator, and other modules are untouched.
- **SC-006**: A master label path saved on a module's settings page reads back identically after reopening the page, for all three modules.
- **SC-007**: Creating one master label after opening the dialog takes at most three operator actions: select rows, press `Add Master Label`, confirm.
- **SC-008**: Exactly one master label dialog exists in the codebase, and all three modules open that same one.
- **SC-009**: Confirming master labels opens the module's configured master label file in LabelView in the same session, or reports clearly that the file is not configured.
- **SC-010**: All unit tests for master label building, the dialog's decisions, and clearing pass in the project's unit test run.

## Non-goals

- Reprinting or browsing saved master labels after the session, from a history screen or saved-data view.
- Editing or deleting an individual saved master label. (Removing a *pending*, unsaved master label before `Save & Print` is in scope; see FR-028.)
- Automatic grouping of rows into master labels. The operator always selects, and only the selection becomes a master label.
- Building master labels from history or saved label tables.
- Any change to the output or behaviour of the existing `Print Label` and `Print Mini Label` actions.
- Writing anything to the Infor Visual SQL Server database.
- Adding a new third-party dependency.
- Any file, CSV, or JSON persistence of master label data.

## Change-level rules

- Shared contracts, models, service, and data access for master labels live in `Module_Core`; the shared dialog view and its view model live in `Module_Shared`; the three modules only supply their rows, their resolved master label path, and the action that opens the dialog.
- The layering is view to view model to service to data access to database. A view model never calls data access directly, and no business logic lives in `.xaml.cs`.
- Bindings use `x:Bind` only.
- Data access objects are instance based and return `Model_Dao_Result` or `Model_Dao_Result<T>`.
- New services are registered in `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`, never in `App.xaml.cs`.
- The repo's convention guardrails hold: type-ramp font sizes, the spacing ladder (no 20 or 28), theme resources only, file-scoped namespaces, `_camelCase` and `s_camelCase` names, `Async` suffixes, and no `async void` in view models.
- Unit tests use xUnit and FluentAssertions, are named `MethodName_ShouldResult_WhenCondition`, and prefix test data with `TEST-`.
- The change stays on the working tree of `019-master-label-print`; nothing is committed or pushed.

## Verification plan

1. Build the application solution and the test project, and run the unit test suite filtered to `Tests.Unit.`. All three must be clean.
2. Run the worked example in a module: enter or seed twenty rows of 48 pieces, open the dialog, build five master labels of four rows, confirm, and check five saved master labels at 192 pieces with indices 1 to 5.
3. Check the saved rows hold the expected `|`-separated lot string and the newline-separated per-row records in field order `LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation`.
4. Run the ordinary clear as one of two operators and confirm only that operator's master rows disappear; repeat through the clear-everything path and confirm all operators' rows for that module disappear.
5. Set the master path on each of the three settings pages, reopen each page, and confirm the value persists; confirm printing opens that file.
6. Open the Volvo shipment entry view and confirm no mini label button, a working `Print Label`, and a `Print Master Label` that opens the shared dialog.
7. Update the change log for every module touched and the label view user label buttons architecture instructions.

## Assumptions

- The requested table is named `master_label_data` and takes the next free numeric prefix in the schema folder, `53`, because `52` is the highest in use.
- The three system-scoped fallback settings follow the existing naming pattern and become `Receiving.Labels.MasterReceivingLabelPath`, `Dunnage.Labels.MasterDunnageLabelPath`, and `Volvo.Labels.MasterVolvoLabelPath`.
- The user-scoped key is `MasterLabelPath` inside each module's existing user label settings group, matching how the label and mini label keys are grouped.
- The brief names `volvo_label_data` as Volvo's source table, but that table holds shipment headers, not per-row label lines; the row-level Volvo label queue with part number, quantity, and skid numbering is `volvo_generated_label_data`. Plan should use whichever Volvo table actually carries the four per-row fields, and keep the four-field record contract either way.
- Volvo rows do not carry a heat lot or an initial location. Where a field does not exist for a module, the record keeps its position with an empty value so the field order stays fixed.
- The named shared path resolver `IService_SettingsLabelPathResolver` was not found in `Module_Settings.Core`; plan should create it, or adapt the closest existing shared resolver, while preserving the footer-then-user-then-system order.
- The existing role check behind each module's clear-everything path is reused unchanged. Receiving passes `clearAllRows` and Volvo passes `ClearAllRows`; Dunnage's equivalent flag is reused as-is.
- The master label dialog is modal, opened from the action area, and closing it without confirming discards pending master labels.
- A source row is identified by its own stored identity, so a row that disappears before confirmation cannot be silently replaced by a different row.
- Lot and record separators are literal `|` and newline. Values containing those characters are passed through unchanged rather than escaped, because the confirmed input domain is lot numbers and locations, and the reader is a LabelView formula that splits on the separators.
- The label index counts from 1 within each dialog session, independent of master labels saved by earlier sessions.
- "Date" on a master label is the work date of the source rows, not the moment the label was saved; creation time is recorded separately.

## Verbatim Constraints

- Button text: `Print Master Label`, `Print Label`, `Print Mini Label`.
- Views that carry the action row: `Module_Receiving/Views/View_Receiving_Workflow.xaml`, `Module_Dunnage/Views/View_Dunnage_WorkflowView.xaml`, `Module_Volvo/Views/View_Volvo_ShipmentEntry.xaml`.
- Volvo removal target: the `Print Mini Label` button and its `OpenMiniVolvoLabelCommand` binding, while `Print Label` stays.
- Source tables: `receiving_label_data`, `dunnage_label_data`, `volvo_label_data`.
- Source row quantity field: `WeightQuantity`.
- Field separator inside a record and between lot numbers: `|`.
- Record separator between source rows: a newline.
- Per-row field order: `LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation`.
- New table: `master_label_data` in the `mtm_receiving_application` schema.
- Schema file location: `Database/Database_Deployment/Sql_Files/Schemas/`.
- Stored procedure location: `Database/Database_Deployment/Sql_Files/StoredProcedures/`, with a new `Master` folder allowed.
- User-scoped setting key: `MasterLabelPath` under `Receiving.UserLabels`, `Dunnage.UserLabels`, and `Volvo.UserLabels`.
- System-scoped fallback location: `Module_Settings.Core/Defaults/settings.manifest.json`.
- Settings pages that gain the `Master Label` field with Browse: `Module_Settings.Receiving`, `Module_Settings.Dunnage`, `Module_Settings.Volvo`.
- Path resolver name from the brief: `IService_SettingsLabelPathResolver` in `Module_Settings.Core`.
- Service registration file: `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`.
- Result types: `Model_Dao_Result`, `Model_Dao_Result<T>`.
- Clear flags already in use: `clearAllRows` (Receiving) and `ClearAllRows` (Volvo).
- Settings dialog entry: `Clear Label Data`.
- Change log to update: `Documentation/Changes-and-Decisions/Change-Log.md`.
- Architecture instructions to update: `.github/instructions/architecture/labelview-mainwindow-user-label-buttons.instructions.md`.
- Build and test commands: `dotnet build MTM_Receiving_Application.slnx`, `dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`, `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Tests.Unit."`.
- Test naming and data conventions: `MethodName_ShouldResult_WhenCondition`, data prefixed `TEST-`.
- Worked example numbers: 20 bundles at 48 pieces, 960 pieces, 5 skids, 5 master labels at 192 pieces.
- Dialog surface: `DevWinUI.WindowedContentDialog` (`xmlns:dev="using:DevWinUI"`, package already referenced, version 11.2.0 on WASDK 2.7.0, `net10.0-windows10.0.22621.0`).
- Row selection control: `DevWinUI.CheckBoxWithDescriptionControl`, one per source row; no `DataGrid`.
- Pending label control: `DevWinUI.Card`, one per pending master label, each with a remove action.
- Save action: `DevWinUI.ProgressButton` labelled `Save & Print`, with `DevWinUI.LoadingIndicator` while working and `DevWinUI.Growl` for the result toast.
- Piece quantity is a computed sum of `WeightQuantity`, displayed read-only; it is never an editable field.
- The dialog shows totals only; it never renders the `|` lot string or the newline per-row text.
- Master label identity for one label: PO number, part number, location, operator, and date — every row in a label shares them.
