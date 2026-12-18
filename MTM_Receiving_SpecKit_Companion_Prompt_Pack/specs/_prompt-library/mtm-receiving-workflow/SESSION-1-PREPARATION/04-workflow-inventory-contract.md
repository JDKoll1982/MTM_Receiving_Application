# Feature input: Workflow inventory, traceability, and documentation contract

Read `../00-SHARED-CONTEXT.md`. This feature creates the common format and coverage rules used by the module-specific audits. Do not attempt to audit every module inside this feature.

## Outcome

Create a small, consistent workflow-documentation system that every subsequent module audit can populate without duplicating rules or inventing its own format.

## Requirements

1. Inspect existing `docs/` structure and documentation conventions before choosing destinations. Use `docs/user-guides/` unless an existing authoritative location already serves the same purpose. Do not create duplicate top-level documentation systems.
2. Define a stable workflow ID convention and module-prefix registry. IDs must be globally unique, durable, and consistent across Markdown, JSON, screenshot filenames, generated PDF names, automation logs, and coverage reports.
3. Create a master workflow inventory, module coverage matrix, workflow audit history, and UI-control traceability matrix.
4. Define the mandatory trace chain for each actionable control:
   `UI control -> event handler/command -> ViewModel -> service/handler -> DAO -> stored procedure or read-only external query -> expected user-visible result`.
   Follow the actual path. Note that some legitimate workflows may use a repository-approved pattern that differs; record the real path rather than forcing a false chain.
5. Account for every actionable control. Include navigational controls, toolbar buttons, context menus, flyouts, keyboard shortcuts, dialogs, secondary windows, menu items, settings commands, imports/exports, printing, and conditional UI. For display-only or decorative controls, record the classification and reason for exclusion.
6. Each real user goal gets a separate workflow document when its execution path or outcome differs materially. Separate create, edit, search, delete, report, print, import, and settings tasks when present. Record alternate paths, roles, validation failures, and error recovery where they change the user's steps.
7. Require each workflow to contain starting conditions, precise navigation, ordered user actions, exact test values by inventory reference, expected UI result, database effects, validation/error handling, expected completion, screenshot plan, automation steps, cleanup, and source references.
8. Define status values that distinguish discovered, source-traced, ready-for-automation, executed, blocked, and documented. A planned screenshot is not a captured screenshot. A source-traced workflow is not an executed workflow.
9. Require iterative audit passes. Discovery is complete only when every module and screen has been inspected, every actionable control is accounted for, all controls map to workflows or documented exclusions, source paths and database effects are traced, and an independent pass finds no new workflows. Keep unresolved items open.
10. Define a privacy rule: source data in the test clone is production-derived. Use synthetic test records for destructive paths. Mask or avoid sensitive real values in screenshots and PDFs.
11. Define a separate `images/` and `generated-outputs/` folder per workflow. Keep generated print PDFs separate from the How-To PDF.
12. Do not create fake screenshots or placeholder PDF files during Session 1.

## Required file set

Create or update the smallest coherent files under the chosen documentation location:

- `README.md`
- `workflow-inventory/Workflow-Inventory.md`
- `workflow-inventory/Module-Coverage-Matrix.md`
- `workflow-inventory/UI-Control-Traceability.md`
- `workflow-inventory/Workflow-Audit-History.md`
- `workflow-inventory/Workflow-Execution-Reference.md`
- `workflow-inventory/Screenshot-Requirements.md`
- a template matching `../templates/Workflow.md`

A machine-readable workflow inventory may be added if it materially helps automation. Avoid duplicate information between Markdown and JSON.

## Acceptance

Every later module audit can use the same stable IDs, file format, status model, source trace rules, screenshot conventions, and completeness test. The contract is concise and does not duplicate repository-wide coding instructions.
