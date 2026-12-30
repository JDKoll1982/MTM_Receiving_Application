-- ============================================================================
-- Table: master_label_data
-- Description: One row per saved master label. A master label summarizes a set
--   of selected rows from a module's current label queue into a single printed
--   label: the rows' combined piece quantity, their lot numbers joined with a
--   pipe, their per-row detail joined with newlines, and the printed
--   part/quantity/PO lines joined with newlines. A label may cover more than
--   one PO number or part number.
-- Notes:
--   * LabelView 2022 reads this table directly over ODBC. Column names, types
--     and meanings are a published contract and must not drift. That is also
--     why there is no JSON or blob column: every value stays queryable.
--   * The table stands alone. There is no foreign key and no history table,
--     because rows must survive the source queue being cleared.
--   * There is deliberately no unique key on
--     (module, operator_employee_number, label_index): a later session numbers
--     its own labels from 1 again while earlier rows keep their own values.
-- Feature: Master Label Printing (specs/019-master-label-print)
-- MySQL Version: 5.7 compatible
-- ============================================================================

CREATE TABLE IF NOT EXISTS master_label_data (
    id INT AUTO_INCREMENT PRIMARY KEY COMMENT 'Unique identifier for the master label row',
    module VARCHAR(20) NOT NULL COMMENT 'Calling module: Receiving, Dunnage, or Volvo',
    operator_employee_number INT NOT NULL COMMENT 'Employee number of the operator who built and saved the label; greater than zero',
    operator_name VARCHAR(100) NOT NULL COMMENT 'Signed-in Windows user name at save time',
    work_date DATE NOT NULL COMMENT 'Work date of the source rows, not the save time',
    po_number VARCHAR(1000) NULL COMMENT 'Distinct PO numbers or references in label order, separated by a comma and a space; empty when the module has none',
    part_id VARCHAR(1000) NOT NULL COMMENT 'Distinct part identifiers in label order, separated by a comma and a space',
    location VARCHAR(1000) NULL COMMENT 'Distinct locations in label order, separated by a comma and a space; empty when the module has none',
    piece_quantity DECIMAL(18,2) NOT NULL COMMENT 'Exactly the sum of the rows WeightQuantity; greater than zero; never operator-edited',
    source_row_count INT NOT NULL COMMENT 'Number of source rows combined; at least one',
    lot_numbers TEXT NOT NULL COMMENT 'Heat/lot numbers in selection order, separated by a pipe; one entry per row, including empty ones',
    row_data TEXT NOT NULL COMMENT 'One record per row in selection order, separated by newline; each record is LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation',
    line_data TEXT NOT NULL COMMENT 'One record per printed line in label order, separated by newline; each record is PartId|Quantity|PoNumber',
    label_index INT NOT NULL COMMENT 'Counts from 1 within one dialog session; a later session restarts at 1; at least one',
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP COMMENT 'Timestamp when the row was written',
    created_by VARCHAR(100) NOT NULL COMMENT 'Signed-in Windows user name that wrote the row',
    KEY idx_master_label_data_module_operator (module, operator_employee_number) COMMENT 'Operator read and clear',
    KEY idx_master_label_data_module_date (module, work_date) COMMENT 'Operational queries by module and work date'
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci COMMENT = 'Saved master labels read directly by LabelView 2022 over ODBC';
