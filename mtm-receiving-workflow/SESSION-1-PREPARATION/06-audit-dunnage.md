# Feature input: Exhaustive Dunnage workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit only the current `Module_Dunnage` implementation and document every user-facing workflow.

## Requirements

1. Inspect every Dunnage screen, dialog, ViewModel, command, navigation route, setting dependency, service, DAO, stored procedure, and file/print operation that users can trigger.
2. Inventory each distinct user goal and meaningful variation, including data entry, search, edits, removal, validation, configuration, reports, import/export, and error recovery only where actually implemented.
3. Trace every actionable control to its implementation and final user-visible outcome. Record non-actionable controls and exclusions with reasons.
4. Identify MySQL reads/writes and verify writes use stored procedures. Preserve read-only Infor Visual behavior wherever used.
5. Identify exact data prerequisites, role/settings dependencies, validation rules, and destructive operations from source.
6. Assign stable workflow IDs and create one `Workflow.md`, screenshot plan, and `images/` folder per distinct workflow.
7. Update the shared inventory, module coverage, traceability matrix, and audit history. Perform independent UI-first and source-first passes until no new workflow is discovered.
8. Do not execute workflows or capture final screenshots in Session 1.
9. If Companion marks the feature `oversized`, split by independently testable Dunnage workflow groups before planning.

## Acceptance

Every current Dunnage user-facing workflow has source evidence, prerequisites, expected UI/database outcomes, test-value references or a blocker, and a complete screenshot plan. No workflow is inferred from the module name alone.
