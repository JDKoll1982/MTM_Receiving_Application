# Implementation Plan: Full Production MySQL Snapshot Into the Test Database

## Summary

Build one fail-closed PowerShell tool under `Database/Scripts/SnapshotClone/` and use it to capture `mtm_receiving_application` read-only into a canonical `mysqldump --single-transaction` archive stored outside the repository, then load that archive into a recreated `mtm_receiving_application_test` only after explicit approval. The archive is canonical (one row per INSERT, primary-key order, no comments or dump date) so re-dumping the target in the same form proves the clone equals the snapshot deterministically: whole-file SHA-256 plus per-table row counts and per-table digests. The record lives in `docs/database/Full-Snapshot-Clone.md`.

## Project Structure

```text
Database/
  Scripts/
    SnapshotClone/
      Invoke-TestDatabaseClone.ps1      new: Inspect, Capture, Apply, Verify phases; target fails closed
docs/
  database/
    Full-Snapshot-Clone.md              new: identity, method, counts, evidence, limitations, repeat steps
specs/
  024-database-full-snapshot-clone/
    spec.md, plan.md, research.md, data-model.md, contracts/clone-tool-cli.md, tasks.md
```

**Structure Decision**: One script beside the existing `Database/Scripts/` utilities, because no snapshot utility exists in the repository and the prompt asks for reusable scripts only where none exists. Documentation goes under the requested `docs/database/` alongside the existing database reference pages.

## Constitution Check

| Principle | Assessment |
| --- | --- |
| I. MVVM and View Purity | PASS: no XAML, view, or view model changes. |
| II. Data Access Integrity | PASS: no C# or DAO change; MySQL writes stay in stored procedures for application code. The script uses MySQL client tools for an explicitly approved operational clone; no raw MySQL DML is added to C#. |
| III. CQRS + Mediator First | PASS: no application workflow or handler change. |
| IV. Dependency Injection and Modular Boundaries | PASS: no DI or module changes. |
| V. Validation, Errors, and Structured Logging | PASS: the script validates target and approvals before acting, exits non-zero on blockers, and writes a structured manifest/report. |
| VI. Security and Session Discipline | PASS: credentials are read from existing local configuration into a user-protected temporary option file and never printed, logged, or written to tracked files; production is read-only. |
| VII. Library-First Reuse | PASS: uses the installed MySQL 8.0 `mysql` and `mysqldump` tools rather than custom dump logic. |

## Call paths

```calls snapshot and clone flow
+ Invoke-TestDatabaseClone.ps1 **new** @ Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
+   Assert-TargetDatabase **new** @ Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
+   Get-MySqlConnectionSettings **new** @ Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
+   Invoke-Inspect **new** @ Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
+   Invoke-Capture **new** @ Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
+   Invoke-Apply **new** @ Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
+   Invoke-Verify **new** @ Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
```

## States

```states clone run phases
Inspected: read-only inventory captured and consistency judged. (start)
Captured: canonical snapshot archive written outside the repository.
Approved: target name re-verified and explicit operator approval given.
Applied: target recreated and loaded from the archive.
Verified: target canonical dump matches the archive. (final)
Blocked: consistency gap or refusal recorded. (final)
Inspected -> Captured: capture
Captured -> Approved: approve (proposed)
Approved -> Applied: apply (proposed)
Applied -> Verified: verify
Inspected -> Blocked: blocker found
Captured -> Blocked: dump unsafe or failed
grid:
Inspected | Captured | Applied
Blocked   | Approved | Verified
```
note: Verified is final on success; any phase can stop by exiting non-zero without writing a partial archive.
