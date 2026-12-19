# Source audit — MTM Infor VISUAL cache fallback

Audit status: source-backed review of the repository revisions listed below. Re-check current branch heads before making changes.

## Audited revisions

| Repository | Branch | Commit | Commit UTC | Visibility |
|---|---|---|---|---|
| `JDKoll1982/MTM_Waitlist` | `master` | `bc5471f48deee80ffd1c4fd82449f9c59a32d7a2` | 2026-12-16 21:46:12 | public |
| `JDKoll1982/MTM_Receiving_Application` | `024-database-full-snapshot-clone` | `ac6204807d09c144931c658f2d2e0a5fc8896c70` | 2026-12-18 21:04:55 | public |
| `Manitowoc-Tool-and-Manufacturing/MTM_WIP` | `master` | `8201656337ba92c6bbdff12a7bb0f3e10f49fc0d` | 2026-12-16 21:33:35 | private |

All file links below are pinned to the audited commit.

## 1. MTM_Waitlist — actual cache read path

### Client library

- [`VisualReadFallback.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Mock/Services/VisualReadFallback.cs) — generic live-then-cache algorithm.
- [`VisualQueryExecutor.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Mock/Services/VisualQueryExecutor.cs) — executes the source SQL script using `Microsoft.Data.SqlClient`; classifies connectivity/timeout/login errors separately from query faults.
- [`VisualReadShapeCatalog.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Mock/Services/VisualReadShapeCatalog.cs) — central 13-shape registry.
- [`VisualReadShape.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59d7a2/MTM_Waitlist.Mock/Models/VisualReadShape.cs) — derives mirror/stage/get/refresh artifact names from the stable shape key.
- [`MockServiceRegistrationExtensions.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59d7a2/MTM_Waitlist.Mock/DependencyInjection/MockServiceRegistrationExtensions.cs) — registers the probe, detector, status provider, and one typed fallback per shape.
- [`VisualReachabilityDetector.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59d7a2/MTM_Waitlist.Mock/Services/VisualReachabilityDetector.cs) — two consecutive failures to enter `Cached`, one success to return to `Live`.

The fallback uses `IMySqlHelperServer.ExecuteStoredProcedureQueryAsync(..., MySqlDatabaseTarget.MtmMock, ...)`; it does not issue ad-hoc inline SQL for mirror rows. `sp_visual_<shape>_get` must preserve the live query's result projection and filtering/order semantics.

### Refresh service

- [`RefreshEngine.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Mock.Service/Services/RefreshEngine.cs) — catalog-driven scheduling, per-shape outcomes, and refresh-cycle gate.
- [`VisualShapePayloadSource.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Mock.Service/Services/VisualShapePayloadSource.cs) — runs each shape's set-based population query and validates its exact column set before JSON serialization.
- [`MockMirrorRefreshWriter.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59d7a2/MTM_Waitlist.Mock.Service/Services/MockMirrorRefreshWriter.cs) — calls the shape refresh procedure with `p_rows`.
- [`RefreshShapeCatalogProvider.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Mock.Service/Services/RefreshShapeCatalogProvider.cs) — checks source and population scripts, the mirror table, stage table, get/refresh procedures, and actual mirror columns; reports invalid shapes without crashing the entire service.
- [`ServiceHostBuilder.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Mock.Service/Services/ServiceHostBuilder.cs) — owns service DI composition and shares the classified Visual executor with the client-side fallback.
- [`MySqlConnectionStringResolver.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Mock.Service/Services/MySqlConnectionStringResolver.cs) — resolves `mtm_mock` connection from dedicated `MTM_MOCK_DB_CONNECTION_STRING`, shared store connection settings, or service settings plus `MTM_MYSQL_PASSWORD`; the password is not persisted in the service configuration.

### Database layout

- [`Database/Mock/Bootstrap/create_database.sql`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/Database/Mock/Bootstrap/create_database.sql) creates the dedicated `mtm_mock` schema.
- [`Database/Mock/Tables/`](https://github.com/JDKoll1982/MTM_Waitlist/tree/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/Database/Mock/Tables) contains one live result table and one `_stage` twin for each shape.
- [`Database/Mock/StoredProcedures/`](https://github.com/JDKoll1982/MTM_Waitlist/tree/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/Database/Mock/StoredProcedures) contains per-shape get/refresh procedures plus metadata and freshness procedures.
- [`sp_visual_read_shape_metadata_get`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/Database/Mock/StoredProcedures/sp_visual_read_shape_metadata_get/create.sql) discovers shape artifact existence and physical columns through `information_schema`.
- [`sp_visual_read_shape_freshness_get`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/Database/Mock/StoredProcedures/sp_visual_read_shape_freshness_get/create.sql) explicitly enumerates each shape and its refresh age.
- [`build_mtm_mock_masters.ps1`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/Database/CopilotScripts/build_mtm_mock_masters.ps1) regenerates the mock DB `AllTables.sql`, `AllSPs.sql`, and `AllSeeds.sql` aggregates.
- [`Database-Ruleset.md`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/Database/Database-Ruleset.md) records the dedicated `Database/Mock/` source-of-truth exception and artifact rules.

Verified at this revision: 13 catalog keys, 26 `create.sql` table artifacts (13 result + 13 stage), and 28 `create.sql` stored procedure artifacts (13 get + 13 refresh + metadata + freshness). The three seed artifact folders are `seed_generic_request_mirror`, `seed_visual_mirror_baseline`, and `seed_work_order_search_mirror`.

The shape catalog, tests, and current artifacts agree on 13 actual shape keys. Some documentation comments, summary names, and old specification sections still say "five", "seven", "eight", or "twelve" shapes. Treat current code, current artifact folders, and current tests as evidence; reconcile stale documentation when editing rather than trusting old counts.

### `Module_Mock`

[`ReadStatusIndicator.xaml.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/Module_Mock/Views/ReadStatusIndicator.xaml.cs) is the Waitlist cached-data notice. It is a UI/status surface, not the refresh engine or cache database. It listens to `IReadStatusProvider` through its view model and marshals probe events onto the UI dispatcher.

### Existing Waitlist test gates

- [`ShapeAdditionNoDowntimeTests.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Tests/Module_Mock_Service/ShapeAdditionNoDowntimeTests.cs)
- [`DatabaseAggregateRegistrationTests.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Tests/Module_Mock/DatabaseAggregateRegistrationTests.cs)
- [`ReadShapeContentShippingAuditTests.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Tests/Module_Mock/ReadShapeContentShippingAuditTests.cs)
- [`VisualReadRouteAuditTests.cs`](https://github.com/JDKoll1982/MTM_Waitlist/blob/bc5471f48deee80ffd1c4fd82449f9c59a32d7a2/MTM_Waitlist.Tests/Module_Mock/VisualReadRouteAuditTests.cs)
- `VisualReadFallbackParityTests`, `VisualUnreachableFastFailTests`, `VisualQueryExecutorMappingTests`, `VisualReachabilityDetectorTests`, `RefreshEngineTests`, `RefreshShapeCatalogProviderTests`, `MockMirrorRefreshWriterTests`, `MockMirrorRefreshWriterIntegrationTests`, and `VisualShapePayloadSourceTests` are also present in the audited tree.

## 2. MTM_Receiving_Application — target facts

### Existing service and JSON mock mode

- [`IService_InforVisual.cs`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/ac6204807d09c144931c658f2d2e0a5fc8896c70/Module_Core/Contracts/Services/IService_InforVisual.cs) is the public service contract.
- [`Service_InforVisualConnect.cs`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/ac6204807d09c144931c658f2d2e0a5fc8896c70/Module_Core/Services/Database/Service_InforVisualConnect.cs) implements the methods and branches on `_appSettings.GetUseInforVisualMockData()`.
- [`Service_InforVisualMockDataCatalog.cs`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/ac6204807d09c144931c658f2d2e0a5fc8896c70/Module_Core/Services/Database/Service_InforVisualMockDataCatalog.cs) merges the base JSON catalog and runtime catalog. Runtime receipt appends/upserts use `SourceLoadId`.
- [`Model_InforVisualMockDataCatalog.cs`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/ac6204807d09c144931c658f2d2e0a5fc8896c70/Module_Core/Models/InforVisual/Model_InforVisualMockDataCatalog.cs) defines JSON mock data.
- [`Helper_Database_ServerFallback.cs`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/ac6204807d09c144931c658f2d2e0a5fc8896c70/Module_Core/Helpers/Database/Helper_Database_ServerFallback.cs) selects the primary or alternate MySQL server. It is not an Infor read-cache.
- [`Dao_InforVisualConnection.cs`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/ac6204807d09c144931c658f2d2e0a5fc8896c70/Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs) is the main read-only DAO.
- [`Dao_InforVisualReceiver.cs`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/ac6204807d09c144931c658f2d2e0a5fc8896c70/Module_Core/Data/InforVisual/Dao_InforVisualReceiver.cs) is the separate recent-receivers DAO.
- [`INFOR_VISUAL_QUERIES.md`](https://github.com/JDKoll1982/MTM_Receiving_Application/blob/ac6204807d09c144931c658f2d2e0a5fc8896c70/Module_Core/Data/InforVisual/INFOR_VISUAL_QUERIES.md) documents the query collection.

The audited service implementation has 31 public async Task methods (including `TestConnectionAsync` and `GetRecentReceiversAsync`). All are guarded by the explicit JSON mock-data mode. That does not provide outage-driven fallback.

### SQL Server and MySQL boundaries

- Receiving Infor DAOs use `Microsoft.Data.SqlClient` and require `ApplicationIntent=ReadOnly`.
- Receiving app MySQL uses `MySql.Data` 9.7.0 and `Helper_Database_StoredProcedure`.
- Receiving connection strings are initialized by `Helper_Database_Variables` from `ConnectionStrings:MySql`, `ConnectionStrings:MySqlTest`, and `ConnectionStrings:InforVisual`.
- Waitlist `MTM_Waitlist.Mock` uses `MySqlConnector` and references `MTM_Waitlist.Core`, which defines `IMySqlHelperServer` and `MySqlDatabaseTarget.MtmMock`. These are not Receiving-owned contracts. A direct project reference into Receiving is not a drop-in integration.

### Branch 024 scope must remain separate

The target branch's `specs/024-database-full-snapshot-clone/research.md` records the application MySQL environment as MySQL Community Server 8.0.46. It records `mtm_receiving_application` with 54 InnoDB tables, 5 views, 262 procedures, and 3 triggers; its test target was 3 routines behind at audit time.

The corresponding `data-model.md` says the snapshot feature changes no application schema. The clone tool's target is exactly `mtm_receiving_application_test`, with an explicit approval gate. The `mtm_mock` cache is a separate dedicated schema; do not combine it with the clone target or treat the snapshot utility as the cache deployment mechanism.

## 3. MTM_WIP — secondary pattern

- [`Service_Data_VisualDatabase.cs`](https://github.com/Manitowoc-Tool-and-Manufacturing/MTM_WIP/blob/8201656337ba92c6bbdff12a7bb0f3e10f49fc0d/MTM_WIP.Data/Visual/Service_Data_VisualDatabase.cs) is the live SQL Server reader.
- [`ServiceDataVisualSource.cs`](https://github.com/Manitowoc-Tool-and-Manufacturing/MTM_WIP/blob/8201656337ba92c6bbdff12a7bb0f3e10f49fc0d/MTM_WIP.Data/Visual/ServiceDataVisualSource.cs) selects live or configured fallback source.
- [`ServiceDataVisualQueryClient.cs`](https://github.com/Manitowoc-Tool-and-Manufacturing/MTM_WIP/blob/8201656337ba92c6bbdff12a7bb0f3e10f49fc0d/MTM_WIP.Data/Visual/ServiceDataVisualQueryClient.cs) implements the HTTP query client.
- [`OptionsDataVisualQuery.cs`](https://github.com/Manitowoc-Tool-and-Manufacturing/MTM_WIP/blob/8201656337ba92c6bbdff12a7bb0f3e10f49fc0d/MTM_WIP.Core/Models/OptionsDataVisualQuery.cs) resolves endpoint and enablement configuration.
- [`Test_Data_VisualQueryFallback.cs`](https://github.com/Manitowoc-Tool-and-Manufacturing/MTM_WIP/blob/8201656337ba92c6bbdff12a7bb0f3e10f49fc0d/MTM_WIP.Tests/Data/Test_Data_VisualQueryFallback.cs) tests source selection and HTTP response mapping.

WIP's service-side `/api/visual` endpoint is implemented in Waitlist `MTM_Waitlist.Mock.Service/Api/VisualQueryEndpoints.cs` and uses `VisualQueryFixtures`. Those fixtures contain deliberately fake `MOCK-*` identifiers and static in-memory payloads. The fixture class explicitly says populating it from the mirrored cache is a later change. Therefore WIP is evidence for the HTTP transport/source-selection approach, not evidence that its current endpoint is a live MySQL mirror reader.

## 4. Important verified caveats

- Waitlist's current catalog has 13 keys even though multiple older comments and spec sections say 5/7/8/12.
- The current Waitlist mock artifact tree has 26 tables and 28 procedures. Use the catalog and artifact files, not stale comments, for counts.
- The Waitlist mock cache is a separate `mtm_mock` schema. Its `Database/Mock/` source tree and generated aggregates are separate from Waitlist's internal application database.
- Waitlist's source SQL scripts and population SQL scripts are distinct: one handles the per-request live read; the other loads the complete driver population for refresh.
- New shapes must update the explicit per-shape freshness procedure and the relevant content-shipping rules; otherwise a refresh may work but the app/service status can still report the shape as never refreshed.
