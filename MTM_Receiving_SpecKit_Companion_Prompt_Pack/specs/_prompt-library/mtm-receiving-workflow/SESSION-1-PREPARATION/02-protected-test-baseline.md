# Feature input: Protected baseline backup and deterministic restore

Read `../00-SHARED-CONTEXT.md`. This feature depends on the verified full test clone produced by the database snapshot feature.

## Outcome

Create a protected, restorable baseline of `mtm_receiving_application_test` immediately after the full clone. Future Session 2 workflow suites must be able to return the test database to this exact state without rereading or modifying production.

## Requirements

1. Inspect existing backup/restore utilities first. Reuse a valid existing mechanism rather than adding a second framework.
2. Store the baseline outside the Git repository and outside any synchronized/public cloud folder. Use a local protected location selected with the operator.
3. Apply restrictive filesystem permissions. Encrypt at rest when a supported local mechanism is available. Never place passwords, tokens, or full connection strings in the backup manifest.
4. Include all cloned data and database objects required to restore the exact baseline. Record MySQL server/tool versions and restore compatibility.
5. Generate a manifest with backup timestamp, source snapshot identifier, target database name, object counts, row counts, file size, checksum, and encryption/protection status. Do not include sensitive record values.
6. Verify archive integrity and perform a restore test **only into** `mtm_receiving_application_test`. Obtain approval before dropping/recreating the target for this restore test. Re-verify object and row counts after restore.
7. Provide a reusable restore operation that requires explicit confirmation and independently validates the exact target name immediately before destruction.
8. Define suite boundaries and a reliable procedure for restoring the baseline between Session 2 workflow suites. Restore the baseline again after all execution is finished.
9. Never restore to production, Infor Visual, or an arbitrary alternate schema. Do not copy the backup into Git or include it in a ZIP deliverable.
10. Preserve generated screenshots, How-To PDFs, and print-output PDFs when the database is restored. Database reset must not delete documentation artifacts.

## Deliverables

- A protected baseline backup outside the repository.
- A non-sensitive manifest in an appropriate local protected location; only a sanitized report belongs in Git.
- Documented and tested backup/restore commands or scripts.
- A suite reset protocol referenced by `Test-Run-Values.json`.
- A verification report showing the restore test returned the test database to the baseline.

## Acceptance

The baseline can be restored repeatedly to the exact test database, verified, and used between suites. The restore utility cannot target any other database. No production action occurs.
