# Feature input: Module_Scanner transaction-helper workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Product-owner correction

The current `Module_Scanner` is a **transaction helper**, not a physical barcode-scanner integration. This explicit owner correction takes precedence over stale repository descriptions. Do not invent barcode device, HID, serial-port, scanner-driver, or physical scanner workflows.

## Outcome
Inspect the current module and document every real transaction-helper workflow exposed to users.

## Requirements

1. Inspect all current views, dialogs, ViewModels, commands, services, DAOs, stored procedures, settings dependencies, and navigation.
2. Identify the module's actual purpose from current code and UI. Compare the result with README/spec/documentation claims and record discrepancies.
3. Inventory every distinct transaction-helper task, including add/edit/remove/search/validation/history/review/commit paths only where present.
4. Trace every control from UI to its persistence and visible outcome. Identify read-only versus mutating paths.
5. Assign stable workflow IDs, create one `Workflow.md` and screenshot plan per workflow, and update shared matrices.
6. Do not test or simulate physical scanner hardware. If current source unexpectedly contains an actual scanner integration, stop and present the evidence for owner review before adding hardware workflows.
7. Perform independent UI-first and code-first passes until no additional transaction-helper workflow is found.
8. If Companion marks the feature `oversized`, split by separate transaction-helper capabilities before planning.

## Acceptance

Every implemented Module_Scanner transaction-helper workflow is documented. No physical scanner integration is claimed without current source evidence and explicit owner confirmation.
