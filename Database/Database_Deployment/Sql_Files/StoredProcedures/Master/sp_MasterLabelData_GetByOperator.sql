DROP PROCEDURE IF EXISTS `sp_MasterLabelData_GetByOperator`;

DELIMITER $$

CREATE PROCEDURE `sp_MasterLabelData_GetByOperator`(
    IN p_module VARCHAR(20),
    IN p_operator_employee_number INT
)
BEGIN
    -- Returns only the requested operator's rows for the requested module.
    -- History and saved tables are never read: a master label is built from the
    -- module's current queue.
    SELECT
        id,
        module,
        operator_employee_number,
        operator_name,
        work_date,
        po_number,
        part_id,
        location,
        piece_quantity,
        source_row_count,
        lot_numbers,
        row_data,
        line_data,
        label_index,
        created_at,
        created_by
    FROM master_label_data
    WHERE module = p_module
      AND operator_employee_number = p_operator_employee_number
    ORDER BY label_index ASC, id ASC;
END $$

DELIMITER ;

-- ---------------------------------------------------------------------------
-- MANUAL TESTS
-- Toggle with Database/Scripts/SetTestBlockState/Set-SqlTestBlockState.ps1.
-- ---------------------------------------------------------------------------
--
-- TEST BLOCK START: TEST 1 - Read one operator's labels
-- CALL sp_MasterLabelData_GetByOperator('Receiving', 1001);
-- TEST BLOCK END: TEST 1 - Read one operator's labels
