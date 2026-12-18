# Feature input: Temporary test-database configuration lifecycle

Read `../00-SHARED-CONTEXT.md`. This feature is a temporary local repository configuration change with a mandatory restoration at the end of Session 2.

## Outcome

For the full duration of this project, every applicable local repository configuration used to build, debug, run, or locally publish the application must resolve to `mtm_receiving_application_test`. At the end of Session 2, restore the original main-database configuration exactly and verify it without connecting the application to production.

## Repository-specific investigation

Inspect at minimum:

- `appsettings.json` and `appsettings.Development.json`.
- All additional appsettings/environment overlays and configuration providers.
- Main application startup and connection resolution.
- MySQL server fallback behavior and `MySqlFallbackServer`.
- Debug/Release settings and launch profiles.
- `MTM_Database_Deployment/` configuration, connection defaults, and database-selection lists such as `AvailableDatabases` if present.
- Publish profiles and locally generated output configuration.
- Background services, module-specific connections, and external configuration.

The current root appsettings file contains the main MySQL database connection, while the current Development overlay does not override the MySQL connection. This means Development may inherit the main target. Trace the actual effective configuration at runtime. Do not rely on file names or README claims alone.

## Requirements

1. Record a sanitized inventory of every relevant local config file, provider, precedence rule, fallback path, and effective database target. Never print credentials or full connection strings.
2. Preserve an exact backup of each file/value that must be changed, outside the repository. Include hashes and restore instructions but no secrets in the manifest.
3. Change all applicable **local repository** application configs, including default, Development, Debug, Release, and local published-output configuration, so the effective MySQL database is `mtm_receiving_application_test` for the run. Do not modify files deployed to shared plant locations, remote production machines, or the live application store.
4. Audit `MTM_Database_Deployment` independently. It must not default destructive actions to production during this project. Require explicit target selection and test-name validation before any test deployment/recreation operation.
5. Verify the actual selected MySQL server and database after fallback logic. Fail closed if the resolved database is not exactly `mtm_receiving_application_test`.
6. Keep Infor Visual unchanged and read-only. Do not substitute a mock unless the relevant workflow explicitly calls for a documented mock path.
7. Add a development/test safety check only if it can be implemented within existing architecture without an unnecessary DI or host rewrite. Ask before changing DI wiring or adding packages.
8. Leave the local application configured to the test database after Session 1 and keep it there throughout Session 2.
9. Create a final restoration procedure that restores the exact saved originals only after all Session 2 execution, screenshots, print PDFs, How-To PDFs, and verification have finished.
10. Final restoration must verify that the effective saved configuration again names `mtm_receiving_application`. Do not launch the application or open a production connection after restoration.
11. If the original settings changed independently during the project, detect the conflict and ask before overwriting them. Do not blindly restore stale copies over later user changes.

## Deliverables

- `docs/database/Development-Connection-Lifecycle.md` or the existing authoritative configuration-doc location.
- A sanitized configuration inventory and verification report.
- A safe backup/restore helper if one is genuinely needed.
- A clear finalization checklist consumed by the Session 2 finalization prompt.

## Acceptance

Every local execution path resolves to the test database throughout both sessions. The live deployment configuration remains untouched. The original local configuration is restored exactly at the end of Session 2, and the final report confirms the effective main database name without connecting to it.
