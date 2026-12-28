-- Stored Procedure: sp_Receiving_Load_Update
-- Description: Updates only the receiving_history columns the caller marks changed.
--              Every unmarked column keeps its stored value, so a location-only edit can
--              never rewrite quantity, received_date, transaction_date, part_type or any other
--              recorded field. The WeightQuantity mark writes the quantity column; weight_quantity,
--              transaction_date, load_id and label_number are never written here.
--              The row is matched by its history record number when the caller supplies one,
--              and by load_guid only when it does not.
-- Parameters:  p_ChangedColumns is the comma-separated set of changed columns, compared
--              without regard to case or underscores (PartID and part_id are the same mark):
--              PartID, PartType, PONumber, POLineNumber, LoadNumber, WeightQuantity,
--              HeatLotNumber (Heat), InitialLocation, PackagesPerLoad, PackageTypeName,
--              WeightPerPackage, IsNonPOItem, ReceivedDate.
--              A blank or NULL set leaves every column as stored.
-- Notes:       Parameter names match Dao_ReceivingLoad's dictionary keys exactly (the helper
--              auto-prepends p_ to each key).
--              The active receiving_label_data row that carries the same load_id is kept
--              aligned for the same marked columns only.

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_Receiving_Load_Update` $$

CREATE PROCEDURE `sp_Receiving_Load_Update`(
    IN p_LoadID           CHAR(36),
    IN p_HistoryRecordID  INT,
    IN p_PartID           VARCHAR(50),
    IN p_PartType         VARCHAR(100),
    IN p_PONumber         VARCHAR(20),
    IN p_POLineNumber     VARCHAR(50),
    IN p_LoadNumber       INT,
    IN p_WeightQuantity   DECIMAL(18,4),
    IN p_HeatLotNumber    VARCHAR(100),
    IN p_InitialLocation  VARCHAR(50),
    IN p_PackagesPerLoad  INT,
    IN p_PackageTypeName  VARCHAR(100),
    IN p_WeightPerPackage DECIMAL(18,4),
    IN p_IsNonPOItem      TINYINT(1),
    IN p_ReceivedDate     DATETIME,
    IN p_ChangedColumns   VARCHAR(500)
)
BEGIN
    DECLARE v_old_foreign_key_checks INT DEFAULT @@FOREIGN_KEY_CHECKS;
    DECLARE v_changed VARCHAR(500) DEFAULT '';

    DECLARE v_change_part_id TINYINT(1) DEFAULT 0;
    DECLARE v_change_part_type TINYINT(1) DEFAULT 0;
    DECLARE v_change_po_number TINYINT(1) DEFAULT 0;
    DECLARE v_change_po_line_number TINYINT(1) DEFAULT 0;
    DECLARE v_change_load_number TINYINT(1) DEFAULT 0;
    DECLARE v_change_weight TINYINT(1) DEFAULT 0;
    DECLARE v_change_heat TINYINT(1) DEFAULT 0;
    DECLARE v_change_location TINYINT(1) DEFAULT 0;
    DECLARE v_change_packages TINYINT(1) DEFAULT 0;
    DECLARE v_change_package_type TINYINT(1) DEFAULT 0;
    DECLARE v_change_weight_per_package TINYINT(1) DEFAULT 0;
    DECLARE v_change_non_po TINYINT(1) DEFAULT 0;
    DECLARE v_change_received_date TINYINT(1) DEFAULT 0;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        SET FOREIGN_KEY_CHECKS = v_old_foreign_key_checks;
        RESIGNAL;
    END;

    -- Stripping the underscores lets one mark serve the model name and the column name.
    SET v_changed = LOWER(REPLACE(IFNULL(p_ChangedColumns, ''), '_', ''));

    SET v_change_part_id            = FIND_IN_SET('partid', v_changed) > 0;
    SET v_change_part_type          = FIND_IN_SET('parttype', v_changed) > 0;
    SET v_change_po_number          = FIND_IN_SET('ponumber', v_changed) > 0;
    SET v_change_po_line_number     = FIND_IN_SET('polinenumber', v_changed) > 0;
    SET v_change_load_number        = FIND_IN_SET('loadnumber', v_changed) > 0;
    SET v_change_weight             = FIND_IN_SET('weightquantity', v_changed) > 0;
    SET v_change_heat               = FIND_IN_SET('heatlotnumber', v_changed) > 0
                                   OR FIND_IN_SET('heat', v_changed) > 0;
    SET v_change_location           = FIND_IN_SET('initiallocation', v_changed) > 0;
    SET v_change_packages           = FIND_IN_SET('packagesperload', v_changed) > 0;
    SET v_change_package_type       = FIND_IN_SET('packagetypename', v_changed) > 0;
    SET v_change_weight_per_package = FIND_IN_SET('weightperpackage', v_changed) > 0;
    SET v_change_non_po             = FIND_IN_SET('isnonpoitem', v_changed) > 0;
    SET v_change_received_date      = FIND_IN_SET('receiveddate', v_changed) > 0;

    SET FOREIGN_KEY_CHECKS = 0;

    UPDATE receiving_history
    SET
        part_id            = IF(v_change_part_id, p_PartID, part_id),
        part_type          = IF(v_change_part_type, p_PartType, part_type),
        po_number          = IF(v_change_po_number, p_PONumber, po_number),
        po_line_number     = IF(v_change_po_line_number, p_POLineNumber, po_line_number),
        load_number        = IF(v_change_load_number, p_LoadNumber, load_number),
        quantity           = IF(v_change_weight, CAST(ROUND(p_WeightQuantity, 0) AS SIGNED), quantity),
        heat               = IF(v_change_heat, p_HeatLotNumber, heat),
        initial_location   = IF(v_change_location, p_InitialLocation, initial_location),
        packages_per_load  = IF(v_change_packages, p_PackagesPerLoad, packages_per_load),
        package_type_name  = IF(v_change_package_type, p_PackageTypeName, package_type_name),
        weight_per_package = IF(v_change_weight_per_package, p_WeightPerPackage, weight_per_package),
        is_non_po_item     = IF(v_change_non_po, IFNULL(p_IsNonPOItem, 0), is_non_po_item),
        received_date      = IF(v_change_received_date, p_ReceivedDate, received_date)
    WHERE (
            p_HistoryRecordID IS NOT NULL
            AND p_HistoryRecordID > 0
            AND id = p_HistoryRecordID
          )
       OR (
            (p_HistoryRecordID IS NULL OR p_HistoryRecordID <= 0)
            AND p_LoadID IS NOT NULL
            AND p_LoadID <> ''
            AND load_guid = p_LoadID
          );

    UPDATE receiving_label_data
    SET
        part_id            = IF(v_change_part_id, p_PartID, part_id),
        part_type          = IF(v_change_part_type, p_PartType, part_type),
        po_number          = IF(v_change_po_number, p_PONumber, po_number),
        po_line_number     = IF(v_change_po_line_number, p_POLineNumber, po_line_number),
        load_number        = IF(v_change_load_number, p_LoadNumber, load_number),
        quantity           = IF(v_change_weight, CAST(ROUND(p_WeightQuantity, 0) AS SIGNED), quantity),
        heat               = IF(v_change_heat, p_HeatLotNumber, heat),
        initial_location   = IF(v_change_location, p_InitialLocation, initial_location),
        packages_per_load  = IF(v_change_packages, p_PackagesPerLoad, packages_per_load),
        package_type_name  = IF(v_change_package_type, p_PackageTypeName, package_type_name),
        weight_per_package = IF(v_change_weight_per_package, p_WeightPerPackage, weight_per_package),
        is_non_po_item     = IF(v_change_non_po, IFNULL(p_IsNonPOItem, 0), is_non_po_item),
        received_date      = IF(v_change_received_date, p_ReceivedDate, received_date)
    WHERE p_LoadID IS NOT NULL
      AND p_LoadID <> ''
      AND load_id = p_LoadID;

    SET FOREIGN_KEY_CHECKS = v_old_foreign_key_checks;
END $$

DELIMITER ;