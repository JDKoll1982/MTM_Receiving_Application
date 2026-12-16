-- ============================================================================
-- Stored Procedure: sp_Dunnage_PartAliases_GetAll
-- Description: Returns every dunnage part alias with the part and type it
--   belongs to. The list is small and read once per work-order notes scan and
--   by the Settings alias manager.
-- Parameters: None
-- Returns: id, dunnage_part_id, part_id, waitlist_item, waitlist_name,
--   dunnage_type_name, alias, created_by, created_date, modified_by,
--   modified_date
-- Feature: Dunnage Module / Waitlist Setup
-- MySQL Version: 5.7 compatible
-- ============================================================================

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Dunnage_PartAliases_GetAll` $$

CREATE PROCEDURE `sp_Dunnage_PartAliases_GetAll`()
BEGIN
    SELECT
        a.id,
        a.dunnage_part_id,
        p.part_id,
        p.waitlist_item,
        p.waitlist_name,
        t.type_name AS dunnage_type_name,
        a.alias,
        a.created_by,
        a.created_date,
        a.modified_by,
        a.modified_date
    FROM dunnage_part_aliases a
    JOIN dunnage_parts p ON p.id = a.dunnage_part_id
    JOIN dunnage_types t ON t.id = p.type_id
    ORDER BY p.part_id, a.alias;
END $$

DELIMITER ;
