# Session 2 execution batch: Reporting, Label Printing, and Reprint

Read `../00-SHARED-CONTEXT.md`, `00-SESSION-2-READINESS.md`, and the final workflow inventory. Execute every not-yet-executed workflow assigned to `Module_Reporting`, `Module_LabelPrinting`, and `Module_Reprint`, plus any additional workflow assigned to this batch by the final suite map.

## Execution protocol

1. Verify the effective MySQL server and database equal the test target. Restore the protected baseline before this suite.
2. Use exact inputs and fixtures from the central inventory. Use cloned rows for safe lookup scenarios and dedicated `TEST-` rows for workflows that mutate records.
3. Run the real UI through WinApp MCP. Verify every filter, report preview, export, label selection, reprint lookup, confirmation, and completion result that is actually implemented.
4. For printing, identify which of the two app-level printer-type settings the workflow uses. Set that setting to Microsoft Print to PDF using the reversible helper. Do not use a physical printer or change the global Windows default printer.
5. Save generated labels/documents as PDFs under the workflow's `generated-outputs/` directory. Verify the file opens and contains the expected output. Keep generated print PDFs separate from How-To guide PDFs.
6. Capture screenshots from the running application after each verified UI state. Do not capture secrets or unnecessary personal/customer data. Store images in the workflow's `images/` folder.
7. Generate one How-To PDF per completed workflow. Include the user goal, prerequisites, exact non-sensitive test values, numbered actions, screenshots, expected result, and recovery notes. Do not include internal debugging or sensitive database information in the user guide.
8. Record errors, unexpected output, blocked work, and any differences between source-traced behavior and actual execution. Do not silently amend the workflow definition to hide a discrepancy.
9. Update inventory and execution status. Keep the original app configuration and original printer values backed up for the finalization stage.

## Completion

Verify all Reporting, Label Printing, and Reprint workflows in the inventory are either completed with one verified How-To PDF or explicitly marked blocked/non-automatable with evidence. Do not restore the original settings yet.
