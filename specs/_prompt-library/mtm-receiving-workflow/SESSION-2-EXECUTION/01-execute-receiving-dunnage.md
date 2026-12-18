# Session 2 execution batch: Receiving and Dunnage

Read `../00-SHARED-CONTEXT.md`, `00-SESSION-2-READINESS.md`, and the final workflow inventory. Run readiness first. Execute every not-yet-executed workflow assigned to `Module_Receiving` and `Module_Dunnage`. The inventory is authoritative; this prompt's module names are a starting grouping, not a limit on newly discovered work.

## Mandatory JSON-driven PDF production

For each completed workflow, create/update the workflow-local `guide.json` and section JSON files (`01-overview.json`, `02-procedure.json`, `03-completion.json`). Follow `PDF-GUIDE-SYSTEM/STYLE-GUIDE.md`; do not add a standalone `02 / EXAMPLE VALUES` section. Compile each section independently, assemble the combined guide, render every page to PNG, and inspect every page. Correct wording in JSON and layout/image defects in the source builder or assets, then rebuild and rerender. Follow `PDF-GUIDE-SYSTEM/QA-AND-RENDER-REVIEW.md` and create a `PDF-Review-Record.md`. A PDF is not complete just because the build command succeeded.

## Execution protocol

1. Verify effective MySQL target is `mtm_receiving_application_test` before opening the app.
2. Restore the protected baseline at the start of this suite. Confirm the restore target immediately before the operation.
3. Prepare only the exact fixture values listed in `Test-Run-Values.json`. Use existing clone data for read-only search/lookup scenarios. Use dedicated synthetic `TEST-` records for create/update/delete and destructive cases.
4. Execute one workflow at a time using the exact `Workflow.md` steps and verified WinApp MCP tools. Do not improvise input values or skip a failed step.
5. Wait for and assert every meaningful UI transition. Verify expected database effects using test-only queries or supported stored-procedure behavior. Do not write raw SQL from C#.
6. Capture each planned screenshot from the actual running UI after state verification. Redact or avoid sensitive production-derived data. Keep screenshots in that workflow's `images/` folder.
7. For any workflow that prints, first use the reversible helper to set the appropriate one of the two application printer types to `Microsoft Print to PDF`. Save the output under the workflow's `generated-outputs/` directory. Do not print physically. Preserve generated output when the next suite baseline is restored.
8. Generate one How-To PDF for each completed workflow using the JSON-driven section builder, assembler, and mandatory rendered-page review. Use the actual screenshots and concise user-facing steps. Do not create a guide for an unexecuted workflow or claim unverified behavior.
9. Update workflow status, execution log, screenshot list, generated-output list, and PDF status. Record failures with screenshot and diagnostic evidence.
10. Do not run any workflow belonging to another module group in this batch unless the central inventory identifies a cross-module dependency that must be performed first. Record the dependency and keep the workflow assigned to its owning suite.

## Completion

Verify every Receiving and Dunnage workflow is executed, blocked with a reason, or explicitly classified non-automatable. Confirm each completed workflow has exactly one How-To PDF. Do not perform final restoration yet. Do not touch production MySQL or write to Infor Visual.
