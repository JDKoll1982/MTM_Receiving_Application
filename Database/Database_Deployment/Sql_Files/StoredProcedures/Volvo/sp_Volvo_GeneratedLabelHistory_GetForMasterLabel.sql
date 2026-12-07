-- ============================================================================
-- Procedure: sp_Volvo_GeneratedLabelHistory_GetForMasterLabel
-- Purpose: Read the columns the shared master label dialog needs from
--   volvo_generated_label_history, for one date range and, optionally, one
--   part number.
-- Notes:
--   * Read only. The master label dialog never writes history.
--   * Volvo carries no lot number or location, so the dialog shows quantity.
-- Feature: Master Label Printing (specs/019-master-label-print)
-- ============================================================================

DELIMITER //

DROP PROCEDURE IF EXISTS `sp_Volvo_GeneratedLabelHistory_GetForMasterLabel` //

CREATE PROCEDURE `sp_Volvo_GeneratedLabelHistory_GetForMasterLabel`(
    IN p_start_date DATE,
    IN p_end_date DATE,
    IN p_part_id VARCHAR(50)
)
BEGIN
    SELECT
        CAST(original_id AS CHAR) AS source_row_id,
        CAST(shipment_number AS CHAR) AS load_number,
        quantity,
        '' AS heat_lot_number,
        '' AS initial_location,
        '' AS po_number,
        part_number AS part_id,
        DATE(COALESCE(shipment_date, DATE(source_created_at))) AS work_date,
        COALESCE(employee_number, 0) AS employee_number
    FROM volvo_generated_label_history
    WHERE (p_start_date IS NULL OR DATE(COALESCE(shipment_date, DATE(source_created_at))) >= p_start_date)
      AND (p_end_date IS NULL OR DATE(COALESCE(shipment_date, DATE(source_created_at))) <= p_end_date)
      AND (p_part_id IS NULL OR p_part_id = '' OR part_number = p_part_id)
    ORDER BY work_date DESC, original_id DESC;
END //

DELIMITER ;
