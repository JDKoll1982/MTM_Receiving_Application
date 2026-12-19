# Receiving Application Infor VISUAL operation inventory

Starting point: Receiving branch `024-database-full-snapshot-clone`, commit `ac6204807d09c144931c658f2d2e0a5fc8896c70`.

Authoritative contracts and implementations:

- `Module_Core/Contracts/Services/IService_InforVisual.cs`
- `Module_Core/Services/Database/Service_InforVisualConnect.cs`
- `Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs`
- `Module_Core/Data/InforVisual/Dao_InforVisualReceiver.cs`
- `Database/InforVisualScripts/Queries/`
- `Module_Core/Data/InforVisual/INFOR_VISUAL_QUERIES.md`

The following maps DAO methods to the SQL resources observed in the audited source. Verify each mapping and output projection before implementing a shape. This is an inventory, not a claim that every method should be cached.

| DAO method | Source SQL file(s) | Initial cache assessment |
|---|---|---|
| `TestConnectionAsync` | connection-only probe; no row query | Do not create a data shape. Implement/route through the independent reachability probe. |
| `GetPOWithPartsAsync` | `01_GetPOWithParts.sql` | Strong candidate: keyed by PO number; result projection must preserve all line-level fields. |
| `GetPOUniquePartsWithOnHandAsync` | `28_GetPOUniquePartsWithOnHand.sql` | Candidate; verify aggregation and inventory freshness. |
| `ValidatePoNumberAsync` | `02_ValidatePONumber.sql` | Could derive from a PO shape if semantics match; avoid redundant shape. |
| `GetReceivingLocationEvidenceAsync` | `16_GetReceivingLocationEvidence.sql` | Candidate if transaction/inventory evidence can be snapshotted with safe keys and date-window semantics. |
| `GetPartByNumberAsync` | `03_GetPartByNumber.sql` | Strong candidate for part-master read. |
| `SearchPartsByDescriptionAsync` | `04_SearchPartsByDescription.sql` | Candidate; snapshot part data and apply equivalent search/filter ordering. |
| `GetOutsideServiceHistoryByPartAsync` | `05_GetOutsideServiceHistoryByPart.sql` | Candidate; volume/retention/freshness must be assessed. |
| `FuzzySearchPartsByIdAsync` | `06_FuzzySearchPartsByID.sql` | Candidate; cache the full bounded search domain, not arbitrary per-keystroke queries. |
| `GetPurchaseOrdersByPartAsync` | `14_FuzzySearchPOsByPart.sql` | Candidate; key/filter must preserve ordering and vendor projection. |
| `SearchPurchaseOrderLineSpecsAsync` | `22_SearchPurchaseOrderLineSpecs.sql`, `23_SearchPurchaseOrderLineSpecs_WeightedRanking_StatusFiltered.sql`, `24_SearchPurchaseOrderLineSpecs_TokenizedPartial.sql`, `25_SearchPurchaseOrderLineSpecs_TokenizedPartial_StatusFiltered.sql`, `26_SearchPurchaseOrderLineSpecs_ExactPhrase.sql`, `27_SearchPurchaseOrderLineSpecs_ExactPhrase_StatusFiltered.sql` | High complexity. Dynamic query variants, binary/spec fields, status filters and tool-side ranking require separate analysis. Do not cache blindly. |
| `FuzzySearchVendorsByNameAsync` | `07_FuzzySearchVendorsByName.sql` | Candidate; vendor master lookup is likely suitable for a full master snapshot. |
| `FuzzySearchCustomersByIdOrNameAsync` | `21_FuzzySearchCustomersByIdOrName.sql` | Candidate; preserve ID/name matching rules and distinct behavior. |
| `GetOutsideServiceHistoryByVendorAsync` | `08_GetOutsideServiceHistoryByVendor.sql` | Candidate; should likely reuse the outside-service history base mirror. |
| `GetPartsByVendorAsync` | `09_GetDistinctPartsByVendor.sql` | Candidate; potentially derive from cached outside-service history. |
| `GetOutsideServiceHistoryByVendorAndPartAsync` | `10_GetOutsideServiceByVendorAndPart.sql` | Candidate; likely derive from the same outside-service history mirror. |
| `FuzzySearchLocationsByWarehouseAsync` | `11_FuzzySearchLocationsByWarehouse.sql` | Strong candidate; master data by warehouse, full bounded location snapshot. |
| `GetLocationsInRangeAsync` | `34_GetLocationsInRange.sql` | Candidate; derive range filtering from a location mirror if collation/order semantics match. |
| `GetPartDieAsync` | `36_GetPartDie.sql` | Candidate; part/die relation snapshot. |
| `GetDiesInLocationRangeAsync` | `37_GetDiesInLocationRange.sql` | Candidate; likely reuse the die/location base mirror. |
| `GetMaterialAvailabilityCurrentStockAsync` | `18_GetMaterialAvailabilityCurrentStock.sql` | Candidate but high impact; inventory quantity/warehouse/location semantics must match exactly. |
| `GetMaterialAvailabilityIncomingSupplyAsync` | `19_GetMaterialAvailabilityIncomingSupply.sql` | Candidate; snapshot active inbound supply and preserve date/status logic. |
| `GetMaterialAvailabilityAssociatedPartRunsAsync` | `20_GetMaterialAvailabilityAssociatedPartRuns.sql` | Candidate; potentially expensive BOM/work-order projection; assess population and freshness carefully. |
| `PartExistsAsync` | `12_ValidatePartExists.sql` | Can likely derive from part-master mirror if exact-match semantics are identical. |
| `LocationExistsAsync` | `13_ValidateLocationExists.sql` | Verified in the DAO method body and query resource; exact location ID + warehouse match. Can likely derive from a location mirror only if the same exact-match semantics are preserved. |
| `ScannerTransferExistsAsync` | `28_ScannerTransferTransactionLookup.sql` | Candidate only after checking the exact transaction-type/window and existence semantics. |
| `GetDeliveryScheduleLinesAsync` | `29_GetDeliveryScheduleLines.sql` | Candidate; date range/status filters may be derived from a broader bounded snapshot. |
| `GetReceivingAnalyticsHistoryAsync` | `30_GetReceivingAnalyticsHistory.sql` | Candidate; consider raw receipt base table plus cached aggregation rather than date-specific rows. |
| `GetReceivingAnalyticsForecastAsync` | `31_GetReceivingAnalyticsForecast.sql` | Candidate; preserve forecast date/status logic and refresh cadence. |
| `GetReceivingAnalyticsCoverageByPartAsync` | `32_GetReceivingAnalyticsCoverageByPart.sql` | Candidate; may derive from cached receipt/supply data; verify exact model. |
| `GetRecentReceiversAsync` | `35_GetRecentReceivers.sql` in `Dao_InforVisualReceiver` | Candidate; preserve max-row limit and newest-first ordering. |

## Service-layer derived behavior

- `GetRemainingQuantityAsync` calls `_dao.GetPOWithPartsAsync` in live mode and calculates the sum of matching line `RemainingQty`. It should generally reuse the PO-with-parts cache result rather than create a duplicate shape.
- `GetSameDayReceivingQuantityAsync` does not currently call a live DAO query. In non-JSON mock mode it logs that the feature is unimplemented and returns `0`. It is not a cache candidate until there is a real authoritative live contract.
- `GetRecentReceiversAsync` uses a separate optional `_receiverDao`; account for this registration and connection when routing it.
- Several other service methods derive mock results from the JSON catalog. Preserve these explicit JSON mock semantics; don't treat JSON fixture data as the production `mtm_mock` mirror.

## Required next inspection

For every candidate, read the complete source SQL and the DAO's row mapper. Record exact column alias, ordinal if relevant, type, nullability, join cardinality, filter, `ORDER BY`, and row limit. Determine whether the full snapshot is bounded and how a cache procedure can reproduce the original query semantics without a SQL Server round trip for each input key.
