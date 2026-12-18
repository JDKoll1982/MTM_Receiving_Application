# Research: Full Production MySQL Snapshot Into the Test Database

## Live inspection baseline (2026-12-18, read-only)

- Configured server: `172.16.1.104:3306`, `@@hostname = V-MTMFG-5`, MySQL Community Server 8.0.46. `gtid_mode=OFF`, `log_bin=1`, `read_only=0`, binary log `V-MTMFG-5-bin.000007` at position `270863569` before the run.
- `mtm_receiving_application`: 54 base tables, all InnoDB; 5 views; 262 routines (procedures); 3 triggers; 0 events; about 18 MiB. Schema default `utf8mb4` / `utf8mb4_unicode_ci`.
- `mtm_receiving_application_test`: 54 base tables, 5 views, 259 routines, 3 triggers, 0 events; about 15 MiB. It exists but is stale (3 routines behind).
- Source grants are `root@%` with broad privileges. No source account or password is copied into the repository or any script.
- No active non-sleep queries were observed except the `event_scheduler` daemon; two idle application sessions were connected.
- Tools: `C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe` and `mysqldump.exe` (8.0).
- No existing snapshot or clone utility exists in the repository. `Database/Backups/mtm_receiving_application_test_20261209-134053.sql` is an untracked historical dump and is not used as the snapshot source.

## Decisions

### Decision: Snapshot method is `mysqldump --single-transaction`

- **Rationale**: every base table is InnoDB and there are no scheduled events, so one `START TRANSACTION WITH CONSISTENT SNAPSHOT` gives a consistent point-in-time read across all tables without locking tables or pausing writes. `--skip-lock-tables` and no `--source-data` avoid `LOCK TABLES` and `FLUSH TABLES WITH READ LOCK`. DDL that appears between inspection and dump is guarded by re-inspecting immediately before capture.
- **Alternatives considered**: `--lock-all-tables` or `FLUSH TABLES WITH READ LOCK` (blocks production writes, rejected); `mysqlpump` (parallel but same logical snapshot concerns and deprecated in 8.0.34+, rejected); MySQL Shell dumpInstance (not installed, rejected); physical clone plugin (requires plugin setup and server-side clone user, out of scope).

### Decision: Canonical dump form for deterministic verification

- **Rationale**: dumping the target with the same canonical options (`--skip-extended-insert --order-by-primary --skip-comments --skip-dump-date --hex-blob --default-character-set=utf8mb4 --routines --triggers --events --no-tablespaces --set-gtid-purged=OFF`) should reproduce the archive byte-for-byte after a faithful load. That anchors verification to the archive itself, independent of later source writes. Per-table row counts and per-table SHA-256 digests are derived from the canonical `INSERT INTO` lines in both dumps so a mismatch names the table.
- **Alternatives considered**: live `CHECKSUM TABLE` comparison against the source (invalid if production changes after the snapshot, rejected as primary check; kept only as informative evidence when binary log position is unchanged); comparing only `information_schema` row estimates (approximate, rejected).

### Decision: Target fail-closed validation and approval gate

- **Rationale**: `-TargetDatabase` must equal `mtm_receiving_application_test` using a case-sensitive exact comparison before any connection or destructive statement. `Apply` additionally requires the `-ApproveRecreate` switch. The dump is produced without `--databases`, so it contains no `USE` or `CREATE DATABASE`; it is scanned before use for any statement addressing `mtm_receiving_application`, and loaded via an explicit `--database=mtm_receiving_application_test` client argument.
- **Alternatives considered**: trusting the connection string database (rejected; the local config points at production); hard-coded target inside SQL (rejected; validation belongs at the tool boundary).

### Decision: Credential handling

- **Rationale**: the script reads `ConnectionStrings:MySql` from the existing local `appsettings.json` (default path) or a path passed by the operator; it writes a transient MySQL client option file in `%TEMP%` with ACL restricted to the current user and removes it in `finally`. Passwords never appear on the command line, in output, logs, docs, or Git.
- **Alternatives considered**: `-Password` parameter (visible in history/process list, rejected); environment variable only (workable but duplicates configuration, rejected).

### Decision: Snapshot storage

- **Rationale**: default snapshot directory is `$env:LOCALAPPDATA\MTM\TestDatabaseSnapshot`, which is user-protected and outside the repository. The script refuses a snapshot directory inside the repository. The archive and manifest are not committed.
- **Alternatives considered**: storing under `Database/Backups/` (inside repository, rejected); network share (unnecessary exposure, rejected).

### Decision: Reusable script location and shape

- **Rationale**: one script `Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1` with `-Phase Inspect|Capture|Apply|Verify`, matching existing `Database/Scripts/` PowerShell tooling and the absence of any existing utility.
- **Alternatives considered**: adding a C# deployment-project feature (touches application code and DI, rejected); a .NET tool (adds package/dependency, rejected).

## Open questions

None. All choices are settled by the inspection facts and the repository constraints.
