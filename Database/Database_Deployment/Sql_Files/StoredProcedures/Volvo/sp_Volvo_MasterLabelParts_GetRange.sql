-- ============================================================================
-- Procedure: sp_Volvo_MasterLabelParts_GetRange
-- Purpose: List the distinct part numbers that have rows in either
--   volvo_generated_label_data or volvo_generated_label_history for a date
--   range, so the master label dialog can suggest a part as the operator types.
-- Notes:
--   * Read only, and both tables are consulted.
--   * The dialog shows the parts; it never shows which table they came from.
-- Feature: Master Label Printing (specs/019-master-label-print)
-- ============================================================================

DELIMITER //

DROP PROCEDURE IF EXISTS `sp_Volvo_MasterLabelParts_GetRange` //

CREATE PROCEDURE `sp_Volvo_MasterLabelParts_GetRange`(
    IN p_start_date DATE,
    IN p_end_date DATE
)
BEGIN
    SELECT part_number AS part_id
    FROM (
        SELECT part_number, DATE(shipment_date) AS work_date
        FROM volvo_generated_label_data
        UNION ALL
        SELECT part_number, DATE(shipment_date) AS work_date
        FROM volvo_generated_label_history
    ) AS source
    WHERE part_number IS NOT NULL
      AND part_number <> ''
      AND (p_start_date IS NULL OR work_date >= p_start_date)
      AND (p_end_date IS NULL OR work_date <= p_end_date)
    GROUP BY part_number
    ORDER BY part_number;
END //

DELIMITER ;
