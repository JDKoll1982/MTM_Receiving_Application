# Feature input: Reporting and Volvo settings workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit only `Module_Settings.Reporting` and `Module_Settings.Volvo` (verify exact current paths first).

## Requirements

1. Inspect all settings views, dialogs, ViewModels, commands, services, DAOs, database persistence, and navigation.
2. Document only implemented user actions and variations, including profile management, save/load/reset/default, validation, or output configuration where present.
3. Determine persistence scope and trace setting consumers in Reporting and Volvo workflows.
4. Record exact values and dependencies in the central test-value inventory backlog. Capture original values required for final restoration.
5. Assign stable workflow IDs and create a separate workflow doc and screenshot plan for each distinct settings task.
6. Update coverage and traceability. Perform independent UI-first and source-first passes until complete.
7. Do not change production settings or execute business workflows.
8. If Companion marks this feature `oversized`, split by module before planning.

## Acceptance

All Reporting and Volvo settings tasks are source-traced, with persistence scope, validation, downstream consumers, prerequisites, expected results, and screenshot plans.
