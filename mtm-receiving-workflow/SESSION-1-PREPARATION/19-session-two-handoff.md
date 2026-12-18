# Feature input: Create the Session 2 workflow execution handoff

Read `../00-SHARED-CONTEXT.md` and all completed Session 1 deliverables. This feature creates a durable handoff only. It does not execute any workflow.

## Outcome
Create one ready-to-paste prompt for a new AI session that consumes the completed inventories and automation infrastructure to execute all workflows and generate How-To PDFs.

## Requirements

1. Create or update `docs/user-guides/automation/Workflow-Execution-Session-Prompt.md` in the location established by the documentation contract.
2. Direct the new session to begin with `SESSION-2-EXECUTION/00-SESSION-2-READINESS.md` in the prompt library and verify the checked-out repository state.
3. List exact paths to the master workflow inventory, module matrix, traceability matrix, all `Workflow.md` files, `Test-Run-Values.md`, `Test-Run-Values.json`, protected baseline manifest, WinApp instructions, printer setting map, and suite map.
4. Require exact test server/database verification before app startup, before every destructive setup, and before every baseline restore. Fail closed if not `mtm_receiving_application_test`.
5. Assign every discovered workflow exactly once to a suite. Do not restrict the run to the example module groups; include any additional modules found by audit.
6. Use existing cloned records for read-only scenarios and dedicated synthetic `TEST-` fixtures for mutations.
7. Restore the protected baseline between suites and once at the end. Preserve files/screenshots/PDFs.
8. Execute the actual running WinUI application through the verified WinApp MCP tools. Verify UI transitions and database outcomes.
9. Route the two application printer-type settings to Microsoft Print to PDF for print workflows. Save generated print PDFs separately. Never print physically.
10. Generate one How-To PDF per workflow that was actually executed and verified. Mark blocked or non-automatable workflows honestly. Do not invent steps or fabricate screenshots.
11. Track execution and documentation status separately. Preserve failure evidence and provide a coverage report.
12. Make final restoration mandatory and ordered after every workflow, screenshot, generated print PDF, How-To PDF, and final review: close the app; restore test baseline; restore both original app printer settings; restore all original local application configuration so it targets `mtm_receiving_application`; verify the configured name without connecting to or launching against production; verify Infor Visual remains unchanged/read-only.
13. Prohibit committing backups, secrets, credentials, sensitive screenshots, or production dumps.

## Acceptance

A new AI session can execute from the documented inventories without rediscovering workflows, inventing values, or guessing automation behavior. The final configuration restoration cannot be skipped or moved earlier.
