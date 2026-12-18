# Session 2 execution batch: Core, Shared, Settings, and transaction helper

Read `../00-SHARED-CONTEXT.md`, `00-SESSION-2-READINESS.md`, and the final workflow inventory. Execute all remaining workflows assigned to Core, Shared, the application shell, all `Module_Settings.*` modules, and `Module_Scanner`.

## Important Module_Scanner correction

The product owner identifies `Module_Scanner` as a transaction helper, not a physical scanner integration. Execute the actual transaction-helper workflows documented from source. Do not attempt to connect or simulate a barcode scanner unless the final source audit and a separate explicit owner decision establish that an actual scanner integration exists.

## Execution protocol

1. Verify the effective database target. Restore the protected baseline before the suite.
2. Read the actual workflow documents and deterministic values. Do not guess values or settings.
3. Exercise app startup, navigation, shared actions, settings, profiles, dialogs, and transaction-helper operations only when the workflow registry identifies them as user-facing workflows.
4. Test settings changes against the cloned test environment. Record original application setting values and restore them as each workflow requires. Do not change production configuration or external live settings.
5. Execute through WinApp MCP. Wait for and verify every state change. Capture screenshots only after verification.
6. If a workflow prints, route the correct app printer type to Microsoft Print to PDF. Preserve generated PDFs under the workflow output directory. Do not print physically.
7. For file workflows, use isolated local test input/output folders. Do not use production network shares or real external destinations.
8. Generate one How-To PDF for each completed workflow. Use only verified UI steps and non-sensitive values.
9. Update workflow, module, and overall coverage status. Mark any external/hardware path blocked or partially automatable with the reason. Do not fabricate hardware evidence.

## Completion

Every workflow assigned to this batch must be executed or explicitly marked blocked/non-automatable with evidence. Do not perform final app/printer configuration restoration here. Proceed to finalization only after every execution batch and the global coverage audit is complete.
