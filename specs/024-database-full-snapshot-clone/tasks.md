# Tasks: Full Production MySQL Snapshot Into the Test Database

## Phase 1: Setup

- [ ] **T001** [US4] Create the clone script with its contract parameters and help text · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
- [ ] **T002** [P] [US5] Create the documentation file with all required section headings · docs/database/Full-Snapshot-Clone.md

## Phase 2: Foundational

Files: Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

### Tests

- [ ] **T003** [US4] Test that `-TargetDatabase` values `mtm_receiving_application`, `MTM_RECEIVING_APPLICATION_TEST`, `mtm_receiving_application_test2`, and empty/missing all exit non-zero before any connection is attempted · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

### Implementation

**Wave 1**

- [ ] **T004** [US4] Implement exact case-sensitive target validation, snapshot-directory-outside-repository guard, and connection-string reader from appsettings.json with mask · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

**⟶ Wait for Wave 1 to finish, then:**

- [ ] **T005** [US4] Implement ACL-restricted temporary MySQL option file creation and guaranteed cleanup in `finally`; never print credentials · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

## Phase 3: User Story 1 - Consistent read-only inspection (P1)

Files: Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1, docs/database/Full-Snapshot-Clone.md

### Tests

- [ ] **T006** [US1] Run `-Phase Inspect` against the live source and confirm exit 0, recorded facts match the server, and no database object or row changed · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

### Implementation

**Wave 1**

- [ ] **T007** [US1] Implement `Invoke-Inspect`: read-only queries for server identity/vars, schema charsets, per-table engines, object counts, grants, active sessions/DDL, binlog status, available export tools, and consistency verdict with blocker exit · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
- [ ] **T008** [P] [US5] Document how `Database/` SQL source and `MTM_Database_Deployment/` deployment target relate to both databases · docs/database/Full-Snapshot-Clone.md

**⟶ Wait for Wave 1 to finish, then:**

- [ ] **T009** [US1] Extract `Test-ConsistencyVerdict` as a pure function and verify synthetic non-InnoDB, enabled-event, and active-DDL inputs each return a blocker and exit non-zero · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

## Phase 4: User Story 2 - Exact full-data clone (P1)

Files: Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1, docs/database/Full-Snapshot-Clone.md

### Tests

- [ ] **T010** [US2] Run `-Phase Capture`, inspect the archive for any `USE`, `CREATE DATABASE`, or source-addressing statement, and confirm all object classes and rows are present · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
- [ ] **T011** [US2] Test `-Phase Apply` without `-ApproveRecreate` exits non-zero before connecting, and with a wrong target exits non-zero · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
- [ ] **T012** [US2] After explicit operator approval, run `-Phase Apply` against `mtm_receiving_application_test` and confirm exit 0 · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

### Implementation

**Wave 1**

- [ ] **T013** [US2] Implement `Invoke-Capture`: re-run consistency checks, canonical `mysqldump --single-transaction` options, atomic archive write outside the repo, binlog position before/after, manifest JSON with file hash, per-table row counts and digests, object counts, unsafe-dump scan · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

**⟶ Wait for Wave 1 to finish, then:**

- [ ] **T014** [US2] Implement `Invoke-Apply`: re-verify target and approval, re-scan archive, drop/create only `mtm_receiving_application_test`, load via explicit `--database` argument · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

## Phase 5: User Story 3 - Snapshot-anchored verification (P1)

Files: Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1, docs/database/Full-Snapshot-Clone.md

### Tests

- [ ] **T015** [US3] Run `-Phase Verify` after Apply and confirm whole-file SHA-256, per-table row counts, per-table digests, and object inventories all match · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

### Implementation

**Wave 1**

- [ ] **T016** [US3] Implement `Invoke-Verify`: canonical re-dump of target to temp, SHA-256 comparison with archive, per-table row counts and digests, object inventory comparison, non-zero exit naming any mismatch · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

**⟶ Wait for Wave 1 to finish, then:**

- [ ] **T017** [US3] Record verification evidence and per-table row counts in the clone documentation · docs/database/Full-Snapshot-Clone.md

## Phase 6: User Story 4 and 5 - Documentation, safety, and final checks (P2)

Files: docs/database/Full-Snapshot-Clone.md, Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

### Tests

- [ ] **T018** [US4] Scan tracked files, script output, and logs for credential leakage; confirm transient option file removed and snapshot directory outside repository · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1
- [ ] **T019** [US5] Review `docs/database/Full-Snapshot-Clone.md` against all required topics and repeat-step executability · docs/database/Full-Snapshot-Clone.md

### Implementation

**Wave 1**

- [ ] **T020** [P] [US5] Complete the documentation: source/target identity, snapshot method and time, server versions, object counts, per-table row counts, verification evidence, known limitations, server-level features not copied, safe repeat instructions · docs/database/Full-Snapshot-Clone.md
- [ ] **T021** [P] [US4] Run PowerShell parser validation of the script and exercise the fail-closed checks; confirm pre-existing `Database/Backups/` untouched · Database/Scripts/SnapshotClone/Invoke-TestDatabaseClone.ps1

## Dependencies & Execution Order

- Phase 1 (T001, T002 independent) → Phase 2 (T003 → T004 → T005) → Phase 3 (T007 and T008 independent; T006 verifies T007; T009 after T007) → Phase 4 (T013 → T014; tests T010, T011 then approval-gated T012 after T014) → Phase 5 (T016 → T017; T015 after T016) → Phase 6 (T020 and T021 independent; T018, T019 verify them).
- T012 is blocked on explicit operator approval for the destructive target recreate.
