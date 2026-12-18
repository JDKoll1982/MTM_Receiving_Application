# Feature input: Exhaustive Reporting workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit only `Module_Reporting` and document every implemented user-facing reporting workflow.

## Requirements

1. Inspect every report surface, report selection, filter, search, date range, grouping, preview, export/save/print option, dialog, command, service, DAO, stored procedure, and generated file path.
2. Treat preview, export, save, and print as distinct outcomes when their user steps or effects differ.
3. Determine exactly which reports and parameters are implemented. Do not invent reports or infer report semantics from filenames alone.
4. Trace controls to source and database objects. Keep MySQL writes behind stored procedures and Infor Visual read-only.
5. Define safe local test output paths. Never export sensitive production-derived data to Git or public storage.
6. Create one workflow document, screenshot plan, and image directory for every materially distinct report task.
7. Update shared workflow inventory, module matrix, traceability, and audit history. Repeat independent passes until all report controls and workflows are accounted for.
8. Do not generate reports, capture final screenshots, or create How-To PDFs during Session 1.
9. If Companion marks this feature `oversized`, split by independently useful report family before planning.

## Acceptance

Every implemented Reporting workflow has source-backed navigation, inputs, expected output, data dependencies, error paths, test values, and screenshot requirements.
