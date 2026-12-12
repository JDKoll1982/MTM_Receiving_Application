-- =====================================================================
-- 07 - Settings: the heat/lot preset fillers the Enter Heat & Lot page offers
-- =====================================================================
-- The Enter Heat & Lot page offers a list of preset heat/lot values ("Refer to
-- Vendor Tag", "N/A", "Old Coil", ...) and lets an operator add a new name from
-- the page. Those names are one site-wide value, not a per-user one, so they live
-- in settings_universal under:
--
--     category     Receiving
--     setting_key  Receiving.UiText.HeatLot.PresetFillers
--     data_type    Json      (a JSON array of names)
--     scope        system
--
-- This seed writes the names that used to be hard-wired in the application. A
-- list a site has already added names to is never overwritten: only a missing or
-- blank setting_value is filled in, and default_value always follows the app's
-- own default so a reset lands on the five original names.
--
-- Idempotent: safe to run any number of times.
-- =====================================================================

INSERT INTO settings_universal (
    category,
    setting_key,
    setting_name,
    description,
    setting_value,
    default_value,
    data_type,
    scope,
    permission_level,
    is_locked,
    is_sensitive,
    validation_rules,
    ui_control_type,
    ui_order,
    updated_by
)
VALUES (
    'Receiving',
    'Receiving.UiText.HeatLot.PresetFillers',
    'Heat/Lot - Preset Fillers',
    'The preset heat/lot values the Enter Heat & Lot page offers. An operator can add a name from the page, and every name in this list is then offered at every terminal.',
    '["Refer to Vendor Tag","N/A","Old Coil","Old Flatstock","Old Product"]',
    '["Refer to Vendor Tag","N/A","Old Coil","Old Flatstock","Old Product"]',
    'Json',
    'system',
    'user',
    FALSE,
    FALSE,
    '{"note": "JSON string array of preset heat/lot fillers"}',
    'textbox',
    0,
    'seed'
)
ON DUPLICATE KEY UPDATE
    default_value = VALUES(default_value),
    -- Read before setting_value is assigned: MySQL applies these left to right.
    updated_by = IF(
        setting_value IS NULL OR TRIM(setting_value) = '',
        VALUES(updated_by),
        updated_by
    ),
    setting_value = IF(
        setting_value IS NULL OR TRIM(setting_value) = '',
        VALUES(setting_value),
        setting_value
    ),
    updated_at = NOW();
