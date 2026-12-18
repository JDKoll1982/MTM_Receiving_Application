# Feature input: Full production MySQL snapshot into the test database

Read `../00-SHARED-CONTEXT.md` and the repository's database instructions before specifying this feature. Use the current source code, SQL tree, and deployment tool to establish actual behavior.

## Outcome

Create an exact, full-data clone of the current live MySQL database `mtm_receiving_application` into `mtm_receiving_application_test`. This is not a schema-only copy. Include every table and every row, plus all database objects and definitions needed to make the clone equivalent at one point in time.

## Requirements

1. Establish the actual source server, version, schema, storage engines, privileges, active DDL risk, and available export/backup tools using read-only inspection.
2. Inventory all tables and storage engines. Determine whether one non-blocking point-in-time snapshot is possible for the complete database. A transactional dump is not sufficient if non-transactional tables or concurrent DDL can make it inconsistent.
3. Use a consistent, non-blocking point-in-time method valid for the complete object set. Do not pause writes, lock production tables, or take blocking locks. If consistency cannot be guaranteed under these constraints, stop before exporting and report the exact blocker.
4. Clone all table data without anonymizing, filtering, or selectively omitting records. Clone all tables, columns, indexes, constraints, views, stored procedures, functions, triggers, and events that belong to the database. Preserve relevant object options and dependencies. Record any server-level feature that is outside database scope.
5. Do not copy MySQL server login accounts or passwords. Inspect source grants read-only. The test grants are handled separately and must be least-privilege.
6. Before dropping or recreating the target, independently verify the database name is exactly `mtm_receiving_application_test` and obtain explicit operator approval. Any other target fails closed.
7. Never execute generated SQL against the source. Inspect generated dump content to confirm it cannot address the source database. Keep credentials out of command-line history, scripts, logs, reports, and Git.
8. Inspect `Database/` as the SQL source of truth and `MTM_Database_Deployment/` as a separate deployment utility. Do not assume the main application's connection string is the only database target.
9. Verify the clone by comparing object inventories, table row counts, and appropriate checksums or deterministic comparisons. Account for tables that may change during the copy by anchoring verification to the same snapshot. Record the source snapshot time and method.
10. Do not run business workflows or alter production records as part of this feature.

## Deliverables

Create concise database clone documentation under the existing `docs/` conventions, preferably `docs/database/` unless an authoritative existing location already exists. Include source/target identity, point-in-time method, server versions, object counts, per-table row counts, verification evidence, known limitations, and safe repeat instructions. Add reusable scripts only where the repository has no suitable existing utility. Scripts must accept/validate the target explicitly and fail closed for any database other than the exact test target.

## Acceptance

- Production received no write, schema change, lock, pause, or blocking operation.
- The target contains all source rows and database objects from one consistent point in time.
- No MySQL user password or production credential was copied into the repository.
- Re-running the process is documented and cannot accidentally target production.
- Any consistency gap blocks completion rather than being hidden.
