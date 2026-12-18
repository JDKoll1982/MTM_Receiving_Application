# Session 1: Preparation Order and Completion Gate

Read `../00-SHARED-CONTEXT.md` before any prompt. Run one bounded prompt at a time with `/speckit.companion.specify`, then complete its plan, tasks, implementation, converge, and verification before moving to the next prompt.

## Run order

1. `01-database-full-snapshot-clone.md`
2. `02-protected-test-baseline.md`
3. `03-development-connection-lifecycle.md`
4. `04-workflow-inventory-contract.md`
5. `05-audit-receiving.md`
6. `06-audit-dunnage.md`
7. `07-audit-reconciliation.md`
8. `08-audit-volvo.md`
9. `09-audit-shiprec-tools.md`
10. `10-audit-reporting.md`
11. `11-audit-labelprinting-reprint.md`
12. `12-audit-core-shared-navigation.md`
13. `13-audit-settings-core-dunnage.md`
14. `14-audit-settings-receiving-reconciliation.md`
15. `15-audit-settings-reporting-volvo.md`
16. `16-audit-module-scanner-transaction-helper.md`
17. `17-deterministic-test-data-and-suites.md`
18. `18-winapp-automation-and-pdf-printing.md`
19. `20-json-driven-pdf-generation-system.md`
20. `21-pdf-editorial-and-visual-qa.md`
21. `22-session-two-handoff.md`

The audit prompts are intentionally divided by module or tightly related feature family to avoid oversized Companion specs. If any resulting spec is still classified `oversized`, split it again into smaller independent features before planning.

## Session 1 must not

- Execute any business workflow through the application.
- Insert, update, delete, or otherwise mutate business records through the UI.
- Print to physical printers.
- Generate final How-To PDFs.
- Capture final workflow screenshots.
- Modify production MySQL, Infor Visual SQL Server, shared production deployment, or the live application store.

## Session 1 exit conditions

Do not start Session 2 until all are true:

- The full test clone is verified against the source snapshot.
- The protected baseline backup is verified and restore-tested against the test database only.
- All applicable local application configurations resolve to `mtm_receiving_application_test`.
- The workflow registry and all module audits are complete or have explicit blockers.
- Every actionable UI control is in the traceability matrix.
- Each discovered workflow has its own `Workflow.md`, stable workflow ID, and screenshot plan.
- The deterministic test-value inventory and workflow suite reset plan exist.
- WinApp MCP has been validated at runtime, or missing runtime capabilities are clearly documented.
- The two printer-type settings and their restoration values are documented.
- The Session 2 execution prompts and handoff exist.
- No Session 1 business transactions were run.
- The development connection remains pointed at the test database.

Create a concise Session 1 readiness report with links to all evidence and exact remaining blockers.


## PDF generation prerequisites before handoff

Complete `20-json-driven-pdf-generation-system.md` and `21-pdf-editorial-and-visual-qa.md` before `22-session-two-handoff.md`. The PDF system must support independent JSON-driven section compilation, combined assembly, full-page PNG rendering, and final-build checks for logo/screenshots. The handoff prompt is the final Session 1 feature and must reference the canonical editorial style and render-review protocol.
