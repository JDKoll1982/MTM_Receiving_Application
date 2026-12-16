-- ============================================================================
-- Stored Procedure: sp_Dunnage_PartLinks_Insert
-- Description: Links one waitlist dunnage part to a source waitlist dunnage
--   part, one way. A missing id, the same part on both ends, a part that is
--   not a waitlist item, or a link that already exists inserts nothing and
--   returns p_new_id = 0, so the caller can report the outcome without an
--   error.
-- Parameters:
--   p_source_dunnage_part_id: The dunnage_parts.id the setup tech picks
--   p_linked_dunnage_part_id: The dunnage_parts.id added automatically with it
--   p_user: The user making the change
--   p_new_id: OUT - the new dunnage_part_links.id, or 0 when nothing was added
-- Feature: Dunnage Module / Waitlist Setup
-- MySQL Version: 5.7 compatible
-- ============================================================================

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Dunnage_PartLinks_Insert` $$

CREATE PROCEDURE `sp_Dunnage_PartLinks_Insert`(
    IN p_source_dunnage_part_id INT,
    IN p_linked_dunnage_part_id INT,
    IN p_user VARCHAR(50),
    OUT p_new_id INT
)
BEGIN
    SET p_new_id = 0;

    IF p_source_dunnage_part_id IS NOT NULL
       AND p_linked_dunnage_part_id IS NOT NULL
       AND p_source_dunnage_part_id > 0
       AND p_linked_dunnage_part_id > 0
       AND p_source_dunnage_part_id <> p_linked_dunnage_part_id
       AND EXISTS (
           SELECT 1
           FROM dunnage_parts source_part
           WHERE source_part.id = p_source_dunnage_part_id
             AND source_part.waitlist_item = 1
       )
       AND EXISTS (
           SELECT 1
           FROM dunnage_parts linked_part
           WHERE linked_part.id = p_linked_dunnage_part_id
             AND linked_part.waitlist_item = 1
       )
       AND NOT EXISTS (
           SELECT 1
           FROM dunnage_part_links existing
           WHERE existing.source_dunnage_part_id = p_source_dunnage_part_id
             AND existing.linked_dunnage_part_id = p_linked_dunnage_part_id
       )
    THEN
        INSERT INTO dunnage_part_links (
            source_dunnage_part_id,
            linked_dunnage_part_id,
            created_by,
            created_date
        ) VALUES (
            p_source_dunnage_part_id,
            p_linked_dunnage_part_id,
            COALESCE(NULLIF(TRIM(p_user), ''), 'unknown'),
            NOW()
        );

        SET p_new_id = LAST_INSERT_ID();
    END IF;
END $$

DELIMITER ;
