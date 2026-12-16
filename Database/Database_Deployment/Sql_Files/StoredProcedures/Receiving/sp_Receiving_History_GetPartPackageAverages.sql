-- ============================================================================
-- Procedure: sp_Receiving_History_GetPartPackageAverages
-- Purpose: Per-part average weight/quantity of one completed load/skid.
--          Combines archived receiving_history rows with rows still in the
--          active receiving_label_data queue so recent receipts count too.
-- Notes:   Read only. Reprint queue rows (is_reprint = 1) are copies of a
--          history row, not another skid, so they are excluded. Rows with a
--          zero or negative weight/quantity are skipped.
-- ============================================================================

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Receiving_History_GetPartPackageAverages` $$

CREATE PROCEDURE `sp_Receiving_History_GetPartPackageAverages`()
BEGIN
    WITH all_loads AS (
        SELECT
            part_id,
            COALESCE(weight_quantity, quantity, 0) AS quantity_value,
            COALESCE(NULLIF(TRIM(package_type_name), ''), '') AS package_type_name,
            COALESCE(received_date, created_at, transaction_date) AS sort_moment,
            id,
            1 AS source_rank
        FROM receiving_history
        WHERE COALESCE(is_reprint, 0) = 0
          AND TRIM(part_id) <> ''
        UNION ALL
        SELECT
            part_id,
            COALESCE(weight_quantity, quantity, 0) AS quantity_value,
            COALESCE(NULLIF(TRIM(package_type_name), ''), '') AS package_type_name,
            COALESCE(received_date, created_at, transaction_date) AS sort_moment,
            id,
            2 AS source_rank
        FROM receiving_label_data
        WHERE COALESCE(is_reprint, 0) = 0
          AND TRIM(part_id) <> ''
    ),
    valid_loads AS (
        SELECT
            part_id,
            quantity_value,
            package_type_name,
            sort_moment,
            id,
            source_rank
        FROM all_loads
        WHERE quantity_value > 0
    ),
    totals AS (
        SELECT
            part_id,
            COUNT(*) AS load_count,
            SUM(quantity_value) AS total_weight_quantity
        FROM valid_loads
        GROUP BY part_id
    ),
    latest_package_type AS (
        SELECT
            part_id,
            package_type_name,
            ROW_NUMBER() OVER (
                PARTITION BY part_id
                ORDER BY sort_moment DESC, id DESC, source_rank DESC
            ) AS package_rank
        FROM valid_loads
        WHERE package_type_name <> ''
    )
    SELECT
        t.part_id,
        t.load_count,
        t.total_weight_quantity,
        COALESCE(l.package_type_name, '') AS package_type_name
    FROM totals t
    LEFT JOIN latest_package_type l
        ON l.part_id = t.part_id
       AND l.package_rank = 1
    ORDER BY t.part_id;
END $$

DELIMITER ;
