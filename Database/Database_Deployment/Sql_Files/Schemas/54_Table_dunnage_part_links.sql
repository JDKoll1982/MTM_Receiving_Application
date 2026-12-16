-- ============================================================================
-- Table: dunnage_part_links
-- Description: One-way links between non-inventoried dunnage parts. When a
--   setup tech picks the source part, every part linked to it is added to the
--   job automatically as an included dunnage item. The link is one-way: a
--   part linked to the source does not bring the source back with it.
-- Notes:
--   * Both ends must be dunnage parts the receiving store marks as waitlist
--     items (dunnage_parts.waitlist_item = 1); the link manager only offers
--     those parts and the insert procedure refuses anything else.
--   * A part cannot be linked to itself.
--   * The same linked part is linked to a source at most once; the unique key
--     is the pair, not the linked part alone.
--   * Deleting a part removes the links that name it (ON DELETE CASCADE).
-- Feature: Dunnage Module / Waitlist Setup
-- MySQL Version: 5.7 compatible
-- ============================================================================

CREATE TABLE IF NOT EXISTS dunnage_part_links (
    id INT AUTO_INCREMENT PRIMARY KEY COMMENT 'Unique identifier for the link row',
    source_dunnage_part_id INT NOT NULL COMMENT 'FK to dunnage_parts.id: the part the setup tech picks',
    linked_dunnage_part_id INT NOT NULL COMMENT 'FK to dunnage_parts.id: the part added automatically with the source',
    created_by VARCHAR(50) NOT NULL COMMENT 'User who created this link',
    created_date DATETIME NOT NULL COMMENT 'Timestamp when the link was created',
    UNIQUE KEY UX_dunnage_part_links_pair (source_dunnage_part_id, linked_dunnage_part_id) COMMENT 'One link per source and linked part',
    CONSTRAINT FK_dunnage_part_links_source FOREIGN KEY (source_dunnage_part_id) REFERENCES dunnage_parts (id) ON DELETE CASCADE,
    CONSTRAINT FK_dunnage_part_links_linked FOREIGN KEY (linked_dunnage_part_id) REFERENCES dunnage_parts (id) ON DELETE CASCADE
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci COMMENT = 'One-way linked non-inventoried dunnage parts used by the waitlist Setup dunnage selection';
