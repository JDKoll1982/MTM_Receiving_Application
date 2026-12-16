-- ============================================================================
-- Stored Procedure: sp_Dunnage_PartAliases_Delete
-- Description: Removes one dunnage part alias by its own id.
-- Parameters:
--   p_id: The dunnage_part_aliases.id to remove
-- Feature: Dunnage Module / Waitlist Setup
-- MySQL Version: 5.7 compatible
-- ============================================================================

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Dunnage_PartAliases_Delete` $$

CREATE PROCEDURE `sp_Dunnage_PartAliases_Delete`(
    IN p_id INT
)
BEGIN
    DELETE FROM dunnage_part_aliases
    WHERE id = p_id;
END $$

DELIMITER ;
