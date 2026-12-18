# Contract: Clone Tool CLI

Script: `Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1`

## Parameters

| Parameter | Required | Contract |
| --- | --- | --- |
| `-Phase` | yes | One of `Inspect`, `Capture`, `Apply`, `Verify` |
| `-TargetDatabase` | yes | Must equal `mtm_receiving_application_test` exactly (case-sensitive). Any other value, including empty or missing, exits non-zero before any connection or destructive statement |
| `-SourceDatabase` | no | Defaults to `mtm_receiving_application`; read-only and never the target of writes |
| `-SnapshotDirectory` | no | Defaults to `$env:LOCALAPPDATA\MTM\TestDatabaseSnapshot`; must not resolve inside the repository |
| `-ConfigPath` | no | Defaults to repository root `appsettings.json`; reads `ConnectionStrings:MySql` |
| `-ApproveRecreate` | no | Required switch for `Apply`; without it `Apply` exits non-zero before connecting |

## Exit codes

- `0`: phase completed and any gate passed.
- non-zero: refused target, missing approval, consistency blocker, unsafe dump, or failed operation; message names the cause without secrets.

## Phase outcomes

| Phase | Writes | Reads production | Changes target |
| --- | --- | --- | --- |
| `Inspect` | none | read-only metadata queries | no |
| `Capture` | canonical archive and manifest JSON in `-SnapshotDirectory` | read-only consistent snapshot | no |
| `Apply` | target database only | no | requires `-ApproveRecreate`; drops and recreates `mtm_receiving_application_test` and loads archive |
| `Verify` | none | no | reads target only |

## Required fail-closed behavior

- `-TargetDatabase` other than `mtm_receiving_application_test`: refuse before connecting.
- `-Phase Apply` without `-ApproveRecreate`: refuse before connecting.
- Snapshot archive containing `USE ` or `CREATE DATABASE` or addressing `mtm_receiving_application`: refuse to apply.
- Consistency precondition failure (non-transactional base table, scheduled event, active DDL): refuse to capture and report the blocker.
