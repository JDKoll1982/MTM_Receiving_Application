-- 36_GetPartDie.sql
-- Maps one part number to its associated die (FGT#) and the die's stored location in Infor Visual.
-- READ-ONLY query against Infor Visual (MTMFG) - no writes.
--
-- Mapping in MTMFG:
--   PART.USER_1 on the manufactured part holds its die part ID (for example FGT0475-01).
--   The die is itself a PART row with TOOL_OR_FIXTURE = 'Y'.
--   PART.USER_2 on the die row holds the die's warehouse location (for example R-A0-25).
--   FGT0001-01 is the "Die still needs location" placeholder die and is never printable.
--
-- Parameters:
--   @PartId nvarchar  Exact part ID to resolve, e.g. '00262100'

DECLARE @PartId nvarchar(30) = N'00262100';

SELECT
    p.ID AS PartNumber,
    LTRIM(RTRIM(ISNULL(p.USER_1, ''))) AS DieNumber,
    CASE WHEN d.ID IS NULL THEN 0 ELSE 1 END AS DieFound,
    LTRIM(RTRIM(ISNULL(d.USER_2, ''))) AS DieLocation,
    COALESCE(d.DESCRIPTION, '') AS DieDescription
FROM dbo.PART p
LEFT JOIN dbo.PART d
    ON LTRIM(RTRIM(ISNULL(p.USER_1, ''))) <> ''
    AND d.ID = LTRIM(RTRIM(p.USER_1))
    AND d.TOOL_OR_FIXTURE = 'Y'
WHERE p.ID = @PartId;
