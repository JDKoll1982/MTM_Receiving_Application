# Implementation status and resume plan

Last Updated: 2026-12-19

This file is the resume point for the `mtm-infor-visual-cache-fallback` skill. Read it first on the
work PC, then verify the facts against the current checkouts before editing anything (the skill's
rule "inspect before changing" still applies).

## Repository state at the last session (2026-12-19)

| Repository | Branch | HEAD before the implementation work | Audit revision in `source-audit.md` |
|---|---|---|---|
| `MTM_Receiving_Application` | `024-database-full-snapshot-clone` | `ac6204807d09c144931c658f2d2e0a5fc8896c70` | `ac6204807d09c144931c658f2d2e0a5fc8896c70` (matches) |
| `MTM_Waitlist` | `master` | `3a1d499f3f7b6c49ea27ee9da29af8bd6ec71101`; remote had moved to `bc5471f4` (the audit revision) before push | `bc5471f48deee80ffd1c4fd82449f9c59a32d7a2` (matches after rebase) |
| `MTM_WIP` | `master` | `9bcbcc6de59f29aae9e257d24651ad889f5dca38` | `8201656337ba92c6bbdff12a7bb0f3e10f49fc0d` (moved; audit SHA not present locally) |

The implementation below was completed in the working trees of `MTM_Waitlist` and
`MTM_Receiving_Application` and then committed/pushed on 2026-12-19. On the work PC, run
`git log -1 --oneline` in both repositories and use the commits from that date as the baseline.

The local `MTM_WIP` checkout was clean and unchanged.

## Decisions already approved by the user (do not re-ask)

- **Integration boundary:** Option A - direct `mtm_mock` mirror reads from the Receiving app through
  its own MySQL adapter. Option B (HTTP `/api/visual`) remains unavailable because the Waitlist
  endpoint still serves `MOCK-*` fixtures.
- **Scope:** every code path that directly interacts with the MTMFG database should be supported.
- **Transaction snapshot horizon:** 24 months for transaction/receipt-derived shapes (operator
  decision 2026-12-19); master-data shapes hold the complete table.
- **Scanner transfer:** `ScannerTransferExistsAsync` is **excluded** - the module scanner drives
  Visual through UI automation and cannot work while Visual is down. Its live SQL file
  `28_ScannerTransferTransactionLookup.sql` is also missing from the repository.
- **`mtm_mock` connection on Receiving:** `MTM_MOCK_DB_CONNECTION_STRING` first; otherwise the
  app's configured `ConnectionStrings:MySql` with the database rewritten to `mtm_mock`.
- **JSON mock mode** (`UseInforVisualMockData`) remains a separate development/test mode and is not
  reinterpreted as outage cache mode.

## Completed - Batch 1: Waitlist producer side (`MTM_Waitlist`)

32 new shapes were added to `MTM_Waitlist.Mock/Services/VisualReadShapeCatalog.cs` (the catalog now
has 44 shapes: the original 12 plus the new Receiving/Reconciliation shapes). The shipped keys are
the 32 entries in `InforVisualCacheShapeCatalog.ShapeKeys` on the Receiving side:

- `receiving_po_with_parts` (extended with `HeaderPromiseDate`, `HeaderDesiredRecvDate`,
  `FreeOnBoard` so `Dao_InforVisualPO` maps the same columns as the live query)
- `receiving_po_exists`, `receiving_part_by_number`, `receiving_part_description_search`,
  `receiving_po_unique_parts_on_hand`, `receiving_part_id_search`, `receiving_vendor_search`,
  `receiving_customer_search`, `receiving_location_search`, `receiving_locations_in_range`,
  `receiving_part_exists`, `receiving_location_exists`, `receiving_purchase_orders_by_part`,
  `receiving_outside_service_by_part`, `receiving_outside_service_by_vendor`,
  `receiving_outside_service_by_vendor_part`, `receiving_vendor_parts`, `receiving_part_die`,
  `receiving_dies_in_location_range`, `receiving_material_current_stock`,
  `receiving_material_incoming_supply`, `receiving_material_associated_part_runs`,
  `receiving_recent_receivers`, `receiving_location_evidence`,
  `receiving_delivery_schedule_lines`, `receiving_analytics_history`,
  `receiving_analytics_forecast`, `receiving_analytics_coverage`,
  `receiving_po_line_spec_matches` (consolidated live contract covering the six
  `22`-`27_SearchPurchaseOrderLineSpecs*.sql` variants), `reconciliation_transfer_movements`,
  `reconciliation_location_balances`, `reconciliation_receiving_receipts`.

Waitlist files created/modified:

- `MTM_Waitlist.Mock/Models/VisualReadShapeModule.cs` and `...Extensions.cs`: added
  `ModuleReceiving` / `ModuleReconciliation`.
- `MTM_Waitlist.Mock/Services/VisualReadShapeCatalog.cs`: the 32 catalog entries.
- `MTM_Waitlist.Mock.Service/Services/VisualShapePayloadSource.cs`: `byte[]` values now travel as
  Base64 so the PO line spec `BinaryBits` column can be stored as `LONGBLOB`.
- `Database/InforVisual/Queues/Module_Receiving/Queries/` and
  `Database/InforVisual/Queues/Module_Reconciliation/Queries/`: cleaned live query copies; the PO
  line spec shape uses one consolidated `22_SearchPurchaseOrderLineSpecs_Unified.sql`.
- `Database/InforVisual/Queues/Module_Mock/Populations/<shape>_population.sql`: 32 set-based
  population queries (24-month transaction window where applicable).
- `Database/Mock/Tables/visual_<shape>_result/` and `_result_stage/`: create + rollback for every
  shape (64 table folders).
- `Database/Mock/StoredProcedures/sp_visual_<shape>_{get,refresh}/`: create + rollback for every
  shape (refresh procedures use a 6-digit tally covering 0..999,999 rows).
- `Database/Mock/StoredProcedures/sp_visual_read_shape_freshness_get/create.sql`: one `UNION ALL`
  branch per new shape (32 added).
- `Database/Mock/Bootstrap/update_table_descriptions.sql`: descriptions for the new tables, plus a
  follow-up block for the three columns added to `receiving_po_with_parts`.
- `Database/Mock/AllTables.sql` and `AllSPs.sql`: regenerated with
  `Database/CopilotScripts/build_mtm_mock_masters.ps1`; `-Check` passes.
- `MTM_Waitlist.csproj` and `MTM_Waitlist.Mock.Service/MTM_Waitlist.Mock.Service.csproj`: content
  shipping for the new `Module_Receiving` / `Module_Reconciliation` script folders.
- Waitlist tests updated: `ShapeAdditionNoDowntimeTests` (44 keys; fallback audit scoped to
  Waitlist-served modules), `VisualReadRouteAuditTests`, `RefreshShapeCatalogProviderTests`,
  `ServiceApiTests`, `ServiceStartupTests`, `EmployeeByNumberShapeParityTests`,
  `WorkOrderSearchShapeParityTests`.

Excluded from shapes (documented, do not add without a new contract): `TestConnectionAsync`
(probe), `GetSameDayReceivingQuantityAsync` (no live query; returns 0), `GetRemainingQuantityAsync`
(derived from `GetPOWithPartsAsync`), reconciliation 18a candidate-pair precheck (optimisation only;
18b performs the same filter), orphan scripts `15_`, `32_GetInventoryDiscrepancyPartProfile`, `33_`
(no code references), and `ScannerTransferExistsAsync`.

## Completed - Batch 2: Receiving application (`MTM_Receiving_Application`)

New folder `Module_Core/Data/InforVisual/Cache/`:

- `Model_InforVisualReadStatus.cs`, `Model_InforVisualQueryResult.cs`
- `Service_InforVisualErrorClassifier.cs` (same narrow SQL error-number set as Waitlist)
- `Interface_InforVisualConnectivityProbe.cs` + `Service_InforVisualConnectivityProbe.cs`
- `Interface_InforVisualReachabilityDetector.cs` + `Service_InforVisualReachabilityDetector.cs`
- `Service_InforVisualProbeHost.cs` (30s live / 5m cached; startable from App start)
- `Service_InforVisualMirrorConnectionProvider.cs` (env var then app MySQL settings -> `mtm_mock`)
- `Interface_InforVisualMirrorReader.cs` + `Service_InforVisualMirrorReader.cs` (MySql.Data)
- `Interface_InforVisualQueryGateway.cs` + `Service_InforVisualQueryGateway.cs`
- `Helper_InforVisualRowData.cs` (materialized rows -> `DbDataReader` so DAO mapping code is shared)
- `InforVisualCacheShapeCatalog.cs` (the 32 shape keys; derives `sp_visual_<key>_get`)

DAO routing (contracts preserved; `Model_Dao_Result` still returned):

- `Dao_InforVisualConnection.cs`: all read methods routed except `ScannerTransferExistsAsync`
  (excluded) and `TestConnectionAsync` (connection test only). Includes the six-in-one PO line
  spec search, the scalar existence checks, delivery schedule and analytics.
- `Dao_InforVisualReceiver.cs`: `GetRecentReceiversAsync`.
- `Dao_InforVisualPart.cs`: `GetByPartNumberAsync`, `SearchPartsByDescriptionAsync` (with
  optional `PartType` read because the live query does not project it).
- `Dao_InforVisualPO.cs`: `GetByPoNumberAsync`, `ValidatePoNumberAsync`.
- `Module_Reconciliation/Data/Dao_ReconciliationInforVisual.cs`: all three reads; the 18a
  candidate-pair precheck was removed from the live path.
- DI: `Infrastructure/DependencyInjection/CoreServiceExtensions.cs`,
  `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`; probe host started in
  `App.xaml.cs` after `_host.StartAsync()`.

Fallback-routing tests added (each Infor Visual call has a test):

- `MTM_Receiving_Application.Tests/Unit/Module_Core/Data/InforVisual/Service_InforVisualReachabilityDetectorTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_Core/Data/InforVisual/Helper_InforVisualRowDataTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_Core/Data/InforVisual/Service_InforVisualQueryGatewayTests.cs`
  (live connection failure reads mirror, cached detector skips live, missing script/cancellation
  surface without mirror, mirror failure surfaces).
- `MTM_Receiving_Application.Tests/Unit/Module_Core/Data/InforVisual/InforVisualDaoFallbackRoutingTests.cs`
  (one test per routed DAO method: 28 `Dao_InforVisualConnection` calls, 1 receiver, 2 PO DAO,
  2 part DAO, 3 reconciliation DAO = 36 tests).
- `MTM_Receiving_Application.Tests/Unit/Module_Core/Data/InforVisual/Service_InforVisualConnectFallbackTests.cs`
  (one test per DB-backed `IService_InforVisual` method = 28 tests, including
  `GetRemainingQuantityAsync` through `receiving_po_with_parts`).
- `MTM_Receiving_Application.Tests/Unit/Module_Core/Data/InforVisual/InforVisualFallbackSurfaceAuditTests.cs`
  (DAO shape keys equal the shared 32-shape catalog; `new SqlConnection(` appears only in the
  gateway, the probe, and the two approved live-only methods in `Dao_InforVisualConnection`).
- `Service_InforVisualQueryGateway.BoundConnectAttempt` now also disables SqlClient's blind
  connect retry (`ConnectRetryCount = 0`), matching the probe's fast-fail behaviour.

## Verification done on 2026-12-19

- Waitlist app builds clean; `Module_Mock` + `Module_Mock_Service` tests after rebasing onto
  `bc5471f4`: **374 passed, 0 failed, 2 skipped**; `build_mtm_mock_masters.ps1 -Check` passes.
- Disposable MySQL validation of all 32 shapes (create tables/procedures, empty refresh, get with
  no rows, payload round-trip for `receiving_po_with_parts`, `receiving_po_line_spec_matches`
  Base64/status filter, `receiving_analytics_history`, rollback) - **0 failures**; disposable DB
  dropped. No production SQL was run.
- Receiving `dotnet build MTM_Receiving_Application.csproj`: **0 warnings, 0 errors**.
- Receiving unit tests: **2988 passed, 0 failed, 2 skipped** (Infor Visual subset includes the
  new per-call fallback tests: 77 in `Module_Core.Data.InforVisual`). On this machine the test
  project hit the pre-existing MAX_PATH copy failure from
  `MTM_Receiving_SpecKit_Companion_Prompt_Pack`; it was validated with a shortened temporary
  output path (restored afterwards). On the work PC use the plain
  `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` first.
- Integration tests requiring the configured live sources were skipped (10 receiver integration
  tests). Live SQL Server / Infor VISUAL parity validation has not been run.

## Work PC session - 2026-12-19 (Phase 8 complete)

Repository state on the work PC:

- `MTM_Receiving_Application`: branch `024-database-full-snapshot-clone`, HEAD
  `6074562f81d00fdb79e2a84ffd71aa8c97ea983b`, clean.
- `MTM_Waitlist`: `master` fast-forwarded from audit revision `bc5471f4` to `origin/master`
  `1165d44b461212b43d9a821cd2be3eca72039435` (`Add Receiving and Reconciliation cache shapes to mock mirror`), clean.
- `MTM_WIP`: `master` at `8201656337ba92c6bbdff12a7bb0f3e10f49fc0d` with a pre-existing unstaged
  `Directory.Build.props` change; left untouched.

Phase 8 status surface implemented (no SQL, schema or deployment change):

- New cache contracts/services in `Module_Core/Data/InforVisual/Cache/`:
  `Model_InforVisualMirrorFreshness`, `Interface_InforVisualMirrorFreshnessReader`,
  `Service_InforVisualMirrorFreshnessReader` (calls `sp_visual_read_shape_freshness_get` through
  `Interface_InforVisualMirrorReader` with `p_shape_key`), `Model_InforVisualCachedDataSnapshot`,
  `Interface_InforVisualCachedDataStatusProvider`, `Service_InforVisualCachedDataStatusProvider`
  (latest successful refresh, age via `TimeProvider`, seed-only state; freshness failures leave
  age unknown and never throw).
- `Service_InforVisualProbeHost` takes an optional status provider and refreshes it after every
  probe; `CoreServiceExtensions.RegisterInforVisualServices` registers the freshness reader and
  status provider and wires it into the probe host.
- Shell notice: `ViewModel_Shared_InforVisualCacheNotice` (Module_Shared) plus `CachedDataInfoBar`
  in `MainWindow.xaml` (Warning, non-closable, below `StatusInfoBar`, `x:Bind`). Hidden when
  Live/Unknown and while `UseInforVisualMockData` is enabled; messages cover last mirror refresh
  local time and age, baseline seed-only content, and unknown freshness.
- Tests added (18 cases): `Service_InforVisualMirrorFreshnessReaderTests`,
  `Service_InforVisualCachedDataStatusProviderTests`, `Service_InforVisualProbeHostTests`,
  `ViewModel_Shared_InforVisualCacheNoticeTests`.

Verification on the work PC:

- `dotnet build MTM_Receiving_Application.csproj`: succeeded, 0 warnings, 0 errors.
- Targeted Phase 8 + Infor Visual cache + ConventionGuard tests: 106 passed, 0 failed.
- Full `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`:
  3,202 passed, 303 skipped, 1 failed. The failure is the pre-existing unrelated
  `StoredProcedureCoverageTests.EveryProcedure_ShouldBeNamed_ByATest`: six dunnage procedures
  (`sp_Dunnage_PartAliases_*`, `sp_Dunnage_PartLinks_*`) have no test naming them. Integration tests
  that need configured live sources remain skipped.

## Deployment - 2026-12-20: shared `mtm_mock` updated

Approved by the user ("push the database artifacts" and "only the mtm_mock, leave the receiving
app db alone"). Only `mtm_mock` was deployed. `mtm_receiving_application` was left unchanged
(verified before/after: 54 base tables, 262 routines, 3 triggers). No Receiving-app tables or
procedures were part of this change.

- Pre-deploy backup: `C:\Users\jkoll\AppData\Local\MTM\DatabaseBackups\mtm_mock_pre_deploy_20261220-092055.sql`
  (12.63 MB, full `mtm_mock` dump).
- Command: `Database/CopilotScripts/deploy_mtm_mock.ps1 -Server 172.16.1.104 -Port 3306 -User root -SkipSeedCapture`.
  `-SkipSeedCapture` was used because the plant `mtm_mock` is a warm shared mirror: the committed
  seed was applied as-is and the Waitlist working tree stayed clean. Tables use
  `CREATE TABLE IF NOT EXISTS`; procedures are dropped and recreated by their create scripts;
  seeds use `INSERT IGNORE`.
- Result on `172.16.1.104` `mtm_mock`: 91 base tables (all 90 repo mock table artifacts plus the
  existing `deployment_seed_ledger`), 92 routines (all 92 repo procedure artifacts), 0 views,
  0 triggers.
- Verification:
  - every one of the 90 repo table artifacts and 92 repo procedure artifacts exists on the server;
  - `sp_visual_read_shape_metadata_get(NULL)` and `sp_visual_read_shape_freshness_get(NULL)` each
    return 45 shape rows;
  - `sp_visual_read_shape_metadata_get('receiving_po_with_parts')` reports the mirror table, stage
    table, get procedure and refresh procedure all present;
  - the 13 pre-existing mirror result tables kept their row counts (no data loss); the 32 new
    Receiving/Reconciliation mirrors exist and are empty until their first refresh;
  - `Database/CopilotScripts/build_mtm_mock_masters.ps1 -Check` passes; Waitlist working tree is clean.

## Log triage and fixes - 2026-12-20

The first refresh cycle against the deployed 45-shape catalog logged `Succeeded=24, Skipped=3, Failed=18`
(`X:\Software Development\service_daily_2026_12_20.jsonl`). Root causes and fixes in the `MTM_Waitlist`
working tree:

- **Date serialization (partly superseded — see "Second pass" below):** `VisualShapePayloadSource` sent
  dates as ISO-8601 `"O"` text. Changed to `yyyy-MM-dd HH:mm:ss.ffffff`; unit test added in
  `VisualShapePayloadSourceTests`. NOTE: this was not the real cause of the MySQL failures; the broken
  `CAST(NULLIF(...) AS DATETIME)` expression was. The space format is still the cleaner payload form.
- **Column widths narrower than the live source** (33 columns across the new shapes: UOM/site/warehouse
  10-12 chars, `DieNumber`/`DieLocation` 30 vs nvarchar(80), `Dimensions`, `DimensionExpression`, etc.).
  Catalog types, both mirror tables, get-procedure parameter widths and `update_table_descriptions.sql`
  are aligned to the source metadata (`sys.dm_exec_describe_first_result_set`).
- **`receiving_po_unique_parts_on_hand`**: live query returns `VendorCode` (missing from catalog, tables,
  both procedures, population); its population also had an `INNER JOIN POMerge pm ON 1 = 1` cross join.
  Catalog/tables/procedures/descriptions now carry `vendor_code` (with a guarded `ADD COLUMN` for the
  already-deployed mirror); population rewritten to join per PO and match the live output (verified for
  PO-073810: 5 rows, identical values).
- **Population SQL syntax**: `receiving_location_search` / `receiving_locations_in_range` omitted the
  `MaxResults` input column from the payload (schema validation error); `receiving_material_incoming_supply`
  used `ORDER BY` expressions not in the `SELECT DISTINCT` list (SQL Server error 145); the
  `receiving_location_evidence` population used reserved keyword `LineNo` (error 156) and did not alias
  `AnchorDate AS ReceivedDate`. All fixed and metadata-validated.
- **Command timeout**: `VisualQueryExecutor` used a 15 s command timeout, so `die_search` (~113 s),
  `receiving_po_unique_parts_on_hand` (~40 s), `receiving_location_evidence` (~33 s) and
  `reconciliation_location_balances` (~22 s) were classified as unreachable/timeout. The executor now
  accepts a command timeout; the refresh service registers 300 s
  (`ServiceHostBuilder.RefreshQueryCommandTimeoutSeconds`), the in-app default stays 15 s.
- **`max_allowed_packet`**: `reconciliation_transfer_movements` (102 MB), `reconciliation_location_balances`
  (~106 MB) and `receiving_location_evidence` (~115 MB) exceed the server's 64 MB limit. On 172.16.1.104:
  `SET PERSIST max_allowed_packet = 268435456` (verified global + persisted). Revert with
  `SET PERSIST max_allowed_packet = 67108864`.
- **Redeployed** the corrected `mtm_mock` artifacts to 172.16.1.104 (`deploy_mtm_mock.ps1
  -SkipSeedCapture`); pre-redeploy backup:
  `C:\Users\jkoll\AppData\Local\MTM\DatabaseBackups\mtm_mock_pre_redeploy_20261220-100509.sql`.
  Verified: 91 tables/92 routines, metadata/freshness both 45 rows, widths and `vendor_code` present on
  both result and stage twins, `mtm_receiving_application` unchanged (54/262/3).
- **Waitlist tests**: full `MTM_Waitlist.Tests` 3,352 passed, 0 failed, 68 skipped; solution build clean
  (only pre-existing `ServiceShellWindow.xaml.cs(209,15)` warning).
- **Still required**: publish/redeploy `MTM_Waitlist.Mock.Service` to the service host (172.16.1.104, per
  `docs/operations/operations-mock-service-deploy-and-run.md` / `install-mock-service.ps1 -Publish`) so the
  binary carries the date-format and 300 s command-timeout fixes, then trigger a refresh cycle and review
  the new log.

## Second pass - newest log review (17:39-17:41 UTC cycle)

The service host's newest cycle (44 shapes: 25 succeeded, 17 failed, 2 skipped, 1 excluded at startup)
showed the running service was still an **old build**: its catalog lacked `vendor_code` (so
`receiving_po_unique_parts_on_hand` was excluded against the updated mirror), its population scripts still
had the `MaxResults`/`LineNo`/`ORDER BY` errors, and the 15 s command timeout still applied
(`die_search`, `reconciliation_location_balances`). Those four items were already fixed in the working tree
and the 10:08 publish output (`bin\publish\win-x64`) — the host must be re-installed from it.

The **genuine remaining bug** was the MySQL date cast. Reproduced on the 172.16.1.104 MySQL 8.0.46:
`CAST(NULLIF('<any datetime text>', 'null') AS DATETIME)` returns NULL + warnings 1292 for BOTH ISO
`T` text and space-separated text; `CAST(COALESCE(NULLIF('<text>', 'null'), NULL) AS DATETIME|DATE)`
works for both forms and preserves NULL.

- Rewrote all 41 `CAST(NULLIF(JSON_UNQUOTE(JSON_EXTRACT(...)), 'null') AS DATETIME|DATE)` sites across
  16 refresh procedures to `CAST(COALESCE(NULLIF(..., 'null'), NULL) AS DATETIME|DATE)`.
- Regenerated `Database/Mock/AllSPs.sql` (`build_mtm_mock_masters.ps1 -Check` passes).
- Verified with a scratch local database (127.0.0.1 MySQL 8.0.46): deployed
  `visual_receiving_po_with_parts_result` + `_stage` + the fixed refresh procedure and called it with a
  JSON payload carrying `T`-format dates, a space-format date and NULLs — rows loaded, dates parsed,
  NULLs preserved; scratch database dropped.
- Waitlist tests after the change: 3,352 passed, 0 failed, 68 skipped.
- Backed up and redeployed `mtm_mock` to 172.16.1.104 (backup
  `C:\Users\jkoll\AppData\Local\MTM\DatabaseBackups\mtm_mock_pre_castfix_20261220-115628.sql`); remote
  `information_schema.ROUTINES` shows 0 remaining `CAST(NULLIF(... AS DATETIME|DATE))` definitions and
  the fixed `COALESCE` casts. `max_allowed_packet` is still 268435456 (persisted).
- Schema drift check: catalog-derived columns vs remote `information_schema.COLUMNS` for all 45 shapes on
  both `_result` and `_result_stage` tables — 0 drift.
- Publish output population scripts match the repo (45 files, sha256 identical) and the published DLL
  (10:08) contains the new date format. No service source changed this pass, so no republish was needed.

## What to do next (in order)

1. **Live parity and refresh validation against Infor VISUAL.** On the plant network:
   refresh each shape through the Waitlist service, confirm row counts stay under the 999,999
   tally cap and the refresh duration is acceptable, then compare live vs cached output for each
   shape. Watch the known parity caveats:
   - MySQL `LIKE` vs SQL Server `LIKE` (case/`[`/`%`/`_` handling) on search shapes
     (`receiving_part_id_search`, `receiving_vendor_search`, `receiving_customer_search`,
     `receiving_location_search`, `receiving_po_line_spec_matches`).
   - 24-month transaction horizon applies to `receiving_recent_receivers`,
     `receiving_location_evidence`, `receiving_delivery_schedule_lines`,
     `receiving_analytics_history`, `receiving_analytics_coverage`,
     `reconciliation_transfer_movements`, `reconciliation_location_balances`,
     `reconciliation_receiving_receipts`, and the PO line spec candidates.
   - `receiving_location_evidence` precomputes anchors per receipt date; results for a date with
     no receipt anchor are limited to the no-date anchor row.
   - `receiving_delivery_schedule_lines` carrier search uses the stored carrier key column.
   - `receiving_material_associated_part_runs` time-relative flags (`IsFutureOrTodayRun`,
     `IsCurrentlyRunning`) are computed at refresh time.
2. **Decide on baseline seeds.** No seeds were created for the new shapes. If the service
   requires a seed baseline before first refresh, add it only with explicit approval and never
   fabricate production-like identifiers.
3. **Update documentation / final report.** Record the final test results, deployment order,
   rollback steps and unresolved questions per Phase 10 of `SKILL.md`.

## Known script issue fixed in the skill package

`scripts/Get-MtmReceivingVisualOperationInventory.ps1` had a trailing comma in its hashtable
(`UsesJsonMockMode = ...),`) that caused a parse error under PowerShell 7; it has been corrected so
the Phase 1 inventory script runs directly on the work PC.
