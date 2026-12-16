-- ============================================================================
-- Stored Procedure: sp_Dunnage_PartLinks_Delete
-- Description: Removes one dunnage part link by its own id.
-- Parameters:
--   p_id: The dunnage_part_links.id to remove
-- Feature: Dunnage Module / Waitlist Setup
-- MySQL Version: 5.7 compatible
-- ============================================================================

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Dunnage_PartLinks_Delete` $$

CREATE PROCEDURE `sp_Dunnage_PartLinks_Delete`(
    IN p_id INT
)
BEGIN
    DELETE FROM dunnage_part_links
    WHERE id = p_id;
END $$

DELIMITER ;
