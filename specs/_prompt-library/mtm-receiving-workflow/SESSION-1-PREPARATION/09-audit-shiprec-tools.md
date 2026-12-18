# Feature input: Exhaustive ShipRec Tools workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit only `Module_ShipRec_Tools` and document its real user-facing shipping/receiving utility workflows.

## Requirements

1. Inspect all tool screens, controls, menus, dialogs, commands, services, DAOs, stored procedures, file operations, and related navigation.
2. Inventory each actual user goal and material variation. Include validation, search/filter, import/export, confirmations, error and recovery paths when implemented.
3. Trace actionable controls end-to-end. Record all data effects and external dependencies.
4. Use isolated local files for any later import/export demonstration. Do not use production shares or real external destinations.
5. Keep MySQL writes behind stored procedures and Infor Visual read-only.
6. Assign stable workflow IDs and create one `Workflow.md`, screenshot plan, and image folder per distinct workflow.
7. Update the shared inventory and traceability matrix. Perform independent passes until no new user-accessible workflow is found.
8. Do not execute workflows or capture final screenshots during Session 1.
9. If Companion classifies this feature `oversized`, split it by independent tool/function family before planning.

## Acceptance

All current ShipRec Tools user workflows, data dependencies, external effects, expected results, errors, and screenshot plans are documented from source evidence.
