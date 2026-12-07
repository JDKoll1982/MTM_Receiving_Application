-- ============================================================================
-- Procedure: sp_Receiving_MasterLabelParts_GetRange
-- Purpose: List the distinct part numbers that have rows in either
--   receiving_label_data or receiving_history for a date range, so the master
--   label dialog can suggest a part as the operator types.
-- Notes:
--   * Read only, and both tables are consulted: a part that is still queued and
--     a part that has already been archived are both worth suggesting.
--   * The dialog shows the parts; it never shows which table they came from.
-- Feature: Master Label Printing (specs/019-master-label-print)
-- ============================================================================

DELIMITER //

DROP PROCEDURE IF EXISTS `sp_Receiving_MasterLabelParts_GetRange` //

CREATE PROCEDURE `sp_Receiving_MasterLabelParts_GetRange`(
    IN p_start_date DATE,
    IN p_end_date DATE
)
BEGIN
    SELECT part_id
    FROM (
        SELECT
            part_id,
            DATE(COALESCE(transaction_date, DATE(received_date))) AS work_date
        FROM receiving_label_data
        UNION ALL
        SELECT
            part_id,
            DATE(COALESCE(transaction_date, DATE(received_date))) AS work_date
        FROM receiving_history
    ) AS source
    WHERE part_id IS NOT NULL
      AND part_id <> ''
      AND (p_start_date IS NULL OR work_date >= p_start_date)
      AND (p_end_date IS NULL OR work_date <= p_end_date)
    GROUP BY part_id
    ORDER BY part_id;
END //

DELIMITER ;
