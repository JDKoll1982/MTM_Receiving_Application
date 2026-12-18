# Full Production MySQL Snapshot Into the Test Database

## User Scenarios & Testing

### User Story 1 - Prove the live database can be captured consistently without disturbing production (Priority: P1)

Before any copy is taken, the operator needs a read-only record of the live source server, its objects, storage engines, grants, and current activity, plus a judgement that one non-blocking point-in-time capture is valid for the complete object set. If consistency cannot be proven without locks or pausing writes, the run stops here and names the blocker instead of exporting.

**Why this priority**: A clone is only trustworthy if the snapshot method is proven valid for every object first, and production must never be disturbed to get it.

**Independent Test**: Run the inspection only and verify it changes nothing in production while producing the recorded source facts and a clear method decision.

**Acceptance Scenarios**:

1. **Given** the configured live MySQL server, **When** the inspection runs, **Then** it reports the server identity and version, the schema name, per-table storage engines, object counts by type, source grants, active session activity, and available export tools, using read-only queries only.
2. **Given** at least one non-transactional base table, an enabled scheduled event, or concurrent DDL that would break a single consistent read, **When** consistency is assessed, **Then** the run stops before exporting and records the exact blocker.
3. **Given** the complete base table set is transactional and no blocking DDL is active, **When** consistency is assessed, **Then** the run records the chosen non-blocking point-in-time method and proceeds.

### User Story 2 - Rebuild the test database as an exact full-data clone (Priority: P1)

The operator captures every table, row, and database object from the live source at one point in time into a snapshot archive outside the repository, then recreates `mtm_receiving_application_test` from that archive only after the exact target name has been re-verified and explicit operator approval has been given.

**Why this priority**: Producing the exact, complete test copy is the outcome of the feature.

**Independent Test**: Inspect the generated snapshot for source-addressing statements, apply it to the approved target, and verify the target contains all rows and objects from that snapshot.

**Acceptance Scenarios**:

1. **Given** the validated point-in-time method, **When** the snapshot is taken, **Then** every table, column, index, constraint, view, stored procedure, function, trigger, and event in the source database is included with no filtering, anonymization, or omitted rows.
2. **Given** a snapshot archive, **When** it is inspected before use, **Then** it contains no statement that can address or mutate the source database.
3. **Given** the snapshot archive and no operator approval yet, **When** the run reaches the destructive target step, **Then** it stops and waits for explicit approval.
4. **Given** explicit approval and a target that is exactly `mtm_receiving_application_test`, **When** the target is recreated and loaded, **Then** the target contains the full clone from the snapshot.

### User Story 3 - Prove the clone matches the snapshot (Priority: P1)

After loading, the operator compares the target against the same snapshot point that the archive was taken from: object inventories, per-table row counts, and checksums or deterministic comparisons, so any difference is visible rather than assumed away.

**Why this priority**: An unverified copy cannot be trusted as a baseline for later workflow documentation.

**Independent Test**: Run the verification report against the loaded target and see every table and object class compared with an explicit pass or a recorded difference.

**Acceptance Scenarios**:

1. **Given** the loaded target, **When** verification runs, **Then** table, view, routine, trigger, and event inventories match the snapshot exactly.
2. **Given** the loaded target, **When** verification runs, **Then** every table's row count and checksum match the snapshot values anchored to the same snapshot time.
3. **Given** any mismatch, **When** verification finishes, **Then** the result is a failure with the table and difference named, not a silent success.

### User Story 4 - Re-run the clone safely with a reusable, fail-closed tool (Priority: P2)

The operator can repeat the snapshot and clone later using a repository script that accepts the target explicitly, refuses every database name except `mtm_receiving_application_test`, keeps credentials out of scripts, command-line history, logs, and source control, and documents the safe repeat steps.

**Why this priority**: The project restores and re-clones repeatedly across later preparation and execution sessions.

**Independent Test**: Exercise the tool's target validation with wrong and missing names and verify each attempt is rejected before any connection-level destructive statement.

**Acceptance Scenarios**:

1. **Given** any target argument other than `mtm_receiving_application_test`, **When** the clone tool runs, **Then** it refuses the run before dropping or creating anything.
2. **Given** a valid target and operator approval, **When** the documented repeat steps run, **Then** the clone is recreated and verified again.
3. **Given** the repository after the run, **When** the tracked files and logs are scanned, **Then** no database password or production credential is present.

### User Story 5 - Read the clone record and understand its limits (Priority: P2)

A reader opens the clone documentation under `docs/database/` and finds the source and target identities, snapshot method and time, server versions, object counts, per-table row counts, verification evidence, known limitations, and safe repeat instructions, including what the existing `Database/` SQL tree and `MTM_Database_Deployment/` utility do and do not cover.

**Why this priority**: The next project session depends on this record to trust and repeat the baseline.

**Independent Test**: Read the documentation alone and reproduce the described steps and interpret the verification evidence without asking the author.

**Acceptance Scenarios**:

1. **Given** the completed clone, **When** the documentation is reviewed, **Then** every listed topic is present with concrete values from the run.
2. **Given** server-level features outside the database, **When** limitations are read, **Then** the features deliberately not copied (for example server login accounts) are named.

### Edge Cases

- A base table uses a non-transactional engine, a scheduled event is enabled, or concurrent DDL or a long write transaction is active: stop before export and report the blocker.
- The snapshot archive is generated with a statement that references the source schema: treat it as unsafe and do not apply it until corrected.
- The requested target is empty, misspelled, or differs only by case from `mtm_receiving_application_test`: fail closed.
- The target does not exist yet or already exists with stale objects (the inspected target currently holds fewer routines than the source): recreate only after approval.
- The export fails partway (connection drop, disk full): discard the partial archive and do not load a partial snapshot.
- An object definition carries a definer, view dependency, trigger, or routine dependency: preserve definitions and ordering, and record any definer handling.
- A table is empty or has zero rows: it still appears in inventory and verification.
- Diagnostic tooling writes a password to a script, option file, log, or history: treat it as a secret leak and keep credentials only in a protected transient location outside the repository.
- A server-level feature (users, grants, global variables, replication settings) exists outside the database: record it as out of scope rather than copying it.

## Requirements

### Functional Requirements

- **FR-001**: The feature MUST inspect the configured live source server read-only and record server identity and version, the source schema, per-table storage engines, object counts for tables, views, routines, triggers, and events, source grants, active session/DDL risk, and available export tools.
- **FR-002**: The feature MUST determine whether one non-blocking point-in-time snapshot is valid for the complete object set; if consistency cannot be guaranteed without locks, pausing writes, or blocking production, it MUST stop before exporting and report the exact blocker.
- **FR-003**: The snapshot MUST include every base table, column, index, constraint, view, stored procedure, function, trigger, and event belonging to the database, with every row and no anonymization, filtering, or selective omission, preserving relevant object options and dependencies.
- **FR-004**: The snapshot process MUST NOT write, change schema, lock, pause, or otherwise block production, and no SQL from the generated snapshot may be executed against the source.
- **FR-005**: The generated snapshot MUST be inspected before use and MUST NOT contain any statement that addresses or can mutate the source database.
- **FR-006**: Before dropping or recreating the target, the run MUST independently verify the database name is exactly `mtm_receiving_application_test` and MUST have explicit operator approval; any other target MUST fail closed before a destructive statement runs.
- **FR-007**: The feature MUST NOT copy MySQL server login accounts or passwords; source grants are inspected read-only; no password or production credential may appear in scripts, command-line history, logs, reports, tracked files, or Git.
- **FR-008**: The clone MUST be verified against the same snapshot point by comparing object inventories, per-table row counts, and checksums or deterministic comparisons; the source snapshot time and method MUST be recorded.
- **FR-009**: Concise clone documentation MUST be created under `docs/database/` with source and target identity, point-in-time method, server versions, object counts, per-table row counts, verification evidence, known limitations, and safe repeat instructions.
- **FR-010**: Reusable scripts MUST be added only where no suitable repository utility exists, must accept and validate the target explicitly, must fail closed for every target other than `mtm_receiving_application_test`, and must make accidental production targeting impossible.
- **FR-011**: The feature MUST inspect `Database/` as the SQL source of truth and `MTM_Database_Deployment/` as the separate deployment utility, documenting how their database targets relate rather than assuming the main application connection string is the only target.
- **FR-012**: Server-level features outside database scope (such as login accounts, global settings, or scheduler state) MUST be recorded as not copied.
- **FR-013**: The feature MUST NOT run business workflows, alter production records, change schema or stored procedures, or modify application code.
- **FR-014**: Any consistency gap or verification mismatch MUST block completion and be recorded explicitly rather than hidden.
- **FR-015**: Snapshot archives and raw verification evidence containing production-derived data MUST stay outside the repository and out of source control, with file protection where available.

### Key Entities

- **Source database `mtm_receiving_application`** *(existing)*: the live production database on the configured MySQL server; read-only for this feature.
- **Target database `mtm_receiving_application_test`** *(existing)*: the test database recreated from the snapshot with identical data and objects.
- **Snapshot archive**: a full point-in-time export kept in a protected location outside the repository, including all rows and database object definitions.
- **Clone verification record**: object inventories, per-table row counts, and checksums or deterministic comparisons anchored to the snapshot point.
- **Clone tool**: the reusable, fail-closed script that captures, validates, loads, and verifies the clone.
- **Clone documentation**: the record under `docs/database/` describing identity, method, evidence, limitations, and repeat steps.

### Success Criteria

#### Measurable Outcomes

- **SC-001**: Rows written, schema changes, locks, pauses, or blocking operations observed on the source during the run: zero.
- **SC-002**: Of all source base tables, views, routines, triggers, and events, 100% are present in the target with the same names and types.
- **SC-003**: Of all source base tables, 100% have identical row counts and checksums against the snapshot, with zero unexplained differences.
- **SC-004**: Database passwords or production credential strings present in tracked files, scripts, logs, or reports: zero.
- **SC-005**: Target-validation refusal for any database name other than `mtm_receiving_application_test` (shown with at least one wrong name and one missing name): 100%.
- **SC-006**: The clone documentation contains every required topic and its repeat steps can be followed end-to-end.

## Non-goals

- Creating least-privilege test-account grants or changing MySQL user administration.
- Implementing the protected baseline backup/restore workflow (a later feature).
- Switching or restoring local application configuration to the test database (a later feature).
- Data anonymization or selective data masking.
- Running business workflows, capturing application screenshots, or generating user guides.
- Modifying production data, schema, stored procedures, `Database/` SQL source, or application code.

## Change-level rules

- No new NuGet packages and no application code changes.
- No schema or stored-procedure changes.
- Snapshot archives and verification evidence with production-derived data never enter the repository.
- The source server is read-only; the only destructive statements permitted in this feature address the exact validated test target after explicit approval.
- Scripts must accept the target explicitly and fail closed for any other name.

## Verification plan

1. Run the read-only source inspection and confirm recorded facts match the live server.
2. Capture the snapshot into a protected location outside the repository and inspect the archive for any source-addressing statement.
3. Confirm all source object classes and rows are present in the archive.
4. After explicit operator approval, recreate and load the exact test target from the archive.
5. Compare object inventories, per-table row counts, and checksums against the snapshot values and record the evidence.
6. Exercise the script's fail-closed target validation with a wrong name and a missing name.
7. Scan tracked files and logs for credential leakage and confirm the documentation answers every required topic.

## Assumptions

- Read-only inspection on 2026-12-18 found the configured live server `V-MTMFG-5` running MySQL Community Server 8.0.46 with 54 InnoDB base tables, 5 views, 262 routines, 3 triggers, and 0 events in `mtm_receiving_application`; data size is about 18 MiB. Because every base table is transactional and there are no scheduled events, `mysqldump` with `--single-transaction` is a viable non-blocking point-in-time method, subject to re-inspection immediately before export.
- The same MySQL server hosts both the source and the target `mtm_receiving_application_test`, which currently holds 54 base tables, 5 views, 259 routines, and 3 triggers (stale relative to the source).
- The MySQL 8.0 client tools (`mysql`, `mysqldump`) are installed locally and the configured credentials can reach the server.
- Snapshot and verification artifacts are stored in a protected local directory outside the repository; only non-sensitive summaries and evidence go into `docs/database/`.
- The destructive drop/recreate of `mtm_receiving_application_test` runs only after explicit operator approval; the feature can complete its inspection, capture, and tooling work before that approval.
- Test-account grants are a separate concern and are not created here.
- The pre-existing untracked `Database/Backups/` archive is not modified or committed by this feature.

## Verbatim Constraints

- `mtm_receiving_application`
- `mtm_receiving_application_test`
- `docs/database/`
- `Database/`
- `MTM_Database_Deployment/`
