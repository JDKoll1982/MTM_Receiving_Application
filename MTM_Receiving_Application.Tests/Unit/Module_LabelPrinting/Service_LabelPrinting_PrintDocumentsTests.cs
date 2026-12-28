using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Contracts.Lookup;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Lookup;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

/// <summary>
/// Every document modal reaches the application's one print preview with the normal print paper type and
/// the main window as owner, so a document shown is the document printed (FR-012, SC-003).
/// </summary>
public sealed class Service_LabelPrinting_PrintDocumentsTests
{
    private static readonly IntPtr s_ownerHandle = new(0x4321);

    [Fact]
    public async Task PreviewEndOfDayReportAsync_ShouldOpenSharedPreviewWithNormalPaperAndOwner_WhenReceivingHasRows()
    {
        var harness = new DocumentServiceHarness();
        harness
            .Reporting.Setup(service =>
                service.GetReceivingHistoryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_ReportRow> { new() { PartNumber = "TEST-PART" } }
                )
            );

        var result = await harness.Service.PreviewEndOfDayReportAsync(
            new Model_PrintLabels_EndOfDayReportInput(
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
                IncludeReceiving: true,
                IncludeDunnage: false,
                IncludeVolvo: false
            ),
            s_ownerHandle
        );

        harness.AssertSharedPreviewOpened(result);
    }

    [Fact]
    public async Task PreviewDeliveryScheduleAsync_ShouldOpenSharedPreviewWithNormalPaperAndOwner_WhenSearchHasRows()
    {
        var harness = new DocumentServiceHarness();
        harness
            .DeliverySchedule.Setup(service =>
                service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_Tool_DeliveryScheduleLine>
                    {
                        new() { PoNumber = "TEST-PO", PartNumber = "TEST-PART" },
                    }
                )
            );

        var result = await harness.Service.PreviewDeliveryScheduleAsync(
            new Model_PrintLabels_DeliveryScheduleInput(
                FromDate: null,
                ToDate: null,
                PartSearch: string.Empty,
                PoSearch: string.Empty,
                SupplierSearch: string.Empty,
                CarrierSearch: string.Empty,
                QuickSearch: string.Empty,
                SearchAll: false,
                ScopeParts: true,
                ScopeCoils: true,
                ScopeFlat: true,
                ScopeOutside: true,
                ScopeUninventoried: true,
                ShowNearFilled: false,
                NearFillPctText: string.Empty,
                ShowOpen: true,
                ShowClosed: true,
                ShowOnTime: true,
                ShowLate: true
            ),
            s_ownerHandle
        );

        harness.AssertSharedPreviewOpened(result);
    }

    [Fact]
    public async Task PreviewReceivingAnalyticsAsync_ShouldOpenSharedPreviewWithNormalPaperAndOwner_WhenHistoryHasPoints()
    {
        var harness = new DocumentServiceHarness();
        harness
            .ReceivingAnalytics.Setup(service =>
                service.GetAnalyticsAsync(It.IsAny<Model_InforVisualReceivingAnalyticsFilter>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_Tool_ReceivingAnalytics
                    {
                        History =
                        [
                            new Model_Tool_ReceivingAnalyticsPoint
                            {
                                Date = new DateTime(2026, 1, 1),
                                Category = "Parts",
                                LineCount = 2,
                            },
                        ],
                    }
                )
            );
        harness
            .ReceivingAnalytics.Setup(service =>
                service.ComputeStatsAsync(It.IsAny<IReadOnlyList<Model_Tool_ReceivingAnalyticsPoint>>())
            )
            .ReturnsAsync(
                new Model_Tool_ReceivingAnalyticsStats
                {
                    TotalLines = 2,
                    AvgPerDay = 2,
                    PeakDay = 2,
                }
            );

        var result = await harness.Service.PreviewReceivingAnalyticsAsync(
            new Model_PrintLabels_ReceivingAnalyticsInput(
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
                IsIncoming: false,
                Period: "Day",
                ScopeParts: true,
                ScopeCoils: false,
                ScopeFlat: false,
                ScopeOutside: false,
                ScopeUninventoried: false
            ),
            s_ownerHandle
        );

        harness.AssertSharedPreviewOpened(result);
    }

    [Fact]
    public async Task PreviewPartDossierAsync_ShouldPrintHtmlReport_WhenBoardHasCards()
    {
        var harness = new DocumentServiceHarness();
        harness
            .MaterialAvailability.Setup(service =>
                service.GetBoardByLocationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_Tool_MaterialAvailabilityCard>
                    {
                        new() { PartId = "TEST-PART" },
                    }
                )
            );

        var result = await harness.Service.PreviewPartDossierAsync(
            new Model_PrintLabels_PartDossierInput(
                Enum_PrintLabels_PartDossierSearchMode.Location,
                SearchTerm: "TEST-LOC",
                RangeStart: string.Empty,
                RangeStop: string.Empty,
                HighlightOption: "30"
            ),
            s_ownerHandle
        );

        harness.AssertHtmlPrinted(
            result,
            "Stock & Supply Report",
            "TEST-PART",
            "<h1>Stock & Supply Report</h1>"
        );
    }

    [Fact]
    public async Task PreviewTransactionSheetAsync_ShouldPrintHtmlSheet_WhenRangeHasCards()
    {
        var harness = new DocumentServiceHarness();
        harness
            .LocationRange.Setup(service =>
                service.ResolveRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_SharedLocationRangeResult
                    {
                        StartLocation = "TEST-A",
                        StopLocation = "TEST-B",
                        Locations = ["TEST-A"],
                    }
                )
            );
        harness
            .MaterialAvailability.Setup(service =>
                service.GetBoardByLocationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_Tool_MaterialAvailabilityCard>
                    {
                        new() { PartId = "TEST-PART" },
                    }
                )
            );
        harness
            .MaterialAvailability.Setup(service =>
                service.BuildTransactionSheetHtmlAsync(
                    It.IsAny<IReadOnlyList<Model_Tool_MaterialAvailabilityCard>>(),
                    It.IsAny<string>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    "<html><body>TEST-TRANSACTION-SHEET</body></html>"
                )
            );

        var result = await harness.Service.PreviewTransactionSheetAsync(
            new Model_PrintLabels_TransactionSheetInput(
                RangeStart: "TEST-A",
                RangeStop: "TEST-B",
                ReceiptStart: null,
                ReceiptEnd: null
            ),
            s_ownerHandle
        );

        harness.AssertHtmlPrinted(
            result,
            "Material Availability Transaction Sheet",
            "TEST-TRANSACTION-SHEET"
        );
        harness
            .MaterialAvailability.Verify(
                service =>
                    service.BuildTransactionSheetHtmlAsync(
                        It.IsAny<IReadOnlyList<Model_Tool_MaterialAvailabilityCard>>(),
                        "TEST-A to TEST-B",
                        null,
                        null
                    ),
                Times.Once
            );
    }

    [Fact]
    public async Task PreviewHeatLotReportAsync_ShouldPrintHtmlReport_WhenLedgerHasRows()
    {
        var harness = new DocumentServiceHarness();
        harness
            .LotMarking.Setup(service =>
                service.GetLedgerAsync(
                    It.IsAny<string?>(),
                    It.IsAny<string?>(),
                    It.IsAny<Model_Tool_LotMarkingFilter?>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_Tool_LotMarking>
                    {
                        new() { HeatNumber = "TEST-HEAT", ShapeCode = "TEST-SHAPE" },
                    }
                )
            );

        var result = await harness.Service.PreviewHeatLotReportAsync(
            new Model_PrintLabels_HeatLotInput(
                SearchText: string.Empty,
                PartId: null,
                FromDate: null,
                ToDate: null
            ),
            s_ownerHandle
        );

        harness.AssertHtmlPrinted(
            result,
            "Heat / Lot Markings",
            "TEST-HEAT",
            "<h1>Heat / Lot Markings</h1>"
        );
    }

    [Fact]
    public async Task PreviewNonInventoriedBookAsync_ShouldOpenSharedPreviewWithNormalPaperAndOwner_WhenBookBuilds()
    {
        var harness = new DocumentServiceHarness();
        harness
            .DunnageBook.Setup(service => service.LoadDunnageGroupsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_Tool_DunnageBook_TypeGroup>())
            );
        harness
            .DunnageBook.Setup(service =>
                service.BuildBookAsync(
                    It.IsAny<IReadOnlyList<Model_Tool_DunnageBook_TypeGroup>>(),
                    It.IsAny<Model_Tool_DunnageBook_Config>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_PrintDocument(
                        Enum_PrintDocumentKind.Table,
                        "TEST-BOOK",
                        PrintTypeCatalog.NormalPrintPaperKey,
                        Blocks: (Model_PrintBlock[])[]
                    )
                )
            );

        var result = await harness.Service.PreviewNonInventoriedBookAsync(
            new Model_PrintLabels_BookInput(
                CoverTitle: "TEST-COVER",
                IncludeCoverPage: true,
                IncludeTableOfContents: false,
                TypeFilter: string.Empty,
                SearchText: string.Empty,
                SelectedPartIds: (string[])["TEST-PART"]
            ),
            s_ownerHandle
        );

        harness.AssertSharedPreviewOpened(result);
    }

    private sealed class DocumentServiceHarness
    {
        public DocumentServiceHarness()
        {
            Launcher
                .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
                .Callback<Model_PrintPreviewRequest>(Requests.Add)
                .ReturnsAsync(
                    (Model_PrintPreviewRequest request) =>
                        new Model_PrintJobResult
                        {
                            Outcome = Enum_PrintJobOutcome.Sent,
                            PrintTypeKey = request.PrintTypeKey,
                        }
                );
            HtmlPrinter
                .Setup(service =>
                    service.PrintAsync(
                        It.IsAny<string>(),
                        It.IsAny<string>(),
                        It.IsAny<string>(),
                        It.IsAny<CancellationToken>()
                    )
                )
                .Callback<string, string, string, CancellationToken>(
                    (html, title, printTypeKey, _) =>
                        HtmlRequests.Add((html, title, printTypeKey))
                )
                .ReturnsAsync(
                    new Model_PrintJobResult
                    {
                        Outcome = Enum_PrintJobOutcome.Sent,
                        PrintTypeKey = PrintTypeCatalog.NormalPrintPaperKey,
                    }
                );

            ReportingSettings
                .Setup(settings => settings.GetPreviewSettingsAsync(It.IsAny<int?>()))
                .ReturnsAsync(new Model_ReportingPreviewSettings());
            ReceivingSettings
                .Setup(settings => settings.GetBoolAsync(It.IsAny<string>(), It.IsAny<int?>()))
                .ReturnsAsync(false);
            ReceivingSettings
                .Setup(settings => settings.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
                .ReturnsAsync("[]");
            ShipRecToolsSettings
                .Setup(settings => settings.GetLotMarkingListFilterAsync())
                .ReturnsAsync(Model_Tool_LotMarkingFilter.Default);
            ShipRecToolsSettings
                .Setup(settings => settings.GetLotMarkingListVisibleColumnKeysAsync())
                .ReturnsAsync(
                    new HashSet<string>(
                        Model_Tool_LotMarkingColumnCatalog.DefaultVisibleKeys,
                        StringComparer.OrdinalIgnoreCase
                    )
                );

            Service = new Service_LabelPrinting_PrintDocuments(
                Launcher.Object,
                HtmlPrinter.Object,
                Reporting.Object,
                ReportingSettings.Object,
                DeliverySchedule.Object,
                ReceivingAnalytics.Object,
                MaterialAvailability.Object,
                LocationRange.Object,
                LotMarking.Object,
                ShipRecToolsSettings.Object,
                DunnageBook.Object,
                ReceivingSettings.Object,
                searchTokenService: null,
                new Mock<IService_LoggingUtility>().Object
            );
        }

        public Mock<IService_SharedPrintPreviewLauncher> Launcher { get; } = new();

        public Mock<IService_SharedHtmlPrinter> HtmlPrinter { get; } = new();

        public Mock<IService_Reporting> Reporting { get; } = new();

        public Mock<IService_ReportingSettings> ReportingSettings { get; } = new();

        public Mock<IService_Tool_DeliverySchedule> DeliverySchedule { get; } = new();

        public Mock<IService_Tool_ReceivingAnalytics> ReceivingAnalytics { get; } = new();

        public Mock<IService_Tool_MaterialAvailabilityBoard> MaterialAvailability { get; } = new();

        public Mock<IService_SharedLocationRange> LocationRange { get; } = new();

        public Mock<IService_Tool_LotMarking> LotMarking { get; } = new();

        public Mock<IService_ShipRecToolsSettings> ShipRecToolsSettings { get; } = new();

        public Mock<IService_Tool_DunnageBook> DunnageBook { get; } = new();

        public Mock<IService_ReceivingSettings> ReceivingSettings { get; } = new();

        public List<Model_PrintPreviewRequest> Requests { get; } = [];

        public List<(string Html, string Title, string PrintTypeKey)> HtmlRequests { get; } = [];

        public Service_LabelPrinting_PrintDocuments Service { get; }

        public void AssertSharedPreviewOpened(Model_PrintJobResult result)
        {
            Requests.Should().ContainSingle("every document opens the one shared preview");
            var request = Requests[0];
            request.PrintTypeKey.Should().Be(PrintTypeCatalog.NormalPrintPaperKey);
            request.OwnerWindowHandle.Should().Be(s_ownerHandle);
            request.Document.Title.Should().NotBeNullOrWhiteSpace();
            result.Outcome.Should().Be(Enum_PrintJobOutcome.Sent);
        }

        public void AssertHtmlPrinted(
            Model_PrintJobResult result,
            string expectedTitle,
            params string[] expectedHtmlFragments
        )
        {
            Requests.Should().BeEmpty("an HTML print does not open the in-app preview");
            HtmlRequests
                .Should()
                .ContainSingle("the report is handed to the browser as one HTML document");
            var (html, title, printTypeKey) = HtmlRequests[0];
            title.Should().Be(expectedTitle);
            printTypeKey.Should().Be(PrintTypeCatalog.NormalPrintPaperKey);
            foreach (var fragment in expectedHtmlFragments)
            {
                html.Should().Contain(fragment);
            }
            result.Outcome.Should().Be(Enum_PrintJobOutcome.Sent);
        }
    }
}

