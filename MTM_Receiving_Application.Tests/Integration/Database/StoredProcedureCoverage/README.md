# Stored Procedure Coverage Tests

Last Updated: 2026-12-09

Every stored procedure the repository ships is exercised from this folder. The suite deploys the
whole SQL tree into a throwaway schema (`mtm_sptest_<8 hex chars>`), runs against it, and drops it
afterwards, so no existing database is read or written and the tests can insert and delete freely.

## What Runs

| File | Guarantee |
| --- | --- |
| `StoredProcedureCoverageTests` | the tree declares 232 procedures under unique `sp_` names, and every one of them is named by at least one test |
| `StoredProcedureExecutionContractTests` | the tree deploys without a failure, the deployed set matches the tree, and each procedure is called with sample arguments without returning a broken-SQL error |
| `DunnageStoredProcedureTests` | custom-field choices, the no-label history write and flag, changing a part's type, both delete-impact reports, dunnage reprint search |
| `LotMarkingStoredProcedureTests` | enabled-part list, marking ledger, heat keys, realign and clear on receiving rows, unmarked lot fill-in |
| `ReceivingScannerStoredProcedureTests` | scanner profile lifecycle, session header, ordered items, clearing the list |
| `ReceivingStoredProcedureTests` | receiving reprint search and the vendor variable mapping |
| `ReconciliationStoredProcedureTests` | activity calendar, one-day row read, the single location correction |
| `ReportingStoredProcedureTests` | analytics coverage figure, received-part cohort, Volvo reprint search |
| `SettingsCoreStoredProcedureTests` | metadata listings, system and user value tables, audit trail, role assignment |
| `WeldedCoilsStoredProcedureTests` | welded-coil settings lifecycle and duplicate rejection |

## Running

The suite needs one MySQL account that may create databases. Set the connection string and run the
coverage filter:

```powershell
$env:MTM_TEST_MYSQL_CONNECTION_STRING='Server=172.16.1.104;Port=3306;Database=mtm_receiving_application_test;User ID=root;Password=root;AllowUserVariables=true;'
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj `
  --filter "FullyQualifiedName~StoredProcedureCoverage"
```

`Database=` is not optional: `ShippedSchemaDriftGuardTests` verifies **that** schema against the shipped
tree, so a connection string with no database fails it with "must name the database to verify".

Without the variable the fixture falls back to `MTM_Database_Deployment/deployment.settings.json`
and probes its preferred then fallback server. When no server can be used, the database tests report
as skipped with the reason; the five tree-shape checks still run and still fail if a procedure is
added without a test.

## Keeping The Test Schema Current

The coverage fixture deploys its own throwaway schema, but the drift guard and the DAO integration
tests read the named `_test` schema, so that schema must be a copy of the live one. When it drifts,
rebuild it from live — the backup is written outside source control because `Database/Backups/` is
ignored:

```powershell
$bin = 'C:\Program Files\MySQL\MySQL Server 8.0\bin'
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$env:MYSQL_PWD = '<password>'   # never on a command line, never in a file

# 1. back up the schema about to be dropped
& "$bin\mysqldump.exe" --protocol=TCP -h 172.16.1.104 -u root --single-transaction --routines `
  --triggers --events --default-character-set=utf8mb4 `
  --result-file="Database\Backups\mtm_receiving_application_test_$stamp.sql" mtm_receiving_application_test

# 2. dump live without its CREATE DATABASE, so it can be replayed into the test schema
& "$bin\mysqldump.exe" --protocol=TCP -h 172.16.1.104 -u root --single-transaction --routines `
  --triggers --events --default-character-set=utf8mb4 --skip-add-drop-table `
  --result-file="Database\Backups\live_for_clone.sql" mtm_receiving_application

# 3. drop, recreate and replay
& "$bin\mysql.exe" --protocol=TCP -h 172.16.1.104 -u root -e "DROP DATABASE IF EXISTS ``mtm_receiving_application_test``; CREATE DATABASE ``mtm_receiving_application_test`` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
cmd /c "`"$bin\mysql.exe`" --protocol=TCP -h 172.16.1.104 -u root --default-character-set=utf8mb4 mtm_receiving_application_test < Database\Backups\live_for_clone.sql"
```

Verify the replay before trusting it: every base table must hold the same `COUNT(*)` in both schemas,
and `information_schema` must show the same table, view, routine and trigger counts. A partial replay
must be rolled back by restoring the step 1 backup rather than patched by hand.

## Adding A Procedure

1. Add the script under `Database/Database_Deployment/Sql_Files/StoredProcedures/<Module>/`.
2. Add a test that calls it by name in the module's test class here.
3. Run the coverage filter. `EveryProcedure_ShouldBeNamedByATest` fails and lists the name until
   step 2 is done.

## Notes For Whoever Runs This Next

- Each script deploys on its own connection, because two procedure scripts run
  `SET NAMES utf8mb4 COLLATE utf8mb4_general_ci` and would otherwise change how every later
  procedure is created.
- Schema scripts are deployed with `FOREIGN_KEY_CHECKS = 0` re-asserted per statement; several table
  scripts turn it back on in their last line.
- `MySql.Data` cannot resolve a `JSON` parameter for `sp_Receiving_ScannerItem_Upsert`, so that call
  is built by hand through `ExecuteProcedureByPositionAsync`.
