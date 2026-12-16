-- ============================================================================
-- Procedure: sp_Dunnage_History_GetForMasterLabel
-- Purpose: Read the columns the shared master label dialog needs from
--   dunnage_history, for one date range and, optionally, one part number.
-- Notes:
--   * Read only. The master label dialog never writes history.
--   * Dunnage carries no lot number, so the dialog shows quantity and location.
-- Feature: Master Label Printing (specs/019-master-label-print)
-- ============================================================================

DELIMITER //

DROP PROCEDURE IF EXISTS `sp_Dunnage_History_GetForMasterLabel` //

CREATE PROCEDURE `sp_Dunnage_History_GetForMasterLabel`(
    IN p_start_date DATE,
    IN p_end_date DATE,
    IN p_part_id VARCHAR(50)
)
BEGIN
    SELECT
        load_uuid AS source_row_id,
        COALESCE(label_number, '') AS load_number,
        quantity,
        '' AS heat_lot_number,
        COALESCE(location, '') AS initial_location,
        COALESCE(po_number, '') AS po_number,
        part_id,
        DATE(received_date) AS work_date,
        COALESCE(employee_number, 0) AS employee_number
    FROM dunnage_history
    WHERE (p_start_date IS NULL OR DATE(received_date) >= p_start_date)
      AND (p_end_date IS NULL OR DATE(received_date) <= p_end_date)
      AND (p_part_id IS NULL OR p_part_id = '' OR part_id = p_part_id)
    ORDER BY COALESCE(created_at, received_date, created_date) ASC, received_date ASC, load_uuid ASC;
END //

DELIMITER ;
