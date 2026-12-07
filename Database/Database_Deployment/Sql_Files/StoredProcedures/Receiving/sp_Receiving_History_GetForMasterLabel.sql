-- ============================================================================
-- Procedure: sp_Receiving_History_GetForMasterLabel
-- Purpose: Read the columns the shared master label dialog needs from
--   receiving_history, for one date range and, optionally, one part number.
-- Notes:
--   * Read only. The master label dialog never writes history.
--   * Returns the exact column names Dao_ReceivingLoad maps, so the dialog gets
--     the same row shape whether it reads history or the live label data.
-- Feature: Master Label Printing (specs/019-master-label-print)
-- ============================================================================

DELIMITER //

DROP PROCEDURE IF EXISTS `sp_Receiving_History_GetForMasterLabel` //

CREATE PROCEDURE `sp_Receiving_History_GetForMasterLabel`(
    IN p_start_date DATE,
    IN p_end_date DATE,
    IN p_part_id VARCHAR(50)
)
BEGIN
    SELECT
        CAST(load_guid AS CHAR) AS source_row_id,
        CAST(load_number AS CHAR) AS load_number,
        COALESCE(weight_quantity, quantity, 0) AS quantity,
        COALESCE(heat, '') AS heat_lot_number,
        COALESCE(initial_location, '') AS initial_location,
        COALESCE(po_number, '') AS po_number,
        part_id,
        DATE(COALESCE(transaction_date, DATE(received_date))) AS work_date,
        COALESCE(employee_number, 0) AS employee_number
    FROM receiving_history
    WHERE (p_start_date IS NULL OR DATE(COALESCE(transaction_date, DATE(received_date))) >= p_start_date)
      AND (p_end_date IS NULL OR DATE(COALESCE(transaction_date, DATE(received_date))) <= p_end_date)
      AND (p_part_id IS NULL OR p_part_id = '' OR part_id = p_part_id)
    ORDER BY work_date DESC, load_number DESC, id DESC;
END //

DELIMITER ;
