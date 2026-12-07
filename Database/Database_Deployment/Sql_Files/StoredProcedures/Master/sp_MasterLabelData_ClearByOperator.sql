DROP PROCEDURE IF EXISTS `sp_MasterLabelData_ClearByOperator`;

DELIMITER $$

CREATE PROCEDURE `sp_MasterLabelData_ClearByOperator`(
    IN p_module VARCHAR(20),
    IN p_employee_number INT,
    IN p_clear_all TINYINT(1),
    OUT p_rows_deleted INT,
    OUT p_status INT,
    OUT p_error_message VARCHAR(1000)
)
BEGIN
    -- Deletes master labels for one module only, either the caller's own rows or
    -- every operator's rows when the clear-everything form is used. The module's
    -- existing Admin/Developer gate runs before this call; no role check is made
    -- here.
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        GET DIAGNOSTICS CONDITION 1 p_error_message = MESSAGE_TEXT;
        SET p_status = 1;
        SET p_rows_deleted = 0;
        ROLLBACK;
    END;

    SET p_rows_deleted = 0;
    SET p_error_message = '';

    IF p_module IS NULL OR p_module NOT IN ('Receiving', 'Dunnage', 'Volvo') THEN
        SET p_status = 1;
        SET p_error_message = CONCAT(
            'Module must be Receiving, Dunnage, or Volvo (got ',
            COALESCE(p_module, 'NULL'),
            ')'
        );

    ELSEIF COALESCE(p_clear_all, 0) = 0 AND COALESCE(p_employee_number, 0) <= 0 THEN
        SET p_status = 1;
        SET p_error_message = 'An employee number is required to clear your own master labels';

    ELSE
        START TRANSACTION;

        DELETE FROM master_label_data
        WHERE module = p_module
          AND (COALESCE(p_clear_all, 0) = 1 OR operator_employee_number = p_employee_number);

        SET p_rows_deleted = ROW_COUNT();
        SET p_status = 0;

        COMMIT;
    END IF;
END $$

DELIMITER ;

-- ---------------------------------------------------------------------------
-- MANUAL TESTS
-- Toggle with Database/Scripts/SetTestBlockState/Set-SqlTestBlockState.ps1.
-- ---------------------------------------------------------------------------
--
-- TEST BLOCK START: TEST 1 - Clear one operator's labels
-- SET @rows_deleted = NULL;
-- SET @status = NULL;
-- SET @error_message = NULL;
-- CALL sp_MasterLabelData_ClearByOperator('Receiving', 1001, 0, @rows_deleted, @status, @error_message);
-- SELECT
--     'TEST 1 - Clear Own Rows' AS TestName,
--     @status AS Status,
--     @rows_deleted AS RowsDeleted,
--     @error_message AS ErrorMessage;
-- TEST BLOCK END: TEST 1 - Clear one operator's labels
--
-- TEST BLOCK START: TEST 2 - Clear every operator's labels for one module
-- SET @rows_deleted = NULL;
-- SET @status = NULL;
-- SET @error_message = NULL;
-- CALL sp_MasterLabelData_ClearByOperator('Receiving', 0, 1, @rows_deleted, @status, @error_message);
-- SELECT
--     'TEST 2 - Clear All Rows' AS TestName,
--     @status AS Status,
--     @rows_deleted AS RowsDeleted,
--     @error_message AS ErrorMessage;
-- TEST BLOCK END: TEST 2 - Clear every operator's labels for one module
