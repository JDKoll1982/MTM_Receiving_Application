-- ============================================================================
-- Stored Procedure: sp_Dunnage_Parts_Waitlist_GetAll
-- Description: Returns every dunnage part with its category type name and its
--   waitlist settings for the Waitlist Names settings page.
-- Parameters: None
-- Returns: id, part_id, type_name, waitlist_item, waitlist_name
-- Feature: Dunnage Waitlist Names
-- MySQL Version: 5.7 compatible
-- ============================================================================

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Dunnage_Parts_Waitlist_GetAll` $$

CREATE PROCEDURE `sp_Dunnage_Parts_Waitlist_GetAll`()
BEGIN
    SELECT
        p.id,
        p.part_id,
        t.type_name,
        p.waitlist_item,
        p.waitlist_name
    FROM dunnage_parts p
    JOIN dunnage_types t ON p.type_id = t.id
    ORDER BY t.type_name, p.part_id;
END $$

DELIMITER ;
