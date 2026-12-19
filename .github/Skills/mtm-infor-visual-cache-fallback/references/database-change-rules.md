# Database change rules — Receiving + Waitlist mirror

## Keep the schemas separate

The Waitlist cache is a dedicated MySQL schema named `mtm_mock`. It contains only cached copies of external Infor VISUAL read shapes; it is not authoritative for Receiving application data.

The Receiving repository's branch `024-database-full-snapshot-clone` is about capturing `mtm_receiving_application` and recreating `mtm_receiving_application_test`. The audited spec explicitly says the snapshot feature changes no application schema. The clone target is case-sensitive and approval-gated. Never fold `mtm_mock` into that target, never re-point the clone utility at the cache, and never place cache tables in the main Receiving transactional schema by default.

## Actual Waitlist artifact convention

Each shape normally requires:

```text
Database/Mock/Tables/visual_<key>_result/create.sql
Database/Mock/Tables/visual_<key>_result/rollback.sql
Database/Mock/Tables/visual_<key>_result_stage/create.sql
Database/Mock/Tables/visual_<key>_result_stage/rollback.sql
Database/Mock/StoredProcedures/sp_visual_<key>_get/create.sql
Database/Mock/StoredProcedures/sp_visual_<key>_get/rollback.sql
Database/Mock/StoredProcedures/sp_visual_<key>_refresh/create.sql
Database/Mock/StoredProcedures/sp_visual_<key>_refresh/rollback.sql
```

The `mtm_mock` build script generates `AllTables.sql`, `AllSPs.sql`, and `AllSeeds.sql` from those per-artifact folders. Run:

```powershell
pwsh -NoProfile -File Database/CopilotScripts/build_mtm_mock_masters.ps1
pwsh -NoProfile -File Database/CopilotScripts/build_mtm_mock_masters.ps1 -Check
```

Do not hand-edit the generated master files.

## Shape schema

- The live result and stage twin have identical physical schema.
- The stage table is not read by clients.
- Refresh procedures load the complete new payload into stage, validate count/shape, and atomically rename stage/live names.
- Do not add persistent `_prev` tables. The `_prev` identifier is transient inside the single atomic rename statement.
- Add required indexes based on the actual predicates and sort order used by the get procedure.
- Define nullable/required columns based on the source query and its true data behavior, not on mock fixture examples.
- Use `refreshed_utc` and `is_seed_content` consistently with the existing cache metadata.
- The get procedure must return the same projection contract as the live query. Keep freshness metadata outside the get result and expose it through the status/freshness procedure.
- One `sp_visual_read_shape_freshness_get` `UNION ALL` branch per shape is mandatory. The metadata procedure already introspects `information_schema`, so inspect it before adding redundant per-shape discovery code.

## SQL version and compatibility

- Waitlist mirror scripts are documented as MySQL 5.7 compatible.
- The audited Receiving clone research records MySQL Community Server 8.0.46.
- Test the new SQL against the actual supported cache server version (and any compatibility target specified by the deployment). Do not assume tests on a newer server prove compatibility with 5.7.
- Verify `JSON` extraction, `DELIMITER` execution, `SIGNAL SQLSTATE`, `RENAME TABLE`, collations, default expressions, date/time types, precision, and procedure parameter/result-set behavior.
- Consider the Receiving application's existing `MySql.Data` provider separately from Waitlist's `MySqlConnector`; do not introduce a provider change accidentally.

## Object registration and descriptions

- Every new SQL artifact has `create.sql` and `rollback.sql`.
- Update `Database/Mock/Bootstrap/update_table_descriptions.sql`.
- Regenerate `Database/Mock/AllTables.sql`, `AllSPs.sql`, and `AllSeeds.sql` with `build_mtm_mock_masters.ps1`.
- Run the Waitlist database aggregate registration and shape completeness tests.
- Run actual deployment against a disposable database and verify every object after creation.
- The current mirror implementation uses tables and stored procedures. Views/functions are not part of the current per-shape pattern; add them only if the source model genuinely requires them.

## Seeds

A baseline seed is an explicit design decision, not a substitute for a refresh. If used:
- mark rows as seed content using the established metadata;
- expose seed-only state to the status surface;
- use clearly identified non-production fixture values;
- never seed invented real-looking production identifiers;
- keep empty-result semantics valid when the mirror has no rows.

## Safety and rollback

Never point a SQL execution or deployment helper at a production schema by default. For tests, use a disposable schema on a local/test MySQL instance. Capture the pre-change schema and object inventory. Rollbacks must be reviewed before deployment; atomic table swaps do not provide a complete rollback for every destructive schema migration. Do not use `DROP`, broad `DELETE`, `TRUNCATE`, or destructive `ALTER` without the user's explicit approval and a recovery plan.
