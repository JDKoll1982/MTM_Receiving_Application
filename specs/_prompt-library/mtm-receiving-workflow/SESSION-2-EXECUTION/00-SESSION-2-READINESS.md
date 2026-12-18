# Session 2: Preflight and readiness gate

Read `../00-SHARED-CONTEXT.md` and `docs/user-guides/automation/Workflow-Execution-Session-Prompt.md` first. This is a new execution session, separate from Session 1.

Do not execute any business workflow until all checks below pass.

Read `docs/user-guides/pdf-system/README.md`, `PRODUCTION-RUNBOOK.md`, `STYLE-GUIDE.md`, `DESIGN-SPEC.md`, and `QA-AND-RENDER-REVIEW.md` (or the exact canonical equivalent recorded by Session 1). Confirm the section builder, assembler, validator, renderer, and quality-check scripts are installed and pass their tests before generating any How-To guide.

## Required preflight

1. Read the completed workflow inventory, module coverage matrix, UI-control traceability, every relevant `Workflow.md`, `Test-Run-Values.md`, `Test-Run-Values.json`, suite map, baseline manifest, WinApp MCP reference, and printer-setting map.
2. Confirm all Session 1 feature specs are completed/converged and their verification evidence exists. Do not infer readiness from a status label alone.
3. Confirm the protected test baseline exists, its checksum matches the manifest, and the restore procedure targets only `mtm_receiving_application_test`.
4. Resolve the application's effective MySQL server and database. The database must be exactly `mtm_receiving_application_test`. Check fallback behavior as well. Fail closed if not exact.
5. Confirm the original app configuration backup exists outside the repo and is available for final restoration. Do not restore it now.
6. Verify Infor Visual uses its existing read-only connection. Do not write to it.
7. Verify the WinApp MCP server is running and inspect current tool schemas. Follow the installed `winapp-ui-automation` skill.
8. Verify Microsoft Print to PDF is available. Identify both app-level printer-type settings and confirm the save/restore helper can change them without altering the Windows default printer.
9. Confirm safe screenshot redaction/cropping practices and isolated output directories.
10. Confirm a test suite plan assigns every discovered workflow to exactly one suite or has an explicit blocked reason. Do not omit modules or additional discovered workflows.
11. Confirm required test values and synthetic fixtures are documented. Do not invent values.
12. Inspect the current Git working tree and preserve user changes. Ensure backups, connection secrets, database dumps, and sensitive output are not staged.

## Stop conditions

Stop and report if the database target is wrong or ambiguous, the baseline is missing/corrupt, original configuration cannot be restored, WinApp MCP is unavailable, a printer setting cannot be safely redirected, or any workflow requires a production write or an unapproved external side effect.

## On readiness

Report the test server/database identity without exposing credentials, list the suite order, and state which workflows are blocked before beginning execution. Do not restore production configuration at this point.
