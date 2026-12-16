-- =============================================
-- Seed: Dunnage Note Aliases
-- Created  : 2026-12-16
-- Source   : derived from the decoded binary notes of the 100 most recently released Infor Visual work orders
--            (WO-076580 .. WO-076680, read 2026-12-16): the phrases the notes use for a dunnage part that the
--            part's own names do not cover.
-- =============================================
-- Re-runnable: every row resolves its dunnage part by its part_id and is guarded by NOT EXISTS, so a second
-- run inserts nothing and touches no timestamp.
--
-- Derived aliases (part -> phrase the notes use):
--   Short Gaylords                 <- "HALF gaylord"         ("Pack 250 pcs per HALF GAYLORD")
--   15 x 12 x 7 - Grey Totes       <- "15x12x7 tote"         ("Use 15x12x7 Tote - provided by Customer")
--   24 x 15 x 7 - Grey Totes       <- "24x15x7 tote"         ("Use 24x15x7 Customer Supplied Tote")
--   24 x 15 x 7 - Grey Totes       <- "customer supply tote" ("Use customer supply tote size: 24x15x7")
--   12 x 12 x 6 (DW)               <- "12x12x6 double wall" ("Use 12x12x6 Double Wall box")
--   Generac Wire Basket            <- "Generac Crate"        ("Pack 250 pcs per regular Generac Crates")
--   VBG00006                       <- "VB00006"              ("A BLUE VCI polybag P/N: VB00006 is required")
--   42 x 28 x 7.5 Divider          <- "Cardboard Divider"   ("CARDBOARD DIVIDERS WHERE NEEDED")
--   1 1/4 Inch Steel Banding       <- "Steel Band"           ("Gaylord must be band with one STEEL band")
--   3/4 Inch Steel Banding         <- "Steel Band"           (same line)
--   Nylon Banding                  <- "Nylon Band"           ("Skid MUST be banded (Nylon Band)")
-- =============================================

INSERT INTO dunnage_part_aliases (dunnage_part_id, alias, created_by, created_date)
SELECT dp.id, a.alias, 'seed', NOW()
FROM (
    SELECT 'Short Gaylords' AS part_id, 'HALF gaylord' AS alias
    UNION ALL SELECT '15 x 12 x 7 - Grey Totes', '15x12x7 tote'
    UNION ALL SELECT '24 x 15 x 7 - Grey Totes', '24x15x7 tote'
    UNION ALL SELECT '24 x 15 x 7 - Grey Totes', 'customer supply tote'
    UNION ALL SELECT '12 x 12 x 6 (DW)', '12x12x6 double wall'
    UNION ALL SELECT 'Generac Wire Basket', 'Generac Crate'
    UNION ALL SELECT 'VBG00006', 'VB00006'
    UNION ALL SELECT '42 x 28 x 7.5 Divider', 'Cardboard Divider'
    UNION ALL SELECT '1 1/4 Inch Steel Banding', 'Steel Band'
    UNION ALL SELECT '3/4 Inch Steel Banding', 'Steel Band'
    UNION ALL SELECT 'Nylon Banding', 'Nylon Band'
) AS a
INNER JOIN dunnage_parts AS dp
    ON dp.part_id = a.part_id
WHERE NOT EXISTS (
    SELECT 1
    FROM dunnage_part_aliases AS existing
    WHERE existing.dunnage_part_id = dp.id
      AND existing.alias = a.alias
);
