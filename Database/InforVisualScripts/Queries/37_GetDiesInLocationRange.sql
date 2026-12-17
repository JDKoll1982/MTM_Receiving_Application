-- 37_GetDiesInLocationRange.sql
-- Lists every printable part/die pair whose die location falls inside a start-to-stop location range.
-- READ-ONLY query against Infor Visual (MTMFG) - no writes.
--
-- Mapping in MTMFG:
--   PART.USER_1 on the manufactured part holds its die part ID (for example FGT0475-01).
--   The die is itself a PART row with TOOL_OR_FIXTURE = 'Y'.
--   PART.USER_2 on the die row holds the die's warehouse location, which must be a real LOCATION row
--   in warehouse 002. FGT0001-01 is the "Die still needs location" placeholder and is excluded.
--
-- Parameters:
--   @StartLocation nvarchar  Inclusive lower bound die location, e.g. 'R-A0-01'
--   @EndLocation   nvarchar  Inclusive upper bound die location, e.g. 'R-A0-99'
--   @WarehouseCode nvarchar  Warehouse to restrict locations to, e.g. '002'
--   @MaxResults    int       Row cap so an accidentally wide range cannot flood the UI

DECLARE @StartLocation nvarchar(30) = N'R-A0-01';
DECLARE @EndLocation   nvarchar(30) = N'R-A0-99';
DECLARE @WarehouseCode nvarchar(10) = N'002';
DECLARE @MaxResults    int          = 1000;

SELECT TOP (@MaxResults)
    p.ID AS PartNumber,
    d.ID AS DieNumber,
    l.ID AS DieLocation,
    COALESCE(d.DESCRIPTION, '') AS DieDescription
FROM dbo.PART d
INNER JOIN dbo.PART p
    ON LTRIM(RTRIM(ISNULL(p.USER_1, ''))) = d.ID
INNER JOIN dbo.LOCATION l
    ON l.ID = LTRIM(RTRIM(ISNULL(d.USER_2, '')))
    AND l.WAREHOUSE_ID = @WarehouseCode
WHERE d.TOOL_OR_FIXTURE = 'Y'
  AND d.ID LIKE 'FGT%'
  AND d.ID <> 'FGT0001-01'
  AND UPPER(LTRIM(RTRIM(d.USER_2))) BETWEEN UPPER(@StartLocation) AND UPPER(@EndLocation)
ORDER BY
    UPPER(l.ID),
    d.ID,
    p.ID;
