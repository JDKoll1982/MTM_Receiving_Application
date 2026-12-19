using System;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Data.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Reconciliation.Data;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

public sealed class Dao_InforVisualConnectionFallbackTests
{
    [Fact]
    public async Task GetPOWithPartsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetPOWithPartsAsync("068202");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_with_parts",
            "p_po_number"
        );
    }
    [Fact]
    public async Task GetPOUniquePartsWithOnHandAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetPOUniquePartsWithOnHandAsync("068202");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_unique_parts_on_hand",
            "p_po_number"
        );
    }
    [Fact]
    public async Task ValidatePoNumberAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.ValidatePoNumberAsync("068202");

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().BeFalse();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_exists",
            "p_po_number"
        );
    }
    [Fact]
    public async Task GetReceivingLocationEvidenceAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetReceivingLocationEvidenceAsync("068202", "MMC0000850", "1", DateTime.Today);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_location_evidence",
            "p_po_number", "p_part_id", "p_po_line_number", "p_received_date"
        );
    }
    [Fact]
    public async Task GetPartByNumberAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetPartByNumberAsync("MMC0000850");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_part_by_number",
            "p_part_number"
        );
    }
    [Fact]
    public async Task SearchPartsByDescriptionAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.SearchPartsByDescriptionAsync("bracket", 25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_part_description_search",
            "p_search_term", "p_max_results"
        );
    }
    [Fact]
    public async Task GetOutsideServiceHistoryByPartAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetOutsideServiceHistoryByPartAsync("MMC0000850");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_outside_service_by_part",
            "p_part_number"
        );
    }
    [Fact]
    public async Task FuzzySearchPartsByIdAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.FuzzySearchPartsByIdAsync("MMC", 25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_part_id_search",
            "p_term", "p_max_results"
        );
    }
    [Fact]
    public async Task GetPurchaseOrdersByPartAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetPurchaseOrdersByPartAsync("MMC0000850", 25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_purchase_orders_by_part",
            "p_part_id", "p_max_results"
        );
    }
    [Fact]
    public async Task SearchPurchaseOrderLineSpecsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.SearchPurchaseOrderLineSpecsAsync("bearing", "%bearing%", "%bearing%", "bearing%", 25, "Weighted Ranking", "F,R");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_line_spec_matches",
            "p_search_term", "p_search_like", "p_normalized_wildcard", "p_first_token_like", "p_max_results", "p_search_mode", "p_po_status_code_filters"
        );
    }
    [Fact]
    public async Task FuzzySearchVendorsByNameAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.FuzzySearchVendorsByNameAsync("Stern", 25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_vendor_search",
            "p_term", "p_max_results"
        );
    }
    [Fact]
    public async Task FuzzySearchCustomersByIdOrNameAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.FuzzySearchCustomersByIdOrNameAsync("Volvo", 25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_customer_search",
            "p_term", "p_max_results"
        );
    }
    [Fact]
    public async Task GetOutsideServiceHistoryByVendorAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetOutsideServiceHistoryByVendorAsync("V00001");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_outside_service_by_vendor",
            "p_vendor_i_d"
        );
    }
    [Fact]
    public async Task GetPartsByVendorAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetPartsByVendorAsync("V00001");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_vendor_parts",
            "p_vendor_i_d"
        );
    }
    [Fact]
    public async Task GetOutsideServiceHistoryByVendorAndPartAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetOutsideServiceHistoryByVendorAndPartAsync("V00001", "MMC0000850");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_outside_service_by_vendor_part",
            "p_vendor_i_d", "p_part_number"
        );
    }
    [Fact]
    public async Task FuzzySearchLocationsByWarehouseAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.FuzzySearchLocationsByWarehouseAsync("RECV", "002", 25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_location_search",
            "p_term", "p_normalized_term", "p_warehouse_code", "p_max_results"
        );
    }
    [Fact]
    public async Task GetLocationsInRangeAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetLocationsInRangeAsync("A-RECV-01", "Z-RECV-99", "002", 25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_locations_in_range",
            "p_location_id_start", "p_location_id_end", "p_warehouse_code", "p_max_results"
        );
    }
    [Fact]
    public async Task GetPartDieAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetPartDieAsync("MMC0000850");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_part_die",
            "p_part_id"
        );
    }
    [Fact]
    public async Task GetDiesInLocationRangeAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetDiesInLocationRangeAsync("R-A0-01", "R-A0-99", "002", 25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_dies_in_location_range",
            "p_start_location", "p_end_location", "p_warehouse_code", "p_max_results"
        );
    }
    [Fact]
    public async Task GetMaterialAvailabilityCurrentStockAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetMaterialAvailabilityCurrentStockAsync(null, "MMC0000850", "002");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_material_current_stock",
            "p_warehouse_code", "p_location_id", "p_part_id"
        );
    }
    [Fact]
    public async Task GetMaterialAvailabilityIncomingSupplyAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetMaterialAvailabilityIncomingSupplyAsync(null, "MMC0000850", "002");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_material_incoming_supply",
            "p_warehouse_code", "p_location_id", "p_part_id"
        );
    }
    [Fact]
    public async Task GetMaterialAvailabilityAssociatedPartRunsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "MMC0000850", "002");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_material_associated_part_runs",
            "p_warehouse_code", "p_location_id", "p_part_id", "p_max_results"
        );
    }
    [Fact]
    public async Task PartExistsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.PartExistsAsync("MMC0000850");

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().BeFalse();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_part_exists",
            "p_part_id"
        );
    }
    [Fact]
    public async Task LocationExistsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.LocationExistsAsync("A-RECV-01", "002");

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().BeFalse();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_location_exists",
            "p_location_id", "p_warehouse_code"
        );
    }
    [Fact]
    public async Task GetDeliveryScheduleLinesAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetDeliveryScheduleLinesAsync(new Model_InforVisualDeliveryScheduleFilter { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31) });

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_delivery_schedule_lines",
            "p_from_date", "p_to_date", "p_max_results"
        );
    }
    [Fact]
    public async Task GetReceivingAnalyticsHistoryAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetReceivingAnalyticsHistoryAsync(new Model_InforVisualReceivingAnalyticsFilter { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31) });

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_analytics_history",
            "p_from_date", "p_to_date", "p_max_results"
        );
    }
    [Fact]
    public async Task GetReceivingAnalyticsForecastAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetReceivingAnalyticsForecastAsync(new Model_InforVisualReceivingAnalyticsFilter { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31) });

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_analytics_forecast",
            "p_from_date", "p_to_date", "p_max_results"
        );
    }
    [Fact]
    public async Task GetReceivingAnalyticsCoverageByPartAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetReceivingAnalyticsCoverageByPartAsync(new Model_InforVisualReceivingAnalyticsFilter { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31) });

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_analytics_coverage",
            "p_from_date", "p_to_date", "p_max_results"
        );
    }
}
public sealed class Dao_InforVisualReceiverFallbackTests
{
    [Fact]
    public async Task GetRecentReceiversAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualReceiver(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetRecentReceiversAsync(25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_recent_receivers",
            "p_max_rows"
        );
    }
}
public sealed class Dao_InforVisualPOFallbackTests
{
    [Fact]
    public async Task GetByPoNumberAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualPO(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetByPoNumberAsync("068202");

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_with_parts",
            "p_po_number"
        );
    }
    [Fact]
    public async Task ValidatePoNumberAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualPO(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.ValidatePoNumberAsync("068202");

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().BeFalse();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_exists",
            "p_po_number"
        );
    }
}
public sealed class Dao_InforVisualPartFallbackTests
{
    [Fact]
    public async Task GetByPartNumberAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualPart(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetByPartNumberAsync("MMC0000850");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("Part not found");
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_part_by_number",
            "p_part_number"
        );
    }
    [Fact]
    public async Task SearchPartsByDescriptionAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_InforVisualPart(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.SearchPartsByDescriptionAsync("bracket", 25);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_part_description_search",
            "p_search_term", "p_max_results"
        );
    }
}
public sealed class Dao_ReconciliationInforVisualFallbackTests
{
    [Fact]
    public async Task GetTransferMovementsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_ReconciliationInforVisual(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            logger: null,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetTransferMovementsAsync("MMC0000850", DateOnly.FromDateTime(DateTime.Today), 7);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "reconciliation_transfer_movements",
            "p_part_id", "p_received_date", "p_window_days"
        );
    }
    [Fact]
    public async Task GetReceivingReceiptsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_ReconciliationInforVisual(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            logger: null,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetReceivingReceiptsAsync("MMC0000850", DateOnly.FromDateTime(DateTime.Today), 7);

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "reconciliation_receiving_receipts",
            "p_part_id", "p_received_date", "p_window_days"
        );
    }
    [Fact]
    public async Task GetLocationBalancesAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var dao = new Dao_ReconciliationInforVisual(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            logger: null,
            queries: InforVisualFallbackTestSupport.CreateCachedGateway(mirror)
        );

        var result = await dao.GetLocationBalancesAsync("MMC0000850", DateOnly.FromDateTime(DateTime.Today.AddDays(-30)));

        result.IsSuccess.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "reconciliation_location_balances",
            "p_part_id", "p_after_date"
        );
    }
}
