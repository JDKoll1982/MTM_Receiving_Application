---
applyTo: "MainWindow.xaml,MainWindow.xaml.cs,Module_Settings.*/*.{cs,xaml},Module_*/Services/*UserLabelSettings*.cs,Module_Settings.Core/Data/Dao_SettingsCoreUser.cs,Database/Database_Deployment/Sql_Files/StoredProcedures/Settings/sp_SettingsCore.sql"
description: "MainWindow footer label-button behavior: user-scoped label path persistence, launch flow, edge cases, and extension rules."
---

<!-- 
[DOC-META-START]
- File Name: labelview-mainwindow-user-label-buttons.instructions.md
- Description: MainWindow footer label-button behavior: user-scoped label path persistence, launch flow, edge cases, and extension rules.
- Last Updated: 2026-12-10
- Quick TOC:
  - Line 26: # MainWindow Label Buttons
  - Line 31: ## Purpose
  - Line 35: ## Current Buttons
  - Line 47: ## Persistence Model
  - Line 57: ## User Label Keys
  - Line 73: ## Workflow Print Actions
  - Line 85: ## Launch Workflow
  - Line 102: ## Native Printing
  - Line 133: ## Edge Cases
  - Line 153: ## Important Behavior Split
  - Line 162: ## Rules For Adding Dynamic Buttons
  - Line 172: ## Master Labels
  - Line 187: ## File Anchors
- Critical Notes: MainWindow footer buttons use user-scoped settings_personal keys; do not assume the same storage keys as system-scoped workflow commands. Every print goes through one control and one preview window; there is no Shift-click, no WinForms preview helper and no label overlay.
[DOC-META-END]
-->

# MainWindow Label Buttons

## Purpose

Keep the footer label-button feature consistent while adding future user-defined buttons.

## Current Buttons

- MainWindow footer ships 5 buttons: Receiving, Mini Receiving, Dunnage, Mini Dunnage Label, Volvo.
- Those five can be relabelled and pointed at a different `.lbl`, but they cannot be deleted:
  `Service_SettingsUserLabelButtons.IsRequiredButton` matches them by id or by label, and both the
  LabelView settings page and the footer context menu refuse the delete.
- Click handlers are in MainWindow.xaml.cs and all route through OpenLabelAsync.
- Each action module also shows `Print Master Label` in its end-of-workflow area, and Volvo's row also carries `Print Label` bound to `OpenVolvoLabelCommand`. Volvo has no mini label.
- The footer renders the enabled buttons in rows of four; the row count comes from the
  system-scoped setting `Core.LabelView.MainWindowButtonRows` (1-3, default 1).
- When the paging arrows are visible, the current page number sits between them.

## Persistence Model

- Label paths used by MainWindow are user-scoped settings in MySQL settings_personal.
- Read/write stack:
  - MainWindow -> IService_*UserLabelSettings -> Dao_SettingsCoreUser
  - DAO uses stored procedures:
    - sp_SettingsCore_User_GetByKey
    - sp_SettingsCore_User_Upsert
- Upsert key is (user_id, category, setting_key).

## User Label Keys

- Receiving:
  - category: Receiving.UserLabels
  - keys: ReceivingLabelPath, MiniReceivingLabelPath, MasterLabelPath
- Dunnage:
  - category: Dunnage.UserLabels
  - keys: DunnageLabelPath, MasterLabelPath
- Volvo:
  - category: Volvo.UserLabels
  - keys: VolvoLabelPath, MasterLabelPath
  - keys: DunnageLabelPath, MiniDunnageLabelPath
- Volvo:
  - category: Volvo.UserLabels
  - keys: VolvoLabelPath, MiniVolvoLabelPath

## Workflow Print Actions

Each workflow end offers two buttons, `Print Label` and `Print Mini Label`. Both resolve through
`IService_SettingsLabelPathResolver.ResolveAsync(Model_LabelPathSource)`, in this order:

1. the operator's footer button (matched by id, or by label when the button has a generated id),
2. the user-scoped key above,
3. the system-scoped fallback (`Receiving.Labels.*`, `Dunnage.Labels.*`, `Volvo.Labels.*`).

A store whose value is not an existing `.lbl` file falls through to the next one. When nothing
resolves, the command opens the LabelView settings page instead of failing silently.

## Launch Workflow

1. Validate LabelView executable via IService_LabelViewLauncher.ResolveExecutablePathAsync.
2. Get user label path from the module user-label service.
3. Validate label path exists and has .lbl extension.
4. Open the file through the Windows shell via
   `Service_LabelViewLauncher.LaunchOrFocusLabelAsync`. This is deliberately identical to the
   MainWindow footer buttons: LabelView 2022 runs one instance and shows one label at a time, so the
   shell raises that window and switches it to the requested label. Never walk LabelView's windows
   with user32 calls to restore or raise them — doing that closed LabelView outright.
5. Show success status.

LABELVIEW 2022 on the shop machines is a single-instance program: launching it again hands the file to
the running copy, which loads that label into its one window and exits the new process. Opening a
second label therefore replaces the label on screen rather than adding a window, and opening the label
that is already showing just raises it.

## Native Printing

Every label and every report now prints from the application through **one** control
(`Control_Shared_PrintControl`) and **one** preview window
(`View_Shared_PrintPreviewWindow`). There is no Shift-click, no separate print button beside the
control, and no WinForms print-preview helper: `Helper_PrintPreview`, `Helper_PrintDialog` as a
preview path and the receiving label overlay are all gone.

| Piece | Where | What it does |
| --- | --- | --- |
| The control | `Module_Shared/Views/Controls/Control_Shared_PrintControl.xaml` | The ordinary print, the preview, the surface's own actions, the label file a label still offers, `Ctrl+P`, and the one result strip. |
| The preview | `Module_Shared/Views/View_Shared_PrintPreviewWindow.xaml` | The pages the printer will receive, the printer, colour, range, orientation, the table shaping a table job gets, and the outcome once the job is spooled. |
| The launcher | `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs` | Renders the pages under a `PreviewPrintController`, then sends the same document under a `StandardPrintController`. |

- **Setups are per print type, not per label.** There are three print types — `normal labels`,
  `mini labels` and `normal print paper` — and `IService_SharedPrintSettings` keeps one setup per print
  type per operator, with a local JSON mirror carrying `SavedAt` so each PC remembers the last one used.
  `IService_LabelPrintSettings` survives only as a label-key-to-print-type face over that one store.
- **The job decides the paper, the print type decides the rest.** A document may state that it reads
  best in landscape; that preference applies only when nothing is saved for the print type, because the
  operator's own saved setup always wins.
- **A tagged part's lot symbol is part of the label**, not a second pass. `Model_ReceivingLabelContent`
  carries the shape, fill colour and caption, and `Model_LabelLotMarkElement` draws the circle in the
  tag's free gutter. The label overlay, its cut-out card sheet and its two print settings were removed
  with spec `020-unified-print-preview`; do not reintroduce them.
- Each page is fitted into the printer's live printable area — shrunk only as far as needed, centred,
  never enlarged — because the design reaches the paper's edge and every printer has an unmarkable one.
- The finish page prints only the labels the receipt that was just saved created. The save clears the
  session, so the labels are held before the save and printed from that snapshot; a press while the
  loads are still unsaved saves first.
- The reprint page prints only the tags its own reprint queued, filtered on the load ids it recorded, so
  another operator's pending tags are never printed. The Volvo page prints the signed-in operator's
  queued tags, because the re-queue procedure mints fresh row ids that cannot be traced back.
- `Print again` repeats the retained job with the setup it used; it never rebuilds from the queue. The
  single-label replacement prints exactly one page of the retained job.
- A preview needs a window handle: the view sets `GetWindowHandle` on its view model, and the view model
  passes it to the service. Never resolve a window inside a service.

## Edge Cases

- No active user session:
  - Get returns empty string.
  - Save is skipped.
  - Service logs warning.
- Missing or invalid LabelView executable:
  - Redirect to View_Settings_LabelViewExecutable.
- Missing/invalid .lbl path:
  - Redirect to module-specific label-path settings page.
- Launch failure after validation:
  - Error handler is invoked with DAO result.
- Empty path is allowed in settings pages; runtime open then redirects to settings.
- The label is already open in LabelView:
  - Opening the file through the shell raises the window and switches it to that label, because
    LabelView runs one instance with one visible label. Nothing in the app inspects or raises that
    window itself.

## Important Behavior Split

- MainWindow footer buttons use user-scoped keys (Receiving.UserLabels, Dunnage.UserLabels, Volvo.UserLabels).
- Some workflow-level open-label commands still read system-scoped keys (Receiving.Labels.*, Dunnage.Labels.*, Volvo.Labels.*) through IService_*Settings. No UI writes those keys, so they resolve to the empty default.
- `IService_ReceivingLabelPathResolver` is the one place that decides which receiving label file to open: the operator's `receiving` button path from `Core.LabelView.MainWindowButtons`, then `Receiving.UserLabels/ReceivingLabelPath`, then the system-scoped key as a legacy fallback. A path that is not an existing `.lbl` file falls through to the next store.
- The Reprint Labels page and the Receiving finish page both call that resolver. The finish page's optional `Print Labels` button appears only once the save has queued labels.
- Every end-of-workflow label button opens its label through `LaunchOrFocusLabelAsync`, which is the
  same shell launch the MainWindow footer buttons use: the Receiving finish page, the Dunnage workflow,
  Volvo shipment entry, the shared master-label dialog and the Reprint Labels page. They used to try to
  raise LabelView's window themselves; that closed LabelView, so it was removed.
- Do not assume both surfaces read the same storage keys.

## Rules For Adding Dynamic Buttons

- Keep launch path centralized in MainWindow OpenLabelAsync or an extracted shared launcher facade.
- Persist per-user button config in settings_personal (user scope), not system scope.
- Store only normalized absolute file path strings; validate on save and before launch.
- Keep per-button metadata minimal: id, display name, icon key, category, setting_key.
- Reuse existing module label settings pages or add a unified label-button settings page.
- Never bypass services from UI; keep View -> service -> DAO flow.
- Use stored procedures only for MySQL settings writes.

## Master Labels

- A master label combines several of an operator's current label rows into one printed label. It is built in the shared `View_Shared_MasterLabelDialog` and stored in `master_label_data`, which LabelView 2022 reads directly over ODBC.
- The table has plain queryable columns only: no JSON, no blob, no foreign key, and no history table. Its column names and meanings are a published contract, so a rename is a breaking change to a printed label.
- Two payload separators are fixed because LabelView splits on them:
  - `lot_numbers`: one entry per row in selection order, joined with `|`. An empty lot leaves an empty entry.
  - `row_data`: one record per row in selection order, joined with a newline and no trailing newline. Each record is `LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation`.
- Separator substitution: before joining, each value is trimmed and any literal `|`, carriage return or line feed inside it becomes one space, so a value can never split a record or a field. Commas are left alone because they are not separators.
- Quantity text is written with invariant culture and `0.##`, so `48` stays `48` and `48.5` stays `48.5`. A locale decimal comma would break the field split.
- Piece quantity is never operator-entered. It is exactly the sum of the selected rows' `WeightQuantity`, shown as a computed total on the pending card, and the dialog never renders the pipe lot string or the newline row text.
- Writes go through `sp_MasterLabelData_Insert`; reads through `sp_MasterLabelData_GetByOperator`; clearing through `sp_MasterLabelData_ClearByOperator`. A multi-label save is one connection and one transaction.
- Path order for the master label file: settings-page footer button, then the user-scoped `MasterLabelPath`, then the system-scoped fallback (`Receiving.Labels.MasterReceivingLabelPath`, `Dunnage.Labels.MasterDunnageLabelPath`, `Volvo.Labels.MasterVolvoLabelPath`). An empty result still saves the rows and reports that the file is not configured.
- The footer tier must be a master-specific button id (`receiving-master`, `dunnage-master`, `volvo-master`), never the ordinary `receiving` / `dunnage` / `volvo` id: those footer buttons hold the normal Print Label file, so reusing them would print the wrong label. `Helper_MasterLabelPathRequest` in `Module_Settings.Core` builds the request so the three modules cannot drift.
- Clearing a module's label data also clears that module's master labels: the operator's own rows for the ordinary clear, and every operator's for the clear-everything form. Each module's existing authorization gate runs first and is unchanged.

## File Anchors

- MainWindow launch handlers: MainWindow.xaml.cs
- Label launcher + validation: Module_Core/Services/Service_LabelViewLauncher.cs
- User label services:
  - Module_Receiving/Services/Service_ReceivingUserLabelSettings.cs
  - Module_Dunnage/Services/Service_DunnageUserLabelSettings.cs
  - Module_Volvo/Services/Service_VolvoUserLabelSettings.cs
  - Shared receiving label path resolution: Module_Receiving/Services/Service_ReceivingLabelPathResolver.cs
- DAO + SQL procedures:
  - Module_Settings.Core/Data/Dao_SettingsCoreUser.cs
  - Database/Database_Deployment/Sql_Files/StoredProcedures/Settings/sp_SettingsCore.sql
- Master label:
  - Module_Core/Data/Dao_MasterLabelData.cs
  - Module_Core/Helpers/Master/Helper_MasterLabelPayload.cs
  - Module_Shared/Views/View_Shared_MasterLabelDialog.xaml
  - Module_Settings.Core/Services/Service_SettingsLabelPathResolver.cs
  - Database/Database_Deployment/Sql_Files/Schemas/53_Table_master_label_data.sql
  - Database/Database_Deployment/Sql_Files/StoredProcedures/Master/
