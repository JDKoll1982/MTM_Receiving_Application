-- Stored Procedure: sp_Receiving_LabelData_GetAll
-- Description: Retrieves all rows from receiving_label_data (the active print queue).
--              Used by Edit Mode "Current Labels" and the saved-label print picker.
--              Rows are ordered by their auto-increment id, the order they were entered
--              into the database, so preview and print order match entry order.
--              Returns actual snake_case column names from receiving_label_data.

DROP PROCEDURE IF EXISTS `sp_Receiving_LabelData_GetAll`;

DELIMITER $$

CREATE PROCEDURE `sp_Receiving_LabelData_GetAll`()
BEGIN
    SELECT
        id,
        load_id,
        part_id,
        part_description,
        part_type,
        po_number,
        po_line_number,
        po_vendor,
        po_status,
        po_due_date,
        qty_ordered,
        unit_of_measure,
        remaining_quantity,
        load_number,
        COALESCE(weight_quantity, quantity) AS weight_quantity,
        quantity,
        heat,
        heat_shape_code,
        heat_color_code,
        initial_location,
        packages_per_load,
        package_type_name,
        weight_per_package,
        is_non_po_item,
        received_date,
        created_at,
        user_id,
        user_set_customer_name,
        user_set_variable,
        employee_number,
        is_quality_hold_required,
        is_quality_hold_acknowledged,
        is_reprint,
        quality_hold_restriction_type
    FROM receiving_label_data
    ORDER BY id ASC;
END $$

DELIMITER ;
