-- ============================================================================
-- Stored Procedure: sp_Dunnage_Parts_Waitlist_Set
-- Description: Sets the waitlist item flag and waitlist name for one dunnage
--   part. A part that is not a waitlist item stores no waitlist name.
-- Parameters:
--   p_id: The dunnage_parts.id of the row to update
--   p_waitlist_item: 1 when the part is a waitlist item, 0 otherwise
--   p_waitlist_name: The name shown for the part on waitlist surfaces
--   p_user: The user making the change
-- Feature: Dunnage Waitlist Names
-- MySQL Version: 5.7 compatible
-- ============================================================================

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Dunnage_Parts_Waitlist_Set` $$

CREATE PROCEDURE `sp_Dunnage_Parts_Waitlist_Set`(
    IN p_id INT,
    IN p_waitlist_item TINYINT(1),
    IN p_waitlist_name VARCHAR(100),
    IN p_user VARCHAR(50)
)
BEGIN
    UPDATE dunnage_parts
    SET
        waitlist_item = CASE WHEN p_waitlist_item = 1 THEN 1 ELSE 0 END,
        waitlist_name = CASE
            WHEN p_waitlist_item = 1 THEN NULLIF(TRIM(p_waitlist_name), '')
            ELSE NULL
        END,
        modified_by = p_user,
        modified_date = NOW()
    WHERE id = p_id;
END $$

DELIMITER ;
