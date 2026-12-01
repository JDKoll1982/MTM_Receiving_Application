using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Helpers.Database;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Helpers.Database;

public sealed class Helper_SqlQueryLoaderTests
{
    [Fact]
    public void ExtractQueryFromFile__ShouldKeepCte_WhenQueryStartsWithSemicolonWith()
    {
        var sql = """
            -- sample query
            DECLARE @WarehouseCode nvarchar(15) = '002';
            DECLARE @LocationId nvarchar(30) = 'RECV';

            ;WITH NormalizedParameters AS (
                SELECT @WarehouseCode AS WarehouseCode
            )
            SELECT WarehouseCode
            FROM NormalizedParameters;
            """;

        var extracted = Helper_SqlQueryLoader.ExtractQueryFromFile(sql);

        extracted.Should().StartWith(";WITH");
        extracted.Should().Contain("SELECT WarehouseCode");
        extracted.Should().NotContain("DECLARE @WarehouseCode");
    }

    [Fact]
    public void LoadAndPrepareQuery__ShouldKeep_InputPartNumberInAssociatedPartRunsProjection()
    {
        var query = Helper_SqlQueryLoader.LoadAndPrepareQuery(
            "20_GetMaterialAvailabilityAssociatedPartRuns.sql"
        );

        var projectionStart = query.IndexOf(
            "SELECT TOP (@MaxResults)",
            StringComparison.OrdinalIgnoreCase
        );
        projectionStart.Should().BeGreaterThanOrEqualTo(0);

        var projection = query[projectionStart..];
        var fromIndex = projection.IndexOf(
            "FROM RankedRequirements",
            StringComparison.OrdinalIgnoreCase
        );

        fromIndex.Should().BeGreaterThan(0);
        projection[..fromIndex].Should().Contain("InputPartNumber");
    }

    [Fact]
    public void LoadAndPrepareQuery__ShouldDetectBlanketOrders_ByPurchaseOrderSuffix()
    {
        var query = Helper_SqlQueryLoader.LoadAndPrepareQuery(
            "19_GetMaterialAvailabilityIncomingSupply.sql"
        );

        query.Should().Contain("RIGHT(RTRIM(po.ID), 1) = 'B'");
    }

    [Fact]
    public void LoadAndPrepareQuery__ShouldNotFilterAssociatedPartRuns_ByWarehouse()
    {
        var query = Helper_SqlQueryLoader.LoadAndPrepareQuery(
            "20_GetMaterialAvailabilityAssociatedPartRuns.sql"
        );

        query.Should().NotContain("r.WAREHOUSE_ID = np.WarehouseCode");
        query.Should().NotContain("wo.WAREHOUSE_ID = np.WarehouseCode");
    }

    [Fact]
    public void LoadAndPrepareQuery__ShouldNotFilter_IncomingSupplyByWarehouse()
    {
        // Warehouse 002 is the only warehouse, the board is warehouse-scoped by configuration, and
        // 899 of 969 open PO lines carry no warehouse at either level. Filtering on it hid 93% of
        // inbound material, so the incoming query must not filter by warehouse.
        var query = Helper_SqlQueryLoader.LoadAndPrepareQuery(
            "19_GetMaterialAvailabilityIncomingSupply.sql"
        );

        query.Should().NotContain("pol.WAREHOUSE_ID = np.WarehouseCode");
        query.Should().NotContain("po.WAREHOUSE_ID = np.WarehouseCode");
    }

    [Fact]
    public void LoadAndPrepareQuery__ShouldTrimWarehouse_WhenReadingStock()
    {
        // A handful of stock rows store the warehouse as ' 002'; the stock query must normalize
        // the value so those rows are not silently dropped.
        var query = Helper_SqlQueryLoader.LoadAndPrepareQuery(
            "18_GetMaterialAvailabilityCurrentStock.sql"
        );

        query.Should().Contain("UPPER(LTRIM(RTRIM(cpl.WAREHOUSE_ID))) = np.WarehouseCode");
    }

    [Fact]
    public void LoadAndPrepareQuery__ShouldResolveLocations_InRangeQuery()
    {
        // Guards the embedded-resource name and the shape the range service depends on:
        // an inclusive BETWEEN on the location ID with a TOP row cap.
        var query = Helper_SqlQueryLoader.LoadAndPrepareQuery("34_GetLocationsInRange.sql");

        query.Should().StartWith("SELECT TOP (@MaxResults)");
        query.Should().Contain("l.ID BETWEEN @LocationIdStart AND @LocationIdEnd");
        query.Should().Contain("l.WAREHOUSE_ID = @WarehouseCode");
        query.Should().NotContain("DECLARE");
    }
}
