---
applyTo: "MainWindow.xaml,MainWindow.xaml.cs,Module_Settings.*/*.{cs,xaml},Module_*/Services/*UserLabelSettings*.cs,Module_Settings.Core/Data/Dao_SettingsCoreUser.cs,Database/Database_Deployment/Sql_Files/StoredProcedures/Settings/sp_SettingsCore.sql"
description: "MainWindow footer label-button behavior: user-scoped label path persistence, launch flow, edge cases, and extension rules."
---

<!-- 
[DOC-META-START]
- File Name: labelview-mainwindow-user-label-buttons.instructions.md
- Description: MainWindow footer label-button behavior: user-scoped label path persistence, launch flow, edge cases, and extension rules.
- Last Updated: 2026-12-07
- Quick TOC:
  - Line 26: # MainWindow Label Buttons
  - Line 28: ## Purpose
  - Line 32: ## Current Buttons
  - Line 40: ## Persistence Model
  - Line 50: ## User Label Keys
  - Line 62: ## Launch Workflow
  - Line 70: ## Edge Cases
  - Line 84: ## Important Behavior Split
  - Line 92: ## Rules For Adding Dynamic Buttons
  - Line 102: ## File Anchors
- Critical Notes: MainWindow footer buttons use user-scoped settings_personal keys; do not assume the same storage keys as system-scoped workflow commands.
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
  - keys: ReceivingLabelPath, MiniReceivingLabelPath
- Dunnage:
  - category: Dunnage.UserLabels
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
4. Launch through Windows shell via Service_LabelViewLauncher.LaunchLabelAsync.
5. Show success status.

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

## Important Behavior Split

- MainWindow footer buttons use user-scoped keys (Receiving.UserLabels, Dunnage.UserLabels, Volvo.UserLabels).
- Some workflow-level open-label commands still read system-scoped keys (Receiving.Labels.*, Dunnage.Labels.*, Volvo.Labels.*) through IService_*Settings. No UI writes those keys, so they resolve to the empty default.
- `IService_ReceivingLabelPathResolver` is the one place that decides which receiving label file to open: the operator's `receiving` button path from `Core.LabelView.MainWindowButtons`, then `Receiving.UserLabels/ReceivingLabelPath`, then the system-scoped key as a legacy fallback. A path that is not an existing `.lbl` file falls through to the next store.
- The Reprint Labels page and the Receiving finish page both call that resolver. The finish page's optional `Print Labels` button appears only once the save has queued labels.
- Do not assume both surfaces read the same storage keys.

## Rules For Adding Dynamic Buttons

- Keep launch path centralized in MainWindow OpenLabelAsync or an extracted shared launcher facade.
- Persist per-user button config in settings_personal (user scope), not system scope.
- Store only normalized absolute file path strings; validate on save and before launch.
- Keep per-button metadata minimal: id, display name, icon key, category, setting_key.
- Reuse existing module label settings pages or add a unified label-button settings page.
- Never bypass services from UI; keep View -> service -> DAO flow.
- Use stored procedures only for MySQL settings writes.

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