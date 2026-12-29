<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-29
- Quick TOC:
  - Line 7-9: ## 2026-12-01 - Private field naming
[DOC-META-END]
-->

# Change Log

## 2026-12-29 - Master label holds multiple parts and POs

- `master_label_data`: `po_number`, `part_id` and `location` widen to `VARCHAR(1000)` and hold the distinct values joined with `, `; new `line_data TEXT NOT NULL` holds one `PartId|Quantity|PoNumber` record per printed line.
- `sp_MasterLabelData_Insert` takes `p_po_number`, `p_part_id`, `p_location` as `VARCHAR(1000)` and the new `p_line_data TEXT`; `sp_MasterLabelData_GetByOperator` returns `line_data`.
- Feature: `specs/019-master-label-print`.

## 2026-12-07 - Master label persistence

- New table `master_label_data` (`Schemas/53_Table_master_label_data.sql`). One row per saved master label, read directly by LabelView 2022 over ODBC, so the columns are a published contract: no JSON or blob columns, no foreign key, no history table, and no unique key on module, operator and label index.
- New procedures in `StoredProcedures/Master/`:
  - `sp_MasterLabelData_Insert` writes one row and returns `p_new_id`, `p_status` and `p_error_message`. It rejects a module outside Receiving, Dunnage and Volvo, a piece quantity of zero or less, a source row count below one, and a label index below one.
  - `sp_MasterLabelData_GetByOperator` returns one operator's rows for one module, ordered by `label_index, id`.
  - `sp_MasterLabelData_ClearByOperator` deletes one module's rows, either the caller's own or every operator's when `p_clear_all = 1`, and fails an own-clear with no employee number.
- Two payload separators, both fixed because LabelView splits on them:
  - `lot_numbers`: the rows' lot numbers in selection order, joined with `|`, one entry per row including empty entries.
  - `row_data`: one record per row in selection order joined with a newline, each record `LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation`, no trailing newline.
  - A literal `|`, carriage return or line feed inside a value is replaced with a single space before joining, so no value can split a record or a field. Commas are left unchanged.
- Feature: `specs/019-master-label-print`.

## 2026-12-01 - Private field naming

- Renamed 36 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.

## 2026-12-01 - Convention remediation (specs 008, 014, 015)

- `naming.private-field-underscore`: 34 finding(s) resolved.
- `xaml.spacing-scale`: 19 finding(s) resolved.
- `xaml.no-raw-fontsize`: 12 finding(s) resolved.
- `naming.static-field-s`: 2 finding(s) resolved.

- Spacing and text sizes now come from `Module_Core/Themes/TypeRamp.xaml` and
  `Module_Core/Themes/Spacing.xaml`; colours from `OverlayScrims.xaml`, `ChartPalette.xaml`, or
  `LabelArtworkPalette.xaml`. No page in this module carries a numeric size, an off-scale spacing
  value, or a colour literal.
- See `Documentation/AI-Handoff/Guardrails.md` in this module for the do and do-not list, and
  `docs/development/Application-Conventions.md` for the reasoning.
