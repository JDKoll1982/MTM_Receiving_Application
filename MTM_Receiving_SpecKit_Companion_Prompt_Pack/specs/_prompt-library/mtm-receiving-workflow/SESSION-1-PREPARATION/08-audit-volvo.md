# Feature input: Exhaustive Volvo workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit only the current `Module_Volvo` user-facing behavior.

## Requirements

1. Inspect every view, dialog, ViewModel, command, service, DAO, database object, settings dependency, navigation path, and external read used by the module.
2. Identify actual user goals, alternate paths, input rules, filters, confirmations, errors, and recovery behavior. Do not infer functionality from module names or historical docs.
3. Trace every actionable control to its end-to-end implementation and expected visible result. Identify all MySQL reads/writes and read-only external queries.
4. Keep MySQL writes behind stored procedures and Infor Visual read-only.
5. Assign stable workflow IDs. Create one workflow document, screenshot plan, and image directory per distinct workflow.
6. Update module coverage, master inventory, control traceability, and audit history. Repeat independent discovery passes until no new workflow appears.
7. Do not execute business workflows or capture final screenshots during Session 1.
8. If Companion marks this feature `oversized`, split by independent Volvo workflow families before planning.

## Acceptance

Every current Volvo workflow is source-traced and has prerequisites, test-data references or explicit blockers, expected results, and screenshot instructions.
