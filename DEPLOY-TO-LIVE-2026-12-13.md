# SQL to deploy to the live database — morning of 2026-12-13

Last Updated: 2026-12-13

## Window checked

- Window: `2026-12-11 19:00:00` (Friday 7:00 pm) through `HEAD` = `26ecc9b3` (Sun 2026-12-13 10:30).
- Commands used:
  - `git log --since="2026-12-11 19:00:00" --name-only -- "*.sql"` — no output.
  - `git diff --name-status f4b297d3..HEAD -- "*.sql"` — no output.
  - `git --no-pager log --since="2026-12-11 19:00:00" --oneline -- "Database/" "*.sql"` — only `299096d6`, and that commit changed no `.sql` file.
- Working tree is clean; no uncommitted `.sql` changes. No other local branch differs from `master` on `*.sql`.

## Bottom line

**No SQL script was added or modified in the window.** Nothing strictly "since Friday 7:00 pm"
needs pushing.

## What you almost certainly still need to push

The last SQL change landed **ten minutes before your window opened**, and its own commit message says
it has not been deployed. Treat these as the real morning work.

### 1. Reprint history procedures — collation fix (commit `f4b297d3`, Fri 2026-12-11 18:50)

Fixes `Illegal mix of collations (utf8mb4_0900_ai_ci,IMPLICIT) and (utf8mb4_unicode_ci,IMPLICIT) for
operation 'like'`, which broke **every Reprint page on open**, not just search. Each procedure now
declares its two search parameters in `utf8mb4_unicode_ci` and casts the quantity comparison to it.

- `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_History_GetForReprint.sql`
- `Database/Database_Deployment/Sql_Files/StoredProcedures/Dunnage/sp_Dunnage_LabelHistory_GetForReprint.sql`
- `Database/Database_Deployment/Sql_Files/StoredProcedures/Volvo/sp_Volvo_GeneratedLabelHistory_GetForReprint.sql`

Recorded as still pending in
`Module_Reprint/Documentation/Changes-and-Decisions/Change-Log.md` ("**The procedures need deploying**
before the running app picks the fix up").

### 2. Heat/lot preset fillers seed (commit `9b3b583d`, Fri 2026-12-11 18:16)

Moves the preset heat/lot names out of hard-coded C# into `settings_universal`
(`Receiving.UiText.HeatLot.PresetFillers`, scope `system`) so an operator can add a name and every
terminal sees it. The script is idempotent and never overwrites a list a site already edited.

- `Database/Database_Deployment/Sql_Files/SeedData/07_seed_settings_receiving_heatlot_presets.sql`

## Not needed

Changes inside the window that touch `Database/` but ship no SQL:

- `Database/Database_Deployment/sql-object-catalog.json` — regenerated in `299096d6`; catalog only.
- `Database/Database_Deployment/StoredProcedure-Test-Checklist.md` — coverage count 171/188 → 172/189.

## How to run them

1. Deploy the three procedures first — the Reprint pages stay broken until they are in place.
2. Run the seed second; it is a plain `INSERT` guarded so an existing value survives.
3. The procedures contain `DELIMITER $$` blocks, so run them through MySQL Workbench, the MySQL CLI,
   or `Deploy-Database-GUI-Workbench.ps1`. A client that does not understand `DELIMITER` will fail part
   way through.

## Verify after deploying

```sql
-- Each procedure should report utf8mb4_unicode_ci for p_search_by / p_search_text.
SELECT SPECIFIC_NAME, PARAMETER_NAME, COLLATION_NAME
FROM information_schema.PARAMETERS
WHERE SPECIFIC_NAME IN (
    'sp_Receiving_History_GetForReprint',
    'sp_Dunnage_LabelHistory_GetForReprint',
    'sp_Volvo_GeneratedLabelHistory_GetForReprint')
  AND PARAMETER_NAME LIKE 'p_search%';

-- The preset list must exist and be non-blank.
SELECT setting_key, setting_value
FROM settings_universal
WHERE category = 'Receiving'
  AND setting_key = 'Receiving.UiText.HeatLot.PresetFillers';
```

Then open each Reprint page (Receiving, Dunnage, Volvo) and confirm the grids load with an empty
search.

## Worth a glance while you are in there

These are older than your window, so they are only a check, not a finding — confirm they are already on
the live database:

- `Database/Database_Deployment/Sql_Files/Schemas/53_Table_master_label_data.sql` (added 2026-12-07).
- `Database/Database_Deployment/Sql_Files/StoredProcedures/Master/sp_MasterLabelData_*.sql` (added 2026-12-07).
- `Database/Database_Deployment/Sql_Files/StoredProcedures/*/**_MasterLabelParts_GetRange.sql` and
  `**_History_GetForMasterLabel.sql` (updated 2026-12-07).
- `Database/Database_Deployment/Sql_Files/StoredProcedures/Receiving/sp_Receiving_LabelData_ClearToHistory.sql`
  (updated 2026-12-08).
