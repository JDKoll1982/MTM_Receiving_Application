-- Stored Procedure: sp_Receiving_LabelData_SetMarking
-- Purpose:  Writes a lot's marking codes onto an existing receiving queue row, as the marking-only
--           retry path. A receipt whose marking was never resolved still saves; this procedure lets
--           the operator repair that marking afterwards without re-submitting the receipt.
--           Additive by design: the existing insert and update procedures keep their current
--           signatures, so a build that predates this feature continues to call them unchanged
--           and simply never sets a marking.
--           The marking is resolved once by the application and copied here verbatim. Nothing
--           recomputes it, so a row keeps the marking the handler actually saw.
-- Parameters:
--   p_load_id          CHAR(36)    - Queue row to mark, matched on load_id.
--   p_heat_shape_code  VARCHAR(32) - Shape emoji, or null to clear the marking.
--   p_heat_color_code  VARCHAR(32) - Color code, or null to clear the marking.
-- Returns:  rows_updated - 1 when the queue row now carries the supplied marking.
-- Errors:   SQLSTATE 45000 when no queue row matches the supplied load id.
-- Notes:    Idempotent. Only the two marking columns are written, never the receipt itself, so a
--           retry can never re-submit the receipt. A row that already carries the supplied codes is
--           left untouched and still reported as marked, so repeating the call reads the same.

DROP PROCEDURE IF EXISTS `sp_Receiving_LabelData_SetMarking`;

DELIMITER $$
CREATE PROCEDURE `sp_Receiving_LabelData_SetMarking`(
    IN p_load_id CHAR(36),
    IN p_heat_shape_code VARCHAR(32),
    IN p_heat_color_code VARCHAR(32)
)
BEGIN
    DECLARE v_exists INT DEFAULT 0;
    DECLARE v_rows_marked INT DEFAULT 0;

    SELECT COUNT(*)
    INTO v_exists
    FROM `receiving_label_data`
    WHERE `load_id` = p_load_id;

    IF v_exists = 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'No queued receiving row matches that load id.';
    END IF;

    UPDATE `receiving_label_data`
    SET
        `heat_shape_code` = p_heat_shape_code,
        `heat_color_code` = p_heat_color_code
    WHERE `load_id` = p_load_id
      AND (
          NOT (`heat_shape_code` <=> p_heat_shape_code)
          OR NOT (`heat_color_code` <=> p_heat_color_code)
      );

    SELECT COUNT(*)
    INTO v_rows_marked
    FROM `receiving_label_data`
    WHERE `load_id` = p_load_id
      AND `heat_shape_code` <=> p_heat_shape_code
      AND `heat_color_code` <=> p_heat_color_code;

    SELECT v_rows_marked AS rows_updated;
END $$
DELIMITER ;
