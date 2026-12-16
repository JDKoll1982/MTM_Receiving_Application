-- ============================================================================
-- Stored Procedure: sp_Dunnage_PartAliases_Insert
-- Description: Adds an alias for one dunnage part. A blank alias, an unknown
--   part id, or an alias the part already has inserts nothing and returns
--   p_new_id = 0, so the caller can report the outcome without an error.
-- Parameters:
--   p_dunnage_part_id: The dunnage_parts.id the alias belongs to
--   p_alias: The phrase a work order note may use for the part
--   p_user: The user making the change
--   p_new_id: OUT - the new dunnage_part_aliases.id, or 0 when nothing was added
-- Feature: Dunnage Module / Waitlist Setup
-- MySQL Version: 5.7 compatible
-- ============================================================================

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Dunnage_PartAliases_Insert` $$

CREATE PROCEDURE `sp_Dunnage_PartAliases_Insert`(
    IN p_dunnage_part_id INT,
    IN p_alias VARCHAR(100),
    IN p_user VARCHAR(50),
    OUT p_new_id INT
)
BEGIN
    DECLARE v_alias VARCHAR(100);

    SET v_alias = TRIM(COALESCE(p_alias, ''));
    SET p_new_id = 0;

    IF p_dunnage_part_id IS NOT NULL
       AND p_dunnage_part_id > 0
       AND v_alias <> ''
       AND EXISTS (SELECT 1 FROM dunnage_parts WHERE id = p_dunnage_part_id)
       AND NOT EXISTS (
           SELECT 1
           FROM dunnage_part_aliases existing
           WHERE existing.dunnage_part_id = p_dunnage_part_id
             AND existing.alias = v_alias
       )
    THEN
        INSERT INTO dunnage_part_aliases (
            dunnage_part_id,
            alias,
            created_by,
            created_date
        ) VALUES (
            p_dunnage_part_id,
            v_alias,
            COALESCE(NULLIF(TRIM(p_user), ''), 'unknown'),
            NOW()
        );

        SET p_new_id = LAST_INSERT_ID();
    END IF;
END $$

DELIMITER ;
