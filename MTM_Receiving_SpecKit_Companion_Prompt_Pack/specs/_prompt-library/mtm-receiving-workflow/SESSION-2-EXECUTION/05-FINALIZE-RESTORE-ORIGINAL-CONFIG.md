# Session 2 finalization: restore original application and printer configuration

This is a mandatory final step. Do not run it until every workflow in the master inventory is executed, blocked with a documented reason, or explicitly classified non-automatable; all screenshots and generated print PDFs are saved; all applicable How-To PDFs are generated, assembled from their JSON section sources, rendered page-by-page, visually reviewed, corrected, rebuilt, and recorded in PDF-Review-Record.md; and the final coverage review is complete.

## Required order

1. Stop all workflow automation and close the application cleanly.
2. Confirm all suite execution logs, source JSON files, individual section PDFs, assembled How-To PDFs, every-page PNG renders, contact sheets, and PDF review records are written and retained. Do not delete screenshots, How-To PDFs, or generated print-output PDFs.
3. Restore the protected database baseline to exactly `mtm_receiving_application_test`. Independently validate the exact target immediately before destructive restore. Never point restore at any other database.
4. Verify test database object and row counts match the original baseline manifest.
5. Restore the exact original values for both application-level printer-type settings. Do not alter the Windows default printer unless this project explicitly changed it with separate approval; if changed, restore its captured original value too.
6. Restore the exact original local application configuration files and effective connection settings captured in Session 1. This must return the app's local default/effective MySQL database to `mtm_receiving_application`.
7. Detect concurrent user edits before restoring any file. If a backed-up file has changed since Session 1, stop and reconcile rather than overwrite user changes.
8. Verify configuration values and provider precedence statically or through a safe configuration diagnostic. Confirm the effective configured main database name without opening the application or connecting to production.
9. Confirm Infor Visual configuration remains unchanged and read-only.
10. Confirm no production MySQL write was issued, no physical print job was sent, and no production deployment files were modified.
11. Inspect Git status. Ensure database dumps, baseline backups, secrets, credentials, and sensitive screenshots are not staged or committed. Preserve unrelated user changes.
12. Produce a final report with counts of discovered/executed/blocked workflows, How-To PDFs created, generated print PDFs saved, screenshot totals, suite restore results, final test baseline verification, original main-DB configuration restoration, and printer restoration.

## Stop conditions

If the original configuration cannot be restored safely, do not guess. Preserve the test-safe state, report the exact file/value and conflict, and request operator intervention. Do not connect to production to test credentials or run a production smoke test.

## Final acceptance

- All workflow execution and documentation is complete or explicitly dispositioned.
- Every completed workflow guide is reproducible from JSON and scripts, with a passing render-and-review record.
- `mtm_receiving_application_test` has been restored to the original full-clone baseline.
- The local application configuration is restored to the original main-database target `mtm_receiving_application`.
- Both app-level printer settings are restored to their original values.
- No production data or schema was modified.
- No physical printing occurred.
- All output artifacts remain in their workflow folders.
