# Shared Context and Non-Negotiable Constraints

Read this file before using any prompt in this pack. The repository's `AGENTS.md`, `.github/copilot-instructions.md`, the smallest relevant `.github/instructions/` file, and applicable `.github/Skills/` references remain authoritative. This file adds task-specific requirements. It does not replace repository instructions.

## Project purpose

Prepare and then execute a comprehensive user-facing workflow documentation project for `MTM_Receiving_Application`. The result is one verified How-To PDF per actual workflow, built from screenshots captured while the real WinUI application is running against the test database.

## Database targets

- Source: `mtm_receiving_application` on the currently configured live MySQL server.
- Target: `mtm_receiving_application_test`.
- Clone every database object and every row. No data anonymization or selective data omission from the database clone.
- Production source is read-only for both sessions.
- All business mutations occur only in the test clone.
- Infor Visual SQL Server remains read-only throughout. Never write to it.

## Full snapshot consistency

The source snapshot must represent one internally consistent point in time, without interrupting or blocking live production writes. Inspect storage engines and DDL activity. Use a consistent non-blocking snapshot method that is valid for the actual engine mix. If consistency cannot be guaranteed without locks or pausing live writes, stop and report the blocker. Do not silently downgrade to a possibly inconsistent dump.

## Database recreation and privileges

The target test database may be dropped and recreated after explicit operator approval. Revalidate the exact target database name immediately before each destructive operation. Any target other than `mtm_receiving_application_test` must fail closed. Do not copy MySQL server login credentials. Inspect production grants read-only, then request approval for the narrow test-database grants required by the local application/test account. Never grant the test account production access merely to make the test run.

## Test baseline and sensitive data

Store a full verified baseline backup outside the repository, outside source control, and in a protected local location. Do not upload it to public/cloud storage. Protect file permissions and encryption-at-rest where available. It contains real production-derived data. Never expose database passwords, tokens, employee/contact details, customer details, or other unnecessary sensitive information in logs, screenshots, PDFs, or Git. Do not commit dumps, backup manifests containing secrets, or test database credentials.

Use the baseline restore between documented workflow suites. Restore the baseline again at the end of Session 2 so the test database returns to the original clone state. Generated documentation and PDF outputs must remain intact.

## Configuration lifecycle

For the entire project, all applicable **local repository application configurations** used by build, Debug, Release, and local published-output execution must resolve to `mtm_receiving_application_test`. Inspect the main app, environment overlays, launch profiles, deployment utility configuration, fallback-server logic, and any other connection construction. Do not alter files already deployed to shared plant locations, remote production hosts, or the live application store.

Capture the exact pre-run configuration of every file changed, without copying secrets into the repository. Leave the local repository configured for the test database after Session 1. Keep it there throughout Session 2. Only after all workflows, screenshots, generated PDFs, How-To PDFs, and final verification are complete, restore the original configuration exactly and verify that its effective database is `mtm_receiving_application`. Do not launch the application against production after restoration. Configuration verification is sufficient.

## Application and architecture constraints

- Follow the current MVVM path: View -> ViewModel -> Service -> DAO -> Database.
- Use `x:Bind` in XAML. Do not add runtime `{Binding}`.
- Keep business logic out of `.xaml.cs`.
- DAOs remain instance-based and use the repository's result types for expected failures.
- MySQL writes in application code must use stored procedures. Never add raw MySQL DML to C#.
- Infor Visual SQL Server is read-only.
- Do not change DI host architecture, add packages, or change stored procedures/schema without the approvals required by the repository instructions.
- SQL files under `Database/` are source-of-truth artifacts.
- Inspect the `MTM_Database_Deployment` project and its separate config/default database selection.
- The test project is not in the solution file. Build/test it directly using repository instructions.
- Stored-procedure coverage tests may create throwaway schemas. Verify their connection is test/local only before running.

## Module scope

Audit all current modules found in the checked-out repository, including:

- `Module_Core`
- `Module_Shared`
- `Module_Receiving`
- `Module_Dunnage`
- `Module_Reconciliation`
- `Module_Reporting`
- `Module_Reprint`
- `Module_LabelPrinting`
- `Module_Volvo`
- `Module_ShipRec_Tools`
- `Module_Scanner`
- Every `Module_Settings.*` module, including Core, Dunnage, Receiving, Reconciliation, Reporting, and Volvo if still present.
- Application shell, startup, navigation, dialogs, global commands, background user-visible actions, and any additional modules discovered.

The product owner confirms `Module_Scanner` is currently a transaction helper, not a physical scanner integration. Inspect its current source and inventory its transaction-helper workflows. Do not create physical barcode-scanner workflows unless current implementation and a new explicit owner confirmation establish that functionality.

## Printing

The app has two distinct printer-type settings. Discover their actual names and configuration surfaces from the current code. During Session 2, set each of the two app-level printer settings to the Windows `Microsoft Print to PDF` printer before exercising its print workflows. Do not assume the settings names. Never send output to a physical printer. Save generated print PDFs under the workflow's `generated-outputs/` directory, separate from the How-To guide PDF. Capture and restore the original values for both printer settings after all workflows are complete. Do not change the Windows default printer unless source code proves the application requires it and the operator explicitly approves.

## External and hardware side effects

Infor Visual reads are permitted using its existing read-only connection. Do not perform writes or invoke uncertain side-effecting procedures. File import/export workflows must use isolated local test files/directories, not real shared production paths. External integrations and physical devices must be documented. If an action could affect a real external system, real equipment, or live business operations, stop and obtain explicit approval. The transaction-helper module is not itself proof of physical scanner integration.

## Preparation vs execution

Session 1 discovers, prepares, documents, builds and validates automation infrastructure. It does not perform business workflows or generate final screenshots/How-To PDFs.

Session 2 executes documented workflows on the test clone, captures genuine screenshots, saves generated print PDFs through Microsoft Print to PDF, creates one How-To PDF per workflow, then performs final restoration.

## SpecKit size control

Each prompt is one bounded feature input. Do not combine unrelated prompts. After Companion specify, read `.spec-context.json`. If `size` is `oversized`, stop before planning and split the feature again by independently verifiable outcome or module. Never edit the size value to force a smaller classification. Do not use Companion auto-run for database or environment-changing features. Run phases separately and review approvals.

## How-To PDF generation and writing standards

The approved guide design is the revised sample with the standalone `02 / EXAMPLE VALUES` section removed. Do not reintroduce that section. Put only necessary, verified, non-sensitive values in the applicable prerequisite or procedure step, and use the central test-value inventory as the source of truth.

The PDF system is JSON-driven and modular. Session 1 must implement the reusable system at `docs/user-guides/pdf-system/` unless an equivalent existing system is already established. Each workflow guide has a shared `guide.json` manifest and independently compiled section JSON files for overview, procedure, and completion. Scripts validate the JSON/assets, compile each section to an intermediate PDF, assemble the combined PDF, render every page to PNG, and perform structural checks.

Follow the canonical `STYLE-GUIDE.md` for consistent professional wording and the `DESIGN-SPEC.md` for the approved appearance. The agent must inspect every full-page PNG after compilation, not just a contact sheet. It must manually correct inaccurate/sloppy text in JSON, replace incorrect screenshots with genuine recaptures, and correct layout defects in the builder/assets; then rebuild and rerender until all pages pass review. Do not edit the final PDF with ad hoc overlays to conceal defects. Final PDFs must have the official repository MTM logo and real WinApp captures, with no placeholders, draft labels, review notes, sensitive information, or unverified claims. Record the review in `PDF-Review-Record.md`.

The approved sample is a visual baseline, not a three-page limit. Allow as many procedure pages as the workflow requires; never shrink screenshots or omit steps to force a page count.
