DROP PROCEDURE IF EXISTS `sp_MasterLabelData_Insert`;

DELIMITER $$

CREATE PROCEDURE `sp_MasterLabelData_Insert`(
    IN p_module VARCHAR(20),
    IN p_operator_employee_number INT,
    IN p_operator_name VARCHAR(100),
    IN p_work_date DATE,
    IN p_po_number VARCHAR(1000),
    IN p_part_id VARCHAR(1000),
    IN p_location VARCHAR(1000),
    IN p_piece_quantity DECIMAL(18,2),
    IN p_source_row_count INT,
    IN p_lot_numbers TEXT,
    IN p_row_data TEXT,
    IN p_line_data TEXT,
    IN p_label_index INT,
    IN p_created_by VARCHAR(100),
    OUT p_new_id INT,
    OUT p_status INT,
    OUT p_error_message VARCHAR(1000)
)
BEGIN
    -- Writes one saved master label. Every caller-supplied identity value is
    -- validated here because LabelView reads the row directly and cannot repair
    -- a bad one. This procedure deliberately opens no transaction of its own: the
    -- caller wraps a multi-label save in one transaction, and an inner
    -- START TRANSACTION would implicitly commit that outer transaction and break
    -- the all-or-nothing guarantee.
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        GET DIAGNOSTICS CONDITION 1 p_error_message = MESSAGE_TEXT;
        SET p_status = 1;
        SET p_new_id = NULL;
    END;

    SET p_new_id = NULL;
    SET p_error_message = '';

    IF p_module IS NULL OR p_module NOT IN ('Receiving', 'Dunnage', 'Volvo') THEN
        SET p_status = 1;
        SET p_error_message = CONCAT(
            'Module must be Receiving, Dunnage, or Volvo (got ',
            COALESCE(p_module, 'NULL'),
            ')'
        );

    ELSEIF p_piece_quantity IS NULL OR p_piece_quantity <= 0 THEN
        SET p_status = 1;
        SET p_error_message = 'Piece quantity must be greater than zero';

    ELSEIF p_source_row_count IS NULL OR p_source_row_count <= 0 THEN
        SET p_status = 1;
        SET p_error_message = 'Source row count must be at least one';

    ELSEIF p_label_index IS NULL OR p_label_index <= 0 THEN
        SET p_status = 1;
        SET p_error_message = 'Label index must be at least one';

    ELSE
        INSERT INTO master_label_data (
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
            created_by
        ) VALUES (
            p_module,
            p_operator_employee_number,
            p_operator_name,
            p_work_date,
            NULLIF(TRIM(p_po_number), ''),
            p_part_id,
            NULLIF(TRIM(p_location), ''),
            p_piece_quantity,
            p_source_row_count,
            COALESCE(p_lot_numbers, ''),
            COALESCE(p_row_data, ''),
            COALESCE(p_line_data, ''),
            p_label_index,
            p_created_by
        );

        SET p_new_id = LAST_INSERT_ID();
        SET p_status = 0;
    END IF;
END $$

DELIMITER ;

-- ---------------------------------------------------------------------------
-- MANUAL TESTS
-- Toggle with Database/Scripts/SetTestBlockState/Set-SqlTestBlockState.ps1.
-- Every line inside a block stays commented so the file is safe to review.
-- ---------------------------------------------------------------------------
--
-- TEST BLOCK START: TEST 1 - Valid master label insert
-- SET @new_id = NULL;
-- SET @status = NULL;
-- SET @error_message = NULL;
-- CALL sp_MasterLabelData_Insert(
--     'Receiving',
--     1001,
--     'DOMAIN\testuser01',
--     CURRENT_DATE,
--     'TEST-PO-0001',
--     'TEST-PART-01',
--     'TEST-LOC-01',
--     192.00,
--     4,
--     'TEST-LOT-1|TEST-LOT-2|TEST-LOT-3|TEST-LOT-4',
--     'TEST-LOAD-1|48|TEST-LOT-1|TEST-LOC-01
-- TEST-LOAD-2|48|TEST-LOT-2|TEST-LOC-01
-- TEST-LOAD-3|48|TEST-LOT-3|TEST-LOC-01
-- TEST-LOAD-4|48|TEST-LOT-4|TEST-LOC-01',
--     'TEST-PART-01|192|TEST-PO-0001',
--     1,
--     'DOMAIN\testuser01',
--     @new_id,
--     @status,
--     @error_message
-- );
-- SELECT
--     'TEST 1 - Valid Insert' AS TestName,
--     @status AS Status,
--     @error_message AS ErrorMessage,
--     @new_id AS NewId,
--     (
--         SELECT COUNT(*)
--         FROM master_label_data
--         WHERE po_number = 'TEST-PO-0001'
--     ) AS RowsWritten;
-- TEST BLOCK END: TEST 1 - Valid master label insert
--
-- TEST BLOCK START: TEST 2 - Unknown module is rejected
-- SET @new_id = NULL;
-- SET @status = NULL;
-- SET @error_message = NULL;
-- CALL sp_MasterLabelData_Insert(
--     'Unknown',
--     1001,
--     'DOMAIN\testuser01',
--     CURRENT_DATE,
--     'TEST-PO-0002',
--     'TEST-PART-01',
--     'TEST-LOC-01',
--     48.00,
--     1,
--     'TEST-LOT-1',
--     'TEST-LOAD-1|48|TEST-LOT-1|TEST-LOC-01',
--     'TEST-PART-01|48|TEST-PO-0002',
--     1,
--     'DOMAIN\testuser01',
--     @new_id,
--     @status,
--     @error_message
-- );
-- SELECT
--     'TEST 2 - Unknown Module' AS TestName,
--     @status AS Status,
--     @error_message AS ErrorMessage;
-- TEST BLOCK END: TEST 2 - Unknown module is rejected
