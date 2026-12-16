-- ============================================================================
-- Stored Procedure: sp_Dunnage_PartLinks_GetAll
-- Description: Returns every one-way dunnage part link with the names of the
--   source part and the linked part. The list is small and read once per
--   Setup dunnage add and by the Settings linked-items manager.
-- Parameters: None
-- Returns: id, source_dunnage_part_id, source_part_id, source_waitlist_name,
--   source_dunnage_type_name, linked_dunnage_part_id, linked_part_id,
--   linked_waitlist_name, linked_dunnage_type_name, created_by, created_date
-- Feature: Dunnage Module / Waitlist Setup
-- MySQL Version: 5.7 compatible
-- ============================================================================

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Dunnage_PartLinks_GetAll` $$

CREATE PROCEDURE `sp_Dunnage_PartLinks_GetAll`()
BEGIN
    SELECT
        l.id,
        l.source_dunnage_part_id,
        sp.part_id AS source_part_id,
        sp.waitlist_name AS source_waitlist_name,
        COALESCE(st.type_name, '') AS source_dunnage_type_name,
        l.linked_dunnage_part_id,
        lp.part_id AS linked_part_id,
        lp.waitlist_name AS linked_waitlist_name,
        COALESCE(lt.type_name, '') AS linked_dunnage_type_name,
        l.created_by,
        l.created_date
    FROM dunnage_part_links l
    JOIN dunnage_parts sp ON sp.id = l.source_dunnage_part_id
    LEFT JOIN dunnage_types st ON st.id = sp.type_id
    JOIN dunnage_parts lp ON lp.id = l.linked_dunnage_part_id
    LEFT JOIN dunnage_types lt ON lt.id = lp.type_id
    ORDER BY sp.part_id, lp.part_id;
END $$

DELIMITER ;
