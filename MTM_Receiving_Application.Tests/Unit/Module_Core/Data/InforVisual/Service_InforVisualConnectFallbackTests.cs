using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Data.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Services.Database;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

public sealed class Service_InforVisualConnectFallbackTests
{
    [Fact]
    public async Task GetPOWithPartsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetPOWithPartsAsync("068202");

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
        var service = CreateService(mirror);

        await service.GetPOUniquePartsWithOnHandAsync("068202");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_unique_parts_on_hand",
            "p_po_number"
        );
    }
    [Fact]
    public async Task GetPartByIDAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetPartByIDAsync("MMC0000850");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_part_by_number",
            "p_part_number"
        );
    }
    [Fact]
    public async Task GetRemainingQuantityAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetRemainingQuantityAsync("068202", "MMC0000850");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_with_parts",
            "p_po_number"
        );
    }
    [Fact]
    public async Task GetReceivingLocationEvidenceAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetReceivingLocationEvidenceAsync("068202", "MMC0000850", null, DateTime.Today);

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_location_evidence",
            "p_po_number", "p_part_id"
        );
    }
    [Fact]
    public async Task GetOutsideServiceHistoryByPartAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetOutsideServiceHistoryByPartAsync("MMC0000850");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_outside_service_by_part",
            "p_part_number"
        );
    }
    [Fact]
    public async Task GetOutsideServiceHistoryByVendorAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetOutsideServiceHistoryByVendorAsync("V00001");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_outside_service_by_vendor",
            "p_vendor_i_d"
        );
    }
    [Fact]
    public async Task FuzzySearchPartsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.FuzzySearchPartsAsync("MMC");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_part_id_search",
            "p_term"
        );
    }
    [Fact]
    public async Task GetPurchaseOrdersByPartAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetPurchaseOrdersByPartAsync("MMC0000850");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_purchase_orders_by_part",
            "p_part_id"
        );
    }
    [Fact]
    public async Task SearchPurchaseOrderLineSpecsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.SearchPurchaseOrderLineSpecsAsync("bearing");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_line_spec_matches",
            "p_search_term"
        );
    }
    [Fact]
    public async Task FuzzySearchVendorsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.FuzzySearchVendorsAsync("Stern");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_vendor_search",
            "p_term"
        );
    }
    [Fact]
    public async Task FuzzySearchCustomersAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.FuzzySearchCustomersAsync("Volvo");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_customer_search",
            "p_term"
        );
    }
    [Fact]
    public async Task GetPartsByVendorAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetPartsByVendorAsync("V00001");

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
        var service = CreateService(mirror);

        await service.GetOutsideServiceHistoryByVendorAndPartAsync("V00001", "MMC0000850");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_outside_service_by_vendor_part",
            "p_vendor_i_d", "p_part_number"
        );
    }
    [Fact]
    public async Task FuzzySearchLocationsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.FuzzySearchLocationsAsync("RECV", "002");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_location_search",
            "p_term"
        );
    }
    [Fact]
    public async Task GetLocationsInRangeAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetLocationsInRangeAsync("A-RECV-01", "Z-RECV-99", "002");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_locations_in_range",
            "p_location_id_start"
        );
    }
    [Fact]
    public async Task PartExistsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.PartExistsAsync("MMC0000850");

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
        var service = CreateService(mirror);

        await service.LocationExistsAsync("A-RECV-01", "002");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_location_exists",
            "p_location_id"
        );
    }
    [Fact]
    public async Task GetPartDieAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetPartDieAsync("MMC0000850");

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
        var service = CreateService(mirror);

        await service.GetDiesInLocationRangeAsync("R-A0-01", "R-A0-99", "002");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_dies_in_location_range",
            "p_start_location"
        );
    }
    [Fact]
    public async Task GetMaterialAvailabilityCurrentStockAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetMaterialAvailabilityCurrentStockAsync(null, "MMC0000850", "002");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_material_current_stock",
            "p_part_id"
        );
    }
    [Fact]
    public async Task GetMaterialAvailabilityIncomingSupplyAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetMaterialAvailabilityIncomingSupplyAsync(null, "MMC0000850", "002");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_material_incoming_supply",
            "p_part_id"
        );
    }
    [Fact]
    public async Task GetMaterialAvailabilityAssociatedPartRunsAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "MMC0000850", "002");

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_material_associated_part_runs",
            "p_part_id"
        );
    }
    [Fact]
    public async Task GetDeliveryScheduleLinesAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetDeliveryScheduleLinesAsync(new Model_InforVisualDeliveryScheduleFilter { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31) });

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_delivery_schedule_lines",
            "p_max_results"
        );
    }
    [Fact]
    public async Task GetReceivingAnalyticsHistoryAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetReceivingAnalyticsHistoryAsync(new Model_InforVisualReceivingAnalyticsFilter { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31) });

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_analytics_history",
            "p_max_results"
        );
    }
    [Fact]
    public async Task GetReceivingAnalyticsForecastAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetReceivingAnalyticsForecastAsync(new Model_InforVisualReceivingAnalyticsFilter { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31) });

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_analytics_forecast",
            "p_max_results"
        );
    }
    [Fact]
    public async Task GetReceivingAnalyticsCoverageByPartAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetReceivingAnalyticsCoverageByPartAsync(new Model_InforVisualReceivingAnalyticsFilter { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 1, 31) });

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_analytics_coverage",
            "p_max_results"
        );
    }
    [Fact]
    public async Task GetRecentReceiversAsync_ShouldReadMirrorShape_WhenInforVisualIsUnavailable()
    {
        var mirror = new RecordingMirrorReader();
        var service = CreateService(mirror);

        await service.GetRecentReceiversAsync(25);

        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_recent_receivers",
            "p_max_rows"
        );
    }
    private static Service_InforVisualConnect CreateService(RecordingMirrorReader mirror)
    {
        var gateway = InforVisualFallbackTestSupport.CreateCachedGateway(mirror);
        var appSettings = new Mock<IService_AppSettings>();
        appSettings.Setup(settings => settings.GetUseInforVisualMockData()).Returns(false);

        var dao = new Dao_InforVisualConnection(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: gateway
        );
        var receiverDao = new Dao_InforVisualReceiver(
            InforVisualFallbackTestSupport.ReadOnlyConnectionString,
            queries: gateway
        );

        return new Service_InforVisualConnect(
            dao,
            appSettings.Object,
            logger: null,
            mockDataCatalog: new Mock<IService_InforVisualMockDataCatalog>().Object,
            receiverDao: receiverDao
        );
    }
}
