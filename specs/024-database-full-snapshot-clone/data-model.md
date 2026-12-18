# Data Model: Full Production MySQL Snapshot Into the Test Database

This feature changes no application schema. It introduces operational records written by the clone tool outside the repository and evidence summarised in documentation.

## Snapshot archive

| Field | Meaning | Validation |
| --- | --- | --- |
| `SourceDatabase` | Always `mtm_receiving_application` | Exact literal; read-only source |
| `TargetDatabase` | Always `mtm_receiving_application_test` | Exact case-sensitive literal; any other value refused |
| `CapturedAtUtc` | UTC instant the capture completed | ISO 8601 |
| `ServerVersion`, `ServerHost`, `ServerPort` | Source server identity recorded during inspection | Non-empty |
| `SourceBinlogFile`, `SourceBinlogPositionBefore/After` | Binary-log position around capture, used to note concurrent source activity | Optional; recorded when available |
| `FileName`, `ByteLength`, `FileSha256` | Canonical dump archive and its whole-file hash | File must be outside the repository |
| `ObjectCounts` | Base tables, views, routines, triggers, events | Must match inspection |
| `TableRows` | Per-table row count derived from canonical `INSERT` lines | One entry per base table, zero included |
| `TableDigests` | Per-table SHA-256 over the canonical `INSERT` lines | One entry per base table |

## Runs and phases

| State | Entry condition | Exit condition |
| --- | --- | --- |
| Inspected | Read-only inventory completed | Consistency verdict is valid |
| Captured | Canonical archive and manifest written atomically | Archive is inspected as safe (no source addressing) |
| Approved | Target name re-verified plus explicit operator approval | Operator passes `-ApproveRecreate` |
| Applied | Target dropped, created, and loaded from archive | Load exits zero |
| Verified | Target canonical re-dump equals archive hash and every per-table digest/row count | All comparisons match |
| Blocked | Any blocker, unsafe dump, refused target, or failed phase | Terminal for that run; non-zero exit |

## Verification record

| Field | Meaning |
| --- | --- |
| `ObjectInventoryComparison` | Per object class: source count, target count, match |
| `TableComparison` | Per base table: archive rows, target rows, archive digest, target digest, match |
| `WholeFileMatch` | Whether canonical target dump SHA-256 equals archive SHA-256 |
| `SourceChangedDuringWindow` | Whether source binary-log position moved before/during capture |

No entity is persisted in MySQL or in the application's runtime models.
