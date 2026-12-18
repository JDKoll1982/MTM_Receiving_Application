# MTM Receiving Application: SpecKit Companion Prompt Pack

This folder is a **prompt library**, not a set of generated SpecKit feature directories. Copy the `specs/` folder from this ZIP into the repository root and merge it with the existing `specs/` folder. The resulting location is:

`specs/_prompt-library/mtm-receiving-workflow/`

Do not rename this folder and do not move its files into numbered feature folders. The SpecKit Companion will create numbered feature directories itself.

## Why this is split into multiple prompts

The project is intentionally divided into small, independently verifiable features. Do not combine these inputs into one large specification. The repository's Companion agent treats `simple`, `normal`, and `oversized` as different planning budgets. An `oversized` plan still produces the full plan and task list, so it does not solve the oversized-spec problem. These prompts are deliberately sliced by independently deliverable outcomes.

If Companion classifies any resulting feature as `oversized`, stop before planning. Split that feature into smaller independently verifiable specs. Do not manually falsify the size field.

## Repository-specific Companion workflow

The repository currently documents Spec Kit 1.4.1, SpecKit Companion 0.28.0, and the Copilot integration. Check the installed versions and current command registration before starting because they can change.

For each Session 1 prompt, one at a time:

1. In Copilot Chat, invoke `/speckit.companion.specify` (or the exact installed wrapper shown by the repository's current skill/command registration).
2. Tell it to read the selected prompt file and `00-SHARED-CONTEXT.md`, then use their contents as the complete feature request. Alternatively, paste the prompt file contents into the command's user input.
3. Review the generated `spec.md` and Companion quality checklist. Resolve important ambiguity before continuing.
4. Check `.spec-context.json`. Continue only when the feature is classified `simple` or `normal`.
5. Run the Companion plan, tasks, and implement steps individually. Use the repository's registered command names. Do not use the no-pause `auto` command for this project because database recreation, configuration changes, and external side-effect boundaries need explicit checkpoints.
6. Run the repository's converge and status checks. Do not start the next prompt until the current feature has passed its own acceptance and verification checks.

**Do not run multiple Companion specs concurrently.** The repository's `.specify/feature.json` points to the active feature. Starting another spec replaces that active pointer.

Do not guess the next feature number. Companion's `mint-spec-dir.py` chooses it based on the existing `specs/` contents and project numbering configuration. Existing specs 001 through 004 are already present in the repository history inspected for this pack.

## Session boundaries

### Session 1: preparation only

Run all prompts in `SESSION-1-PREPARATION/` in numerical order. Session 1 must:

- create the full production-derived MySQL test clone and protected baseline;
- switch all applicable **local repository application configurations** to the test database for the duration of this project;
- discover, classify, and trace every user-facing workflow;
- create deterministic value and suite-reset inventories;
- create or improve reusable WinApp MCP and PDF-printer automation;
- create the Session 2 handoff prompt.

Session 1 must not execute business workflows, change business records through the UI, print to physical printers, or create final How-To PDFs. Leave the local app configuration targeting `mtm_receiving_application_test` at the end of Session 1.

### Session 2: live workflow execution on the test environment

Start only after all Session 1 specs are complete and the readiness prompt passes. Run `SESSION-2-EXECUTION/00-SESSION-2-READINESS.md` first. Then run the execution prompts for every module group represented in the completed inventory. If the audit found a workflow in an unlisted module, do not omit it. Add a corresponding execution batch or include it in the nearest justified batch.

Execute workflows against the cloned test database. Use the saved full baseline restore between workflow suites. Compile each How-To PDF from its individual JSON section files, render every PDF page to PNG, visually inspect and manually correct any inaccurate or sloppy content/layout, then rebuild and rerender. Use existing cloned records for lookup/read-only scenarios and dedicated `TEST-` synthetic records for workflows that create, update, delete, or otherwise mutate data. Do not randomly choose existing production-derived records for destructive demonstrations.

For printing, change each of the application's two printer-type settings to the Windows **Microsoft Print to PDF** printer before the corresponding print workflow. Save generated label/document PDFs separately from How-To PDFs. Restore both original printer settings during finalization. Never send output to a physical printer.

After every workflow has been executed or explicitly marked blocked/not automatable, run `SESSION-2-EXECUTION/05-FINALIZE-RESTORE-ORIGINAL-CONFIG.md`. This is the only point at which the original main-database application configuration is restored.

## Important repository facts verified during prompt preparation

- This is a WinUI 3 desktop application using .NET 10 and CommunityToolkit.Mvvm. Follow the current root instructions rather than treating this note as a substitute.
- The solution file includes the application and `MTM_Database_Deployment`; the test project must be built and tested directly because it is not included in the solution.
- MySQL writes must use stored procedures. SQL files under `Database/` are source-of-truth artifacts. Do not add raw MySQL DML to C#.
- Infor Visual SQL Server is read-only. Preserve `ApplicationIntent=ReadOnly`; never issue writes or execute an unverified stored procedure against it.
- The root `appsettings.json` contains the main application database connection. `appsettings.Development.json` currently does not override the MySQL connection, so configuration inheritance must be traced rather than guessed.
- Startup includes MySQL server fallback behavior. Validate the effective server **and database name** after fallback selection.
- `.mcp.json` declares Serena, Microsoft Learn, Context7, and `winapp`. Verify runtime availability and inspect actual tools before using them.
- `Module_LabelPrinting` prints from application-owned layouts. Do not assume LABELVIEW is required.
- The `Module_Scanner` name and some repository documentation are potentially misleading. The product owner confirms that the current module is a **transaction helper**, not a physical barcode-scanner integration. Inventory its actual user-facing transaction-helper workflows. Do not invent hardware scanner workflows. If current code contradicts this correction, report the discrepancy for review.
- The repository README and module documentation may contain stale or conflicting descriptions. Current source code plus the explicit product-owner corrections in this prompt pack govern actual workflow classification. Record and reconcile discrepancies instead of copying stale descriptions.
- The repository's `MTM_Database_Deployment` project has its own configuration and database-selection behavior. Audit it separately from the main app.
- The repository has a dedicated `MTM_Receiving_Application.Tests` project. Use its explicit build/test commands. Database-backed stored-procedure coverage tests can create throwaway schemas and require a suitably privileged test connection. Never let these tests target production.
- Do not publish to the plant's shared application store, invoke deployment publishing scripts, or modify deployed production configuration as part of this project.

## Prompt map

### Session 1 prompts

| File | Bounded outcome |
|---|---|
| `01-database-full-snapshot-clone.md` | Consistent full live MySQL snapshot into the exact test database |
| `02-protected-test-baseline.md` | Protected baseline backup, verification, and repeatable restore |
| `03-development-connection-lifecycle.md` | Temporary all-local-config test targeting plus original-configuration restoration |
| `04-workflow-inventory-contract.md` | Inventory structure, workflow IDs, traceability contract, coverage rules |
| `05-audit-receiving.md` | Receiving workflow audit |
| `06-audit-dunnage.md` | Dunnage workflow audit |
| `07-audit-reconciliation.md` | Receiving Validator/Reconciliation audit |
| `08-audit-volvo.md` | Volvo workflow audit |
| `09-audit-shiprec-tools.md` | ShipRec Tools workflow audit |
| `10-audit-reporting.md` | Reporting workflow audit |
| `11-audit-labelprinting-reprint.md` | Label Printing and Reprint audit |
| `12-audit-core-shared-navigation.md` | Core, Shared, shell, startup, navigation, dialogs, cross-cutting audit |
| `13-audit-settings-core-dunnage.md` | Core and Dunnage settings audit |
| `14-audit-settings-receiving-reconciliation.md` | Receiving and Reconciliation settings audit |
| `15-audit-settings-reporting-volvo.md` | Reporting and Volvo settings audit |
| `16-audit-module-scanner-transaction-helper.md` | Module_Scanner transaction-helper audit, not physical scanner hardware |
| `17-deterministic-test-data-and-suites.md` | Central test values, fixture lifecycle, and suite reset plan |
| `18-winapp-automation-and-pdf-printing.md` | Reusable desktop automation, screenshots, and two printer-type PDF routing |
| `20-json-driven-pdf-generation-system.md` | Build modular JSON-driven section PDF compilation and assembly scripts |
| `21-pdf-editorial-and-visual-qa.md` | Establish consistent user-facing wording and mandatory PNG visual review |
| `22-session-two-handoff.md` | Generate and validate the final Session 2 execution handoff |

| `PDF-GUIDE-SYSTEM/` | Reusable JSON schemas, templates, ReportLab builder, renderer, checks, tests, design standards, and writing/QA instructions |

### Session 2 prompts

| File | Bounded outcome |
|---|---|
| `00-SESSION-2-READINESS.md` | Preflight gate and baseline verification |
| `01-execute-receiving-dunnage.md` | Execute all inventoried Receiving and Dunnage workflows |
| `02-execute-reconciliation-volvo-shiprec.md` | Execute all inventoried Reconciliation, Volvo, and ShipRec Tools workflows |
| `03-execute-reporting-labels-reprint.md` | Execute Reporting, Label Printing, and Reprint workflows |
| `04-execute-core-settings-transaction-helper.md` | Execute Core, Shared, Settings, shell, and transaction-helper workflows |
| `05-FINALIZE-RESTORE-ORIGINAL-CONFIG.md` | Restore baseline and all original app/printer configuration after all execution |

## Templates

`templates/Workflow.md` and the JSON schemas are output contracts for artifacts generated by Session 1. They are not numbered feature specs and should not be placed inside the generated feature folders unless the corresponding feature task explicitly copies them to their final documentation destination.


## PDF guide production system

The `PDF-GUIDE-SYSTEM/` folder is the source reference for the reusable JSON-driven PDF pipeline. Session 1 copies/implements it in the repository's canonical location. Session 2 must use the JSON manifests and independent section files, not hand-author PDFs as monolithic documents. Each page must be rendered to PNG and visually reviewed after the final rebuild. See `PDF-GUIDE-SYSTEM/STYLE-GUIDE.md` for consistent professional wording and `PDF-GUIDE-SYSTEM/QA-AND-RENDER-REVIEW.md` for the mandatory review loop. The approved sample has no standalone `02 / EXAMPLE VALUES` section.
