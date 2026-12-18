# Session 2 execution batch: Reconciliation, Volvo, and ShipRec Tools

Read `../00-SHARED-CONTEXT.md`, `00-SESSION-2-READINESS.md`, and the final workflow inventory. Run readiness first. Execute every not-yet-executed workflow assigned to `Module_Reconciliation`, `Module_Volvo`, and `Module_ShipRec_Tools`, plus any additional workflow explicitly assigned to this batch by the final suite map.

## Mandatory JSON-driven PDF production

For each completed workflow, create/update the workflow-local `guide.json` and section JSON files (`01-overview.json`, `02-procedure.json`, `03-completion.json`). Follow `PDF-GUIDE-SYSTEM/STYLE-GUIDE.md`; do not add a standalone `02 / EXAMPLE VALUES` section. Compile each section independently, assemble the combined guide, render every page to PNG, and inspect every page. Correct wording in JSON and layout/image defects in the source builder or assets, then rebuild and rerender. Follow `PDF-GUIDE-SYSTEM/QA-AND-RENDER-REVIEW.md` and create a `PDF-Review-Record.md`. A PDF is not complete just because the build command succeeded.

## Execution protocol

1. Verify the active MySQL server and database are exactly the test target.
2. Restore the protected baseline before this suite and confirm the target before destructive restore.
3. Follow exact workflow values and prerequisites from the central inventory. Use cloned data for read-only paths and dedicated `TEST-` synthetic records for mutating paths.
4. Treat all Infor Visual operations as read-only. Do not invoke stored procedures or queries that can mutate the ERP. Stop if the code path's side effects are unclear.
5. For Receiving Validator/Reconciliation, follow the documented date/day and line-review behavior. Distinguish preview from accepting/writing a line. Verify the actual success criteria before acceptance and confirm the resulting MySQL state in the test database only.
6. Execute each workflow through the real running application with WinApp MCP. Verify controls, dialogs, state transitions, messages, and data effects.
7. Capture every planned screenshot only after verifying the state. Avoid showing personal, customer, vendor-contact, or other unnecessary real data from the production-derived clone.
8. If printing is part of a workflow, route the correct app printer-type setting to Microsoft Print to PDF. Save output to the workflow's `generated-outputs/` folder. Never send jobs to physical printers.
9. Generate one How-To PDF per completed workflow. Keep guide PDFs separate from generated print-output PDFs.
10. Record every executed, failed, blocked, and non-automatable workflow. Do not silently skip a workflow.

## Completion

Verify this batch's coverage against the final module matrix. Leave the original application DB configuration and printer settings unchanged for now. Do not restore them until all Session 2 batches finish.
