-- Stored Procedure: sp_Receiving_LabelData_ClearToHistory
-- Description: Atomically moves all rows from receiving_label_data (queue) to receiving_history (archive)
-- Lifecycle: Clear Label Data -> Queue to History + Queue Delete
-- Notes:    part_type is archived with the row. It used to be left out of this copy, so every history
--           row carried NULL and every reprint printed a tag with no part type — "ID" instead of
--           "Coil ID", and "Receiving Tag" instead of "Coil Tag". A column the label reads must be
--           carried here or the reprint is the copy that goes wrong.
--           weight_quantity is archived too. It used to be left out, so a reprint copied a NULL weight
--           and the app's saved-label list and native label showed 0 while LABELVIEW, which reads
--           quantity, still showed the right number.

DROP PROCEDURE IF EXISTS `sp_Receiving_LabelData_ClearToHistory`;

DELIMITER $$

CREATE PROCEDURE `sp_Receiving_LabelData_ClearToHistory`(
    IN p_archived_by VARCHAR(100),
    IN p_employee_number INT,
    IN p_clear_all TINYINT(1),
    OUT p_rows_moved INT,
    OUT p_archive_batch_id CHAR(36),
    OUT p_status INT,
    OUT p_error_message VARCHAR(1000)
)
BEGIN
    DECLARE v_rows_to_move INT DEFAULT 0;
    DECLARE v_old_foreign_key_checks INT DEFAULT @@FOREIGN_KEY_CHECKS;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        SET FOREIGN_KEY_CHECKS = v_old_foreign_key_checks;
        SET p_rows_moved = 0;
        SET p_status = 1;
        SET p_error_message = 'Clear Label Data failed. Transaction rolled back.';
    END;

    SET FOREIGN_KEY_CHECKS = 0;

    SET p_rows_moved = 0;
    SET p_status = 0;
    SET p_error_message = NULL;
    SET p_archive_batch_id = UUID();

    IF COALESCE(p_clear_all, 0) = 0 AND COALESCE(p_employee_number, 0) <= 0 THEN
        SET p_status = 1;
        SET p_error_message = 'A valid employee number is required to clear your own receiving label rows.';
    ELSE
        START TRANSACTION;

        SELECT COUNT(*) INTO v_rows_to_move
        FROM receiving_label_data
        WHERE COALESCE(p_clear_all, 0) = 1
           OR employee_number = p_employee_number;

        IF v_rows_to_move = 0 THEN
            COMMIT;
            SET p_rows_moved = 0;
            SET p_status = 0;
            SET p_error_message = NULL;
        ELSE
        -- Insert into receiving_history using snake_case column names
        -- that match the current receiving_history table schema.
        -- packages_per_load remains the package-count snapshot, while
        -- coils_on_skid preserves the coil-count field and is no longer
        -- repurposed to store packages_per_load during archival.
        -- load_guid uniquely identifies app-generated records; the
        -- ON DUPLICATE KEY clause prevents double-archiving.
        -- Rows with is_reprint = 1 are already in receiving_history; skip the INSERT for them.
        INSERT INTO receiving_history
        (
            load_guid,
            load_id,
            quantity,
            weight_quantity,
            part_id,
            part_description,
            part_type,
            po_number,
            po_line_number,
            po_vendor,
            employee_number,
            heat,
            heat_shape_code,
            heat_color_code,
            received_date,
            transaction_date,
            created_at,
            initial_location,
            load_number,
            packages_per_load,
            package_type_name,
            weight_per_package,
            coils_on_skid,
            label_number,
            vendor_name,
            po_status,
            po_due_date,
            qty_ordered,
            unit_of_measure,
            remaining_quantity,
            user_id,
            user_set_customer_name,
            user_set_variable,
            is_non_po_item,
            is_quality_hold_required,
            is_quality_hold_acknowledged,
            quality_hold_restriction_type,
            part_skid_sequence,
            part_skid_total
        )
        SELECT
            COALESCE(rld.load_id, UUID())                              AS load_guid,
            rld.load_id                                                AS load_id,
            rld.quantity                                               AS quantity,
            rld.weight_quantity                                        AS weight_quantity,
            rld.part_id                                                AS part_id,
            rld.part_description                                       AS part_description,
            rld.part_type                                              AS part_type,
            rld.po_number                                              AS po_number,
            rld.po_line_number                                         AS po_line_number,
            rld.po_vendor                                              AS po_vendor,
            rld.employee_number                                        AS employee_number,
            rld.heat                                                   AS heat,
            rld.heat_shape_code                                        AS heat_shape_code,
            rld.heat_color_code                                        AS heat_color_code,
            rld.received_date                                          AS received_date,
            COALESCE(DATE(rld.received_date), rld.transaction_date)    AS transaction_date,
            COALESCE(rld.received_date, rld.created_at, CURRENT_TIMESTAMP) AS created_at,
            rld.initial_location                                       AS initial_location,
            rld.load_number                                            AS load_number,
            rld.packages_per_load                                      AS packages_per_load,
            rld.package_type_name                                      AS package_type_name,
            rld.weight_per_package                                     AS weight_per_package,
            rld.coils_on_skid                                          AS coils_on_skid,
            COALESCE(rld.label_number, 1)                              AS label_number,
            COALESCE(rld.vendor_name, rld.po_vendor)                   AS vendor_name,
            rld.po_status                                              AS po_status,
            rld.po_due_date                                            AS po_due_date,
            rld.qty_ordered                                            AS qty_ordered,
            COALESCE(NULLIF(rld.unit_of_measure, ''), 'EA')            AS unit_of_measure,
            rld.remaining_quantity                                     AS remaining_quantity,
            rld.user_id                                                AS user_id,
            rld.user_set_customer_name                                 AS user_set_customer_name,
            rld.user_set_variable                                      AS user_set_variable,
            COALESCE(rld.is_non_po_item, 0)                            AS is_non_po_item,
            COALESCE(rld.is_quality_hold_required, 0)                  AS is_quality_hold_required,
            COALESCE(rld.is_quality_hold_acknowledged, 0)              AS is_quality_hold_acknowledged,
            rld.quality_hold_restriction_type                          AS quality_hold_restriction_type,
            rld.part_skid_sequence                                     AS part_skid_sequence,
            rld.part_skid_total                                        AS part_skid_total
          FROM receiving_label_data rld
          WHERE rld.is_reprint = 0
            AND (COALESCE(p_clear_all, 0) = 1
              OR rld.employee_number = p_employee_number)
        ON DUPLICATE KEY UPDATE
            load_id          = VALUES(load_id),
            quantity         = VALUES(quantity),
            weight_quantity  = VALUES(weight_quantity),
            part_id          = VALUES(part_id),
            part_description = VALUES(part_description),
            po_number        = VALUES(po_number),
            po_line_number   = VALUES(po_line_number),
            po_vendor        = VALUES(po_vendor),
            employee_number  = VALUES(employee_number),
            heat             = VALUES(heat),
            heat_shape_code  = VALUES(heat_shape_code),
            heat_color_code  = VALUES(heat_color_code),
            received_date    = VALUES(received_date),
            transaction_date = VALUES(transaction_date),
            created_at       = VALUES(created_at),
            initial_location = VALUES(initial_location),
            load_number      = VALUES(load_number),
            packages_per_load = VALUES(packages_per_load),
            package_type_name = VALUES(package_type_name),
            weight_per_package = VALUES(weight_per_package),
            coils_on_skid    = VALUES(coils_on_skid),
            label_number     = VALUES(label_number),
            vendor_name      = VALUES(vendor_name),
            po_status        = VALUES(po_status),
            po_due_date      = VALUES(po_due_date),
            qty_ordered      = VALUES(qty_ordered),
            unit_of_measure  = VALUES(unit_of_measure),
            remaining_quantity = VALUES(remaining_quantity),
            user_id          = VALUES(user_id),
            user_set_customer_name = VALUES(user_set_customer_name),
            user_set_variable = VALUES(user_set_variable),
            is_non_po_item   = VALUES(is_non_po_item),
            is_quality_hold_required = VALUES(is_quality_hold_required),
            is_quality_hold_acknowledged = VALUES(is_quality_hold_acknowledged),
            quality_hold_restriction_type = VALUES(quality_hold_restriction_type),
            part_skid_sequence = VALUES(part_skid_sequence),
            part_skid_total  = VALUES(part_skid_total);

        -- Delete all matching rows (including reprint rows — they don't need to go to history).
        DELETE FROM receiving_label_data
        WHERE COALESCE(p_clear_all, 0) = 1
           OR employee_number = p_employee_number;

            COMMIT;

            SET p_rows_moved = v_rows_to_move;
            SET p_status = 0;
            SET p_error_message = NULL;
        END IF;
    END IF;
    SET FOREIGN_KEY_CHECKS = v_old_foreign_key_checks;
END $$

DELIMITER ;
