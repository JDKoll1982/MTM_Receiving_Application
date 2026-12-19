---
name: mtm-infor-visual-cache-fallback
description: Extend the MTM Receiving Application to use the MTM_Waitlist live-first Infor VISUAL cache fallback, including mock-service refresh shapes, MySQL mirror tables and stored procedures, application integration, tests, and safe database deployment.
---

# MTM Infor VISUAL Cache Fallback

## Mission

Enable the MTM Receiving Application to answer eligible Infor VISUAL reads from the same shared, database-backed cache used by MTM_Waitlist when the live Infor VISUAL server is unreachable.

The implementation must reuse the Waitlist cache contract and refresh pipeline where practical. It must preserve Receiving's current application contracts, JSON mock-data mode, MySQL application database, and read-only Infor VISUAL access.

This is a multi-repository change. The refresh service and its cache schema live in `MTM_Waitlist`; the caller integration lives in `MTM_Receiving_Application`. `MTM_WIP` is a secondary reference, not the authoritative cache implementation.

## Resume here (read first)

Phases 1-7 are **already implemented and committed** (2026-12-19) across `MTM_Waitlist` and
`MTM_Receiving_Application`. Do **not** redo the shape catalog, mirror SQL, or DAO routing work.
Read `references/implementation-status.md` for the completed inventory, approved decisions,
verification results, and the ordered remaining work list (Receiving test run, Phase 8 cached-data
status notice, mirror deployment, live parity validation, seed decision, final report). Verify the
current commits and working trees in all three repositories before relying on the recorded state.

## Required repositories and revisions

Inspect these exact repositories before changing anything:

1. **Waitlist reference and refresh-service owner**
   - `https://github.com/JDKoll1982/MTM_Waitlist`
   - Default branch: `master`
   - Initial audit revision: `bc5471f48deee80ffd1c4fd82449f9c59a32d7a2`
   - Primary folders: `MTM_Waitlist.Mock.Service/`, `MTM_Waitlist.Mock/`, `Module_Mock/`, `Database/Mock/`, `Database/InforVisual/Queues/`, `MTM_Waitlist.Tests/Module_Mock/`, and `MTM_Waitlist.Tests/Module_Mock_Service/`.
2. **Receiving target**
   - `https://github.com/JDKoll1982/MTM_Receiving_Application/tree/024-database-full-snapshot-clone`
   - Required branch: `024-database-full-snapshot-clone`
   - Initial audit revision: `ac6204807d09c144931c658f2d2e0a5fc8896c70`
3. **WIP comparison**
   - `https://github.com/Manitowoc-Tool-and-Manufacturing/MTM_WIP`
   - Default branch: `master`
   - Initial audit revision: `8201656337ba92c6bbdff12a7bb0f3e10f49fc0d`

Record the actual checked-out branch, commit SHA, and working-tree status before every implementation session. If the branches have moved since this audit, re-read the source and regenerate the inventories before relying on the recorded details.

## Critical architectural findings

### Waitlist is the authoritative database-cache pattern

The shared algorithm is in `MTM_Waitlist.Mock/Services/VisualReadFallback.cs`. It uses a classified live read and reads a shape-specific MySQL stored procedure only when the live source is confirmed unreachable.

Its key behavior is intentional:

1. A successful live query wins, including a legitimate empty result.
2. Only a classified unreachability result permits the MySQL mirror fallback.
3. Query syntax, permission, configuration, and other genuine errors surface; cached rows must not mask them.
4. The reachability detector owns the outage verdict. Once its state is `Cached`, reads can go directly to the mirror instead of repeating a long failed connect attempt.
5. The detector uses hysteresis: two consecutive failures move to `Cached`; one successful probe returns to `Live`.
6. The probe runs independently of the query path and detects recovery. A read's own failure must not independently force the global detector into `Cached`.

The refresh service is catalog-driven. `RefreshEngine` requests one complete population payload per enabled shape and `MockMirrorRefreshWriter` calls that shape's MySQL refresh procedure. The refresh procedure stages all rows, validates the staged count, and atomically swaps the stage/live tables. An unreachable source or failed refresh leaves the last good mirror intact.

### Receiving currently has JSON mock mode, not the Waitlist cache fallback

In the audited Receiving branch:

- `Service_InforVisualConnect` uses `_appSettings.GetUseInforVisualMockData()` and branches into JSON-backed mock data.
- `Service_InforVisualMockDataCatalog` loads `Module_Settings.Core/Defaults/inforvisual-mock-data.json` and the runtime `inforvisual.mock-runtime.json`.
- This mock-data mode is an explicit development/test data mode, not an automatic live-then-shared-cache fallback.
- `Helper_Database_ServerFallback` chooses a reachable MySQL server for the application's database. It does not cache Infor VISUAL query results.
- `GetSameDayReceivingQuantityAsync` currently returns `0` in live mode and logs that the required Infor query has not been implemented. Do not add a cache shape for it until a real live query contract exists.
- `GetRemainingQuantityAsync` derives its result from `_dao.GetPOWithPartsAsync`; once the PO read is routed through a fallback shape, this derived calculation can inherit the same fallback without a duplicate shape.

Keep explicit JSON mock mode separate from network-outage cache mode. Do not silently reinterpret `UseInforVisualMockData` as "use cache if Visual is down."

### WIP is a secondary reference, not the mirror implementation

`MTM_WIP.Data.Visual.ServiceDataVisualSource` demonstrates a live-first source wrapper and `ServiceDataVisualQueryClient` demonstrates an HTTP client for the Waitlist service's `/api/visual` surface.

However, the audited `MTM_Waitlist.Mock.Service/Api/VisualQueryFixtures.cs` endpoint is currently populated with obviously fake `MOCK-*` values. Its source comments explicitly state that populating those fixtures from the mirrored cache is a later change. Do not describe or use that endpoint as an existing database-backed Receiving cache without implementing and testing that integration.

The WIP `ServiceDataVisualSource` also remembers the first live-probe result for the lifetime of the source instance. Use Waitlist's detector/probe lifecycle for outage hysteresis and recovery unless a deliberate, documented alternative is approved.

## Non-negotiable operating rules

- Inspect before changing. Trace real call paths and SQL contracts; do not guess from names.
- No guessed schema or stored procedure signatures.
- No production SQL, schema deployment, DML, restore, truncate, or destructive database operations.
- Use a disposable MySQL database for SQL integration tests.
- Do not modify the Receiving snapshot-clone script's source/target safety contract.
- Do not let snapshot-clone `Apply` target `mtm_mock`, `mtm_receiving_application`, or any database other than the exact existing approved target `mtm_receiving_application_test`.
- Never write to Infor VISUAL. Preserve `ApplicationIntent=ReadOnly` checks in the Receiving DAOs.
- No secrets in source, reports, generated files, test logs, or Git.
- Before each logically distinct code, project-reference, configuration, SQL, or deployment change, present the proposal and use VS Code `askUser`. Do not group unrelated changes into one approval.
- Do not commit, push, create a PR, publish, install, or deploy without explicit user instruction.
- Clearly label facts as `verified`, `inferred`, or `not verified`.

## Phase 1 — Confirm repository facts

1. Verify all three revisions and clean/dirty working trees.
2. Run `Get-MtmRepoInventory.ps1` against all local checkouts.
3. Run `Get-MtmReceivingVisualOperationInventory.ps1` against the target repository.
4. Run `Test-WaitlistVisualMirrorCompleteness.ps1` against the Waitlist checkout.
5. Inspect the actual current files again. The source audit records the revisions examined, not a guarantee that `master` has not changed.

## Phase 2 — Trace the Waitlist implementation

Trace and document the real contracts in these files:

- `MTM_Waitlist.Mock/Services/VisualReadFallback.cs`
- `MTM_Waitlist.Mock/Services/VisualQueryExecutor.cs`
- `MTM_Waitlist.Mock/Services/VisualReadShapeCatalog.cs`
- `MTM_Waitlist.Mock/Models/VisualReadShape.cs`
- `MTM_Waitlist.Mock/DependencyInjection/MockServiceRegistrationExtensions.cs`
- `MTM_Waitlist.Mock/Services/VisualReachabilityDetector.cs`
- `MTM_Waitlist.Mock.Service/Services/RefreshEngine.cs`
- `MTM_Waitlist.Mock.Service/Services/VisualShapePayloadSource.cs`
- `MTM_Waitlist.Mock.Service/Services/MockMirrorRefreshWriter.cs`
- `MTM_Waitlist.Mock.Service/Services/RefreshShapeCatalogProvider.cs`
- `MTM_Waitlist.Mock.Service/Services/ServiceHostBuilder.cs`
- `MTM_Waitlist.Mock/Services/MySqlVisualShapeFreshnessReader.cs`
- `Module_Mock/Views/ReadStatusIndicator.xaml` and `.xaml.cs`

Answer:

- How the service starts, schedules refreshes, and persists service configuration.
- How it resolves the `mtm_mock` connection without storing a password.
- How each live query is executed and how error categories are classified.
- How the app probes and transitions `Unknown`, `Live`, and `Cached`.
- How a cache get procedure preserves the same result columns, row mapping, and sort order as the live read.
- How refresh payloads are built from set-based population queries.
- How tables, stage tables, get/refresh procedures, shape metadata, and freshness are validated.
- How manual refresh, status, service authorization, logging, deployment, and tests work.

## Phase 3 — Classify every Receiving operation

Use `references/receiving-operation-inventory.md` as the starting inventory; verify it against the current target source.

For every `IService_InforVisual` method, record:

- service method and caller(s)
- backing DAO method(s)
- live SQL file or inline command
- request parameters and result DTO/DataTable columns
- current JSON mock branch
- whether the operation is a real Infor read, a derived calculation, a validation helper, or currently unimplemented
- whether a complete bounded population can be refreshed
- estimated row volume and refresh cadence
- whether stale data would be safe and useful
- dependencies on other shapes

Do not make every service method a cache shape by default. Derived methods should reuse a lower-level shape where possible. Do not cache TestConnection as data. Do not add a shape for `GetSameDayReceivingQuantityAsync` until a real query exists.

## Phase 4 — Decide the application integration boundary

Before editing, compare these options and document the decision:

### Option A — Direct mirror reads (closest to Waitlist)

The Receiving application reads the `mtm_mock` get procedures through a dedicated MySQL connection/adapter. The refresh service remains the producer of the mirror. The Receiving application uses the same shape key, input contract, and result projection as the service.

Advantages:
- closest match to the existing Waitlist cache read path
- no need for an HTTP request on every cached read
- can preserve the caller's existing DAO/service API

Risks:
- Receiving currently uses `MySql.Data` and its own `Helper_Database_StoredProcedure` / `Helper_Database_Variables`; Waitlist uses `MySqlConnector` and `IMySqlHelperServer`.
- A separate `mtm_mock` connection target/adapter is needed. Do not accidentally use `mtm_receiving_application` or its cloned test database as the mirror.

### Option B — HTTP mirror reads

Use the Waitlist service as a remote query endpoint, following the WIP client pattern. This is appropriate only after the endpoint is implemented to query real `mtm_mock` stored procedures. The currently audited `/api/visual` route serves static fixtures and is not sufficient.

Advantages:
- workstations need not connect directly to the `mtm_mock` database
- centralizes access and authorization

Risks:
- adds network/API dependency to every cached read
- requires a real, secured, typed cache endpoint and shape payload contracts
- must not accidentally reuse the current fixture endpoint as production data

### Project reference warning

Do not blindly add a project reference from Receiving to `MTM_Waitlist.Mock`. The audited `MTM_Waitlist.Mock.csproj` references `MTM_Waitlist.Core` and includes `MySqlConnector` / Waitlist-owned contracts. Receiving has its own `Module_Core`, its own stored-procedure helper, `MySql.Data`, and different application models. Inspect the dependency graph before choosing a shared package, extracted portable library, or Receiving-specific adapter.

Record the selected boundary and obtain user approval before implementing it.

## Phase 5 — Extend the Waitlist refresh service

For every approved Receiving cache shape:

1. Add the parameterized live query under `Database/InforVisual/Queues/Module_Receiving/Queries/` or another agreed, consistently named module directory.
2. Add one complete, set-based population query under `Database/InforVisual/Queues/Module_Mock/Populations/`. It must return the entire cacheable driver population in one query, not issue one database round trip per key.
3. Add exactly one `VisualReadShape` catalog entry with stable snake_case key, module, live source path, population path, input parameters, output columns, and refresh interval policy.
4. Add the Receiving app's shape-specific request/row contracts and fallback mapping where those are not in a shared portable library.
5. Register exactly one `IVisualReadFallback<TRequest,TRow>` per shape in the appropriate DI composition root.
6. Ensure the Receiving executable ships the live source scripts it loads, and the Mock Service executable ships both live source and population scripts it loads. A script on disk but missing from the published output is a runtime defect.
7. Let the catalog-driven `RefreshEngine` pick up the new shape; do not add one-off refresh scheduling code unless source inspection proves a new service capability is needed.
8. Ensure `RefreshShapeCatalogProvider` sees the source script, population script, result table, stage twin, get procedure, refresh procedure, and exact expected columns.
9. Add the shape to the per-shape freshness report and no-downtime tests.
10. Decide whether safe baseline seed data is required. Never manufacture production-like identifiers or seed fake rows into a live shared cache.

## Phase 6 — Build the MySQL mirror artifacts

For each new shape key `<key>`, Waitlist derives:

- `visual_<key>_result`
- `visual_<key>_result_stage`
- `sp_visual_<key>_get`
- `sp_visual_<key>_refresh`

Create file-per-artifact folders with both `create.sql` and `rollback.sql`:

- `Database/Mock/Tables/visual_<key>_result/`
- `Database/Mock/Tables/visual_<key>_result_stage/`
- `Database/Mock/StoredProcedures/sp_visual_<key>_get/`
- `Database/Mock/StoredProcedures/sp_visual_<key>_refresh/`

Requirements:

- The live result and stage twin have identical structure and matching index names.
- Never create a persistent `_prev` table. The `_prev` name is transient during the atomic rename.
- The get procedure returns exactly the live source's output columns, names, compatible types, and matching filter/order semantics. Do not return freshness columns from the get procedure.
- The refresh procedure replaces the complete snapshot via the stage twin; validates payload count and required values; and leaves the live table intact if any step before the swap fails.
- Include UTC refresh timestamp and seed-content metadata in the established pattern.
- Extend `sp_visual_read_shape_freshness_get` with exactly one `UNION ALL` branch for the new shape.
- `sp_visual_read_shape_metadata_get` already discovers mirror/stage tables and procedures through `information_schema`; inspect before changing it.
- Update `Database/Mock/Bootstrap/update_table_descriptions.sql`.
- Regenerate `Database/Mock/AllTables.sql`, `AllSPs.sql`, and `AllSeeds.sql` with `Database/CopilotScripts/build_mtm_mock_masters.ps1`; do not hand-edit generated aggregates.
- The current Waitlist mock mirror uses tables and stored procedures; it does not currently require per-shape views or functions. Add views/functions only when the data model proves they are needed.
- Keep the cache in the dedicated `mtm_mock` database. It is not the Receiving application database and is not part of the `024-database-full-snapshot-clone` target.

## Phase 7 — Implement the Receiving live-first/cache-second path

Keep the current `IService_InforVisual` method signatures stable unless a specific incompatibility is approved.

For each approved operation:

1. Preserve existing argument validation.
2. Preserve JSON mock mode behavior when `GetUseInforVisualMockData()` is enabled.
3. When JSON mock mode is off, use the existing live DAO read first unless the Waitlist-style reachability detector has already established `Cached`.
4. On confirmed unreachability only, call the matching `mtm_mock` get procedure.
5. Map the result into exactly the same existing Receiving model/result shape as the live DAO.
6. On live success, return the live result exactly, including an empty list, null/not-found result, or zero where that is the true live result.
7. Surface non-connectivity SQL errors, malformed scripts, permissions errors, projection mismatches, and missing cache procedures; do not disguise them as empty success.
8. Preserve `CancellationToken`, bounded connection timeouts, and structured error logging. Do not log connection strings or sensitive request data.
9. Keep the fallback read-only. No code path may issue an INSERT/UPDATE/DELETE against Infor VISUAL.
10. Keep provenance in the status/diagnostic surface. Ordinary callers should not branch on whether their rows came from live or cached data.

Do not catch every exception and return cached rows. The fallback decision must use the same narrow, tested classification semantics as the Waitlist implementation.

## Phase 8 — Probe and status behavior

- Add a lightweight connection-only probe; it must not fetch full datasets.
- Probe independently of reads.
- Use Waitlist's hysteresis and recovery behavior unless a deliberate change is approved.
- Prime the first verdict before normal workflow reads where feasible; priming must not throw and must not refresh snapshots.
- While state is `Cached`, do not make every caller wait through another long SQL Server connect timeout.
- On the first successful recovery probe, return to `Live`; the next read tries the real Infor source again.
- Show a visible, non-interactive status notice while cached data is in use. Include last successful mirror refresh time/age and distinguish seed-only data.
- Never refuse a cache response solely because it is old; freshness should be visible and any staleness cutoff must be a separately approved business rule.

## Phase 9 — Test and validate

### Waitlist service/library tests

Run relevant existing suites, including:

- `ShapeAdditionNoDowntimeTests`
- `DatabaseAggregateRegistrationTests`
- `ReadShapeContentShippingAuditTests`
- `VisualReadRouteAuditTests`
- `VisualReadFallbackParityTests`
- `VisualUnreachableFastFailTests`
- `VisualQueryExecutorMappingTests`
- `VisualReachabilityDetectorTests`
- `RefreshEngineTests`
- `RefreshShapeCatalogProviderTests`
- `MockMirrorRefreshWriterTests`
- `MockMirrorRefreshWriterIntegrationTests`
- `VisualShapePayloadSourceTests`

### Receiving tests

Extend existing coverage in:

- `MTM_Receiving_Application.Tests/Unit/Module_Core/Services/Database/Service_InforVisualConnectTests.cs`
- `MTM_Receiving_Application.Tests/Integration/InforVisual/`
- DAO tests and the relevant DI/startup tests

### Required scenarios

- live server reachable, live result has rows
- live server reachable, live result is empty (must not use cache)
- cached mode after the configured consecutive probe failures
- connection timeout, host unreachable, network reset, login/connectivity failure
- query syntax/permission/configuration failure (must not use cache)
- cache empty/cold start
- valid seeded cache, if seed is part of the approved design
- stale cache and visible freshness
- service/refresh host unavailable
- MySQL `mtm_mock` unavailable
- missing get/refresh procedure or missing stage table
- source projection/schema drift
- payload row-count mismatch and atomic swap failure
- source recovery and immediate return to live reads
- feature disabled / JSON mock mode enabled / regular mode
- cancellation, bounded timeout, concurrent reads and refresh
- app DB `mtm_receiving_application` and cloned test DB remain unaffected

Use a real compatible MySQL instance for SQL integration tests. Unit tests with mocked procedure results do not prove stored procedure syntax or deployment completeness.

## Phase 10 — Final report

Deliver:

- repository revisions and working-tree state
- verified Waitlist architecture and current 13-shape catalog
- WIP comparison and fixture-surface limitation
- Receiving method-to-query-to-shape matrix
- recommended integration boundary and rationale
- every new/modified source and population SQL file
- every new/modified table, stage table, procedure, view/function (if justified), seed, and rollback
- build/content shipping and generated aggregate results
- unit/integration test results
- safe local deployment order and rollback
- unresolved questions and explicit user decisions

## Definition of done

- Every Receiving Infor operation is mapped to a verified live source, derived operation, excluded operation, or approved cache shape.
- Live and cache return identical Receiving model/result contracts.
- Only connectivity/unreachability triggers the cache.
- The JSON mock-data mode remains separate and unchanged.
- Waitlist refresh service can refresh all approved Receiving shapes from the real Infor source.
- Each shape is validated at service startup and freshness reporting includes it exactly once.
- All database artifacts, generated master lists, rollback files, and script shipping rules are complete.
- SQL is tested on the compatible test engine and the dedicated `mtm_mock` schema.
- No production database or unrelated Receiving schema was modified.
