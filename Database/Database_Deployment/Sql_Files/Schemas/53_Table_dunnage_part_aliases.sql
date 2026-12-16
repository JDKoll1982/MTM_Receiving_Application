-- ============================================================================
-- Table: dunnage_part_aliases
-- Description: Phrases a work order note may use for a dunnage part. The work
--   order notes scan matches these aliases (and the part's own names) against
--   the selected operation and work order binary notes.
-- Notes:
--   * One part can have many aliases.
--   * The same alias may point at more than one part (for example a generic
--     "gaylord" phrase), so the unique key is per part and alias, not global.
--   * Deleting a part deletes its aliases (ON DELETE CASCADE).
-- Feature: Dunnage Module / Waitlist Setup
-- MySQL Version: 5.7 compatible
-- ============================================================================

CREATE TABLE IF NOT EXISTS dunnage_part_aliases (
    id INT AUTO_INCREMENT PRIMARY KEY COMMENT 'Unique identifier for the alias row',
    dunnage_part_id INT NOT NULL COMMENT 'FK to dunnage_parts.id',
    alias VARCHAR(100) NOT NULL COMMENT 'Phrase a work order note may use for this part',
    created_by VARCHAR(50) NOT NULL COMMENT 'User who created this alias',
    created_date DATETIME NOT NULL COMMENT 'Timestamp when the alias was created',
    modified_by VARCHAR(50) NULL COMMENT 'User who last modified this alias',
    modified_date DATETIME NULL COMMENT 'Timestamp when the alias was last modified',
    UNIQUE KEY UX_dunnage_part_aliases_part_alias (dunnage_part_id, alias) COMMENT 'One alias per part, compared case-insensitively',
    CONSTRAINT FK_dunnage_part_aliases_part FOREIGN KEY (dunnage_part_id) REFERENCES dunnage_parts (id) ON DELETE CASCADE
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci COMMENT = 'Work-order note aliases for dunnage parts used by the waitlist Setup notes scan';
