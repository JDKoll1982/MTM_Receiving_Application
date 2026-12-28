INSERT INTO software_version (
    id,
    required_version,
    updated_by
) VALUES (
    1,
    '8.1.1',
    'seed'
)
ON DUPLICATE KEY UPDATE
    required_version = VALUES(required_version),
    updated_by = VALUES(updated_by),
    updated_at = NOW();
