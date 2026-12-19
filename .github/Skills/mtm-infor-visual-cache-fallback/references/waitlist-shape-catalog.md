# MTM_Waitlist current Visual read-shape catalog

Verified against `VisualReadShapeCatalog.Create()` at Waitlist commit `bc5471f48deee80ffd1c4fd82449f9c59a32d7a2`.

Each shape derives four database artifact names:

- `visual_<key>_result`
- `visual_<key>_result_stage`
- `sp_visual_<key>_get`
- `sp_visual_<key>_refresh`

The source SQL is the application's one-key live query. The population SQL is a separate, set-based query that returns a complete population for refresh. Inputs and output columns in the catalog are a strict shared contract.

| Shape key | Owning module | Live query | Population query | Inputs |
|---|---|---|---|---|
| `work_order_lookup` | `Module_Setup` | `LookupWorkOrder.sql` | `work_order_lookup_population.sql` | `NormalizedWorkOrder` |
| `operation_sequences` | `Module_Setup` | `GetSequences.sql` | `operation_sequences_population.sql` | `NormalizedWorkOrder`, `PartNumber` |
| `subordinate_parts` | `Module_Setup` | `GetSubordinateParts.sql` | `subordinate_parts_population.sql` | `NormalizedWorkOrder`, `ParentPartNumber`, `SequenceNumber` |
| `inventory_locations` | `Module_Waitlist` | `GetInventoryLocations.sql` | `inventory_locations_population.sql` | `PartNumber` |
| `disposition_input` | `Module_Waitlist` | `GetDispositionInput.sql` | `disposition_input_population.sql` | `WorkOrder`, `PartNumber`, `WorkCenter` |
| `employee_by_number` | `Module_Startup` | `GetEmployeeByNumber.sql` | `employee_by_number_population.sql` | `EmployeeNumber` |
| `part_warehouse_quantities` | `Module_Waitlist` | `GetPartWarehouseQuantities.sql` | `part_warehouse_quantities_population.sql` | `PartNumber` |
| `work_order_search` | `Module_Setup` | `GetWorkOrderSearch.sql` | `work_order_search_population.sql` | `WorkOrderText`, `PartFilter`, `CustomerFilter` |
| `part_matches` | `Module_Waitlist` | `GetPartMatches.sql` | `part_matches_population.sql` | `Term` |
| `part_sequences` | `Module_Waitlist` | `GetPartSequences.sql` | `part_sequences_population.sql` | `PartNumber` |
| `part_sequence_state` | `Module_Waitlist` | `GetPartSequenceState.sql` | `part_sequence_state_population.sql` | `PartNumber`, `Sequence` |
| `die_search` | `Module_Waitlist` | `GetDieSearch.sql` | `die_search_population.sql` | `Term` |
| `work_order_notes` | `Module_Setup` | `GetWorkOrderNotes.sql` | `work_order_notes_population.sql` | `NormalizedWorkOrder`, `SequenceNumber` |

Full paths are defined in `MTM_Waitlist.Mock/Services/VisualReadShapeCatalog.cs`. Population files live in `Database/InforVisual/Queues/Module_Mock/Populations/`.

## Output columns

These names must be read from the catalog and source SQL; do not use this summary as a substitute for inspecting current code. The current outputs are:

- `work_order_lookup`: `PartNumber`, `Description`, `WorkCenter`
- `operation_sequences`: `SequenceNumber`, `Description`
- `subordinate_parts`: `Category`, `PartNumber`, `Description`, `Location`, `User8`, `User10`, `OnHandQuantity`
- `inventory_locations`: `PartNumber`, `Location`, `OnHandQuantity`
- `disposition_input`: `WorkOrderStatus`, `OpenWorkOrderQuantity`, `FinishedGoodsQuantity`, `HasOutsideVendorOperation`, `NextOperationResourceId`, `HasRemainingOperation`, `HasCustomerDemand`, `ProductCode`, `CommodityCode`, `PartDescription`
- `employee_by_number`: `EmployeeNumber`, `FirstName`, `LastName`
- `part_warehouse_quantities`: `PartNumber`, `WarehouseQuantity`, `FinishedGoodsQuantity`
- `work_order_search`: `WorkOrder`, `PartNumber`, `PartDescription`, `CustomerName`, `WorkCenter`, `Status`, `WantDate`
- `part_matches`: `PartNumber`, `Description`, `ProductCode`, `CommodityCode`, `WarehouseQuantity`
- `part_sequences`: `Sequence`, `Description`, `OperationStatus`, `IsLastOperation`, `NextResource`, `CancelledOnly`, `SequenceSource`, `WorkOrderType`, `WorkOrderBaseId`, `WorkOrderLotId`, `WorkOrderSplitId`, `WorkOrderSubId`, `NextSequence`, `NextResourceId`
- `part_sequence_state`: `OperationStatus`, `IsLastOperation`, `NextResource`
- `die_search`: `DieNumber`, `Description`, `Association`, `Location`, `PartNumber`
- `work_order_notes`: `NoteSource`, `NoteText`

## Database artifact counts at the audited revision

- 13 catalog shapes.
- 13 live result tables and 13 stage twins (26 table create scripts).
- 13 get procedures and 13 refresh procedures, plus metadata and freshness procedures (28 stored procedure create scripts).
- Seeds are separate and optional per shape; don't assume every cache shape needs a fabricated seed.

## Shape addition gate

Existing tests require:
- one catalog definition per key
- one table and stage twin per key, each with create and rollback scripts
- one get and one refresh procedure per key, each with create and rollback scripts
- source and population script files present
- exactly one freshness `UNION ALL` branch per key
- one typed fallback registration per key
- no persistent `_prev` table artifact
- generated `AllTables.sql` / `AllSPs.sql` / `AllSeeds.sql` aggregates contain every create artifact
- the project that runs source scripts and the service that runs population scripts both ship the necessary content
