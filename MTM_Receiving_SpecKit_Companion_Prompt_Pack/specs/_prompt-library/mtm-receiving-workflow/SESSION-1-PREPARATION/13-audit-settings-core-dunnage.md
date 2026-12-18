# Feature input: Core and Dunnage settings workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit only `Module_Settings.Core` and `Module_Settings.Dunnage` (confirm exact current folder names before proceeding).

## Requirements

1. Inspect all settings pages, profiles, dialogs, controls, ViewModels, commands, services, DAOs, persistence objects, and navigation routes.
2. Inventory implemented tasks such as view/edit/add/duplicate/delete/reorder/load/save/reset/set default/import/export and validation. Do not assume a task exists because it is listed here.
3. Determine persistence scope (global, module, user, machine, profile) from code, not labels.
4. Trace every actionable control to storage and expected visible result. Identify any downstream workflows affected by a setting.
5. Record original settings needed for Session 2 restore. Do not change live/production settings during this audit.
6. Assign stable IDs, create a workflow document and screenshot plan for every distinct settings task, and update the shared matrices.
7. Run an independent screen/control/source review until no settings workflow is missing.
8. If Companion marks the scope `oversized`, split the two settings modules into separate specs.

## Acceptance

All currently implemented Core and Dunnage settings workflows, validation paths, persistence scope, test values, and downstream dependencies are documented.
