# Feature input: Create the Session 2 workflow execution handoff

Read `../00-SHARED-CONTEXT.md`, the full workflow inventories, completed Session 1 deliverables, and `../PDF-GUIDE-SYSTEM/PRODUCTION-RUNBOOK.md`, `STYLE-GUIDE.md`, and `QA-AND-RENDER-REVIEW.md`. This feature creates a durable handoff only. It does not execute any workflow.

## Outcome
Create one ready-to-paste prompt for a new AI session that consumes the completed inventories and automation infrastructure to execute all workflows and generate one reviewed How-To PDF per completed workflow.

## Requirements

1. Create or update `docs/user-guides/automation/Workflow-Execution-Session-Prompt.md` in the location established by the documentation contract.
2. Direct the new session to begin with `SESSION-2-EXECUTION/00-SESSION-2-READINESS.md` in the prompt library and verify the checked-out repository state.
3. List exact paths to the master workflow inventory, module matrix, traceability matrix, all `Workflow.md` files, `Test-Run-Values.md`, `Test-Run-Values.json`, suite map, baseline manifest, WinApp MCP reference, printer-setting map, PDF generation system, schemas, and style/QA references.
4. Require exact test server/database verification before app startup, before every destructive setup, and before every baseline restore. Fail closed if not `mtm_receiving_application_test`.
5. Assign every discovered workflow exactly once to a suite. Do not restrict the run to example module groups; include any additional modules found by audit.
6. Use existing cloned records for lookup/read-only scenarios and dedicated synthetic `TEST-` fixtures for workflows that mutate data.
7. Restore the protected baseline between workflow suites and once at the end. Preserve screenshots, PDFs, and review records.
8. Execute the actual running WinUI application through verified WinApp MCP tools. Verify UI transitions and database outcomes.
9. Route the two application printer-type settings to Microsoft Print to PDF for print workflows. Save generated print PDFs separately. Never print physically.
10. For every completed workflow, create `guide.json` and independently compilable JSON files for overview, procedure, and completion sections. Use only verified workflow details and actual screenshots.
11. Compile each section independently and assemble the final guide with the reusable PDF scripts. Validate JSON and assets before building.
12. Render every page of each assembled PDF to full-size PNGs. Inspect every page individually, compare content to workflow evidence, manually correct wording/layout/image problems in JSON/assets/builder code, rebuild, and rerender until the final release gate passes.
13. Follow `STYLE-GUIDE.md`. Do not create a standalone `02 / EXAMPLE VALUES` section. Place necessary approved values in the specific procedure step or prerequisite. Do not expose sensitive production-derived information.
14. Save a `PDF-Review-Record.md` for every guide. Do not label a draft or blocked guide final. Do not fabricate screenshots or claim unverified success.
15. Track execution and documentation status separately. Preserve failure evidence and provide a coverage report.
16. Make final restoration mandatory and ordered after every workflow, screenshot, generated print PDF, How-To PDF, render review, and final coverage audit: close the app; restore test baseline; restore both original app printer settings; restore original local app configuration to `mtm_receiving_application`; verify the restored configuration statically without connecting to production; verify Infor Visual remains unchanged/read-only.
17. Prohibit committing backups, secrets, credentials, production dumps, and sensitive screenshots.

## Acceptance

A new AI session can execute from the documented inventories without rediscovering workflows or inventing values. Each completed workflow has a JSON-driven, independently compiled, visually reviewed How-To PDF. Final configuration restoration cannot be skipped or moved earlier.
