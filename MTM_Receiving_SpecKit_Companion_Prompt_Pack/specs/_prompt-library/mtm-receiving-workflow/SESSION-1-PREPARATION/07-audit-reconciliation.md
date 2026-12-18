# Feature input: Exhaustive Reconciliation / Receiving Validator workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit only `Module_Reconciliation` and capture its actual current Receiving Validator workflows.

## Requirements

1. Inspect the complete UI and code paths for day selection, previous/next active day navigation, line listing/grouping, outcome filters, detail review, proposed destination, accept/change/skip, Needs Attention, empty states, and every additional action that actually exists.
2. Do not assume the module is a generic inventory reconciliation screen. Use current code and XAML to determine its behavior.
3. Trace each action through ViewModel, services, DAO, MySQL stored procedure, and read-only Infor Visual query. Clearly distinguish preview from any operation that commits a change.
4. Verify the conditions under which a line becomes writable. Document quantity/evidence checks and all blocked or attention outcomes from actual code.
5. Infor Visual SQL Server must remain read-only. Do not execute any uncertain procedure or query with possible side effects.
6. Assign a stable workflow ID and create a dedicated `Workflow.md`, screenshot plan, and `images/` directory for every materially distinct user goal/variation.
7. Add all controls to traceability and update the shared module/workflow matrices and audit history. Perform UI-first and code-first independent passes until no new workflow is found.
8. Do not preview/accept/commit actual business transactions in Session 1. Do not capture final screenshots.
9. If Companion marks this feature `oversized`, split day navigation, review/commit, and attention workflows into separate specs before planning.

## Acceptance

All current Receiving Validator workflows are documented with exact source references, safe test prerequisites, proof/commit conditions, expected results, failure cases, and screenshot plans. No Infor Visual write path exists or is introduced.
