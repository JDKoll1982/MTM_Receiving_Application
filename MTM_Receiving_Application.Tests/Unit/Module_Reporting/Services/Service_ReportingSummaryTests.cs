using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Data;
using MTM_Receiving_Application.Module_Reporting.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reporting.Services;

public sealed class Service_ReportingSummaryTests
{
    private const string TwoRuleSettingsJson =
        "[{\"Name\":\"Coil\",\"Prefix\":\"COIL\",\"MaxLength\":10,\"PadChar\":\"0\",\"IsEnabled\":true},"
        + "{\"Name\":\"Flat Stock\",\"Prefix\":\"FLAT\",\"MaxLength\":10,\"PadChar\":\"0\",\"IsEnabled\":true}]";

    [Fact]
    public async Task BuildSummaryTablesAsync_ReceivingWeights_ReturnsCategoryKpiCardsAndGrandTotal()
    {
        var service = CreateService(TwoRuleSettingsJson);
        var section = new Model_ReportSection
        {
            ModuleName = "Receiving",
            Title = "Receiving Activity for 12/3/2026",
            Rows = new ObservableCollection<Model_ReportRow>
            {
                CreateRow("Receiving", "COIL1001", quantity: 4m, weightLbs: 110076m),
                CreateRow("Receiving", "FLAT2001", quantity: 2m, weightLbs: 6300m),
                CreateRow("Receiving", "MISC3001", quantity: 1m, weightLbs: 33405m),
            },
        };

        var result = await service.BuildSummaryTablesAsync([section]);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var summaryTable = result.Data!.Single();

        summaryTable.Cards.Should().HaveCount(4);
        summaryTable.Cards[0].Label.Should().Be("Coil");
        summaryTable.Cards[0].Value.Should().Be("110,076 lbs");
        summaryTable.Cards[1].Label.Should().Be("Flat Stock");
        summaryTable.Cards[1].Value.Should().Be("6,300 lbs");
        summaryTable.Cards[2].Label.Should().Be("Other");
        summaryTable.Cards[2].Value.Should().Be("33,405 lbs");
        summaryTable.Cards[3].Label.Should().Be("Grand Total");
        summaryTable.Cards[3].Value.Should().Be("149,781 lbs");
        summaryTable.Cards[3].IsGrandTotal.Should().BeTrue();
    }

    [Fact]
    public async Task BuildSummaryTablesAsync_DunnageRows_SetsUnitsAndSkidsTotals()
    {        var service = CreateService(null);
        var section = new Model_ReportSection
        {
            ModuleName = "Dunnage",
            Title = "Dunnage Activity for 12/3/2026",
            Rows = new ObservableCollection<Model_ReportRow>
            {
                CreateRow("Dunnage", "PART-A", quantity: 100m, weightLbs: null, dunnageType: "Bulk"),
                CreateRow("Dunnage", "PART-B", quantity: 50m, weightLbs: null, dunnageType: "Bulk"),
            },
        };

        var result = await service.BuildSummaryTablesAsync([section]);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        result.Data!.Single().TotalsText.Should().Be("150 units / 2 skids");
    }

    [Fact]
    public async Task BuildSummaryTablesAsync_ReceivingMixedWeights_FallsBackToQuantityCards()
    {
        var service = CreateService(TwoRuleSettingsJson);
        var section = new Model_ReportSection
        {
            ModuleName = "Receiving",
            Title = "Receiving Activity for 12/3/2026",
            Rows = new ObservableCollection<Model_ReportRow>
            {
                CreateRow("Receiving", "COIL1001", quantity: 4m, weightLbs: 110076m),
                CreateRow("Receiving", "FLAT2001", quantity: 2m, weightLbs: null),
                CreateRow("Receiving", "MISC3001", quantity: 3m, weightLbs: null),
            },
        };

        var result = await service.BuildSummaryTablesAsync([section]);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var cards = result.Data!.Single().Cards;

        cards[0].Label.Should().Be("Coil");
        cards[0].Value.Should().Be("4");
        cards[1].Label.Should().Be("Flat Stock");
        cards[1].Value.Should().Be("2");
        cards[2].Label.Should().Be("Other");
        cards[2].Value.Should().Be("3");
        cards[3].Value.Should().Be("9");
    }

    [Fact]
    public async Task BuildSummaryTablesAsync_DunnageRows_BuildsTypeQuantityRowsTableWithGrandTotal()
    {
        var service = CreateService(null);
        var section = new Model_ReportSection
        {
            ModuleName = "Dunnage",
            Title = "Dunnage Activity for 12/3/2026",
            Rows = new ObservableCollection<Model_ReportRow>
            {
                CreateRow("Dunnage", "PART-A", quantity: 100m, weightLbs: null, dunnageType: "Bulk"),
                CreateRow("Dunnage", "PART-B", quantity: 500m, weightLbs: null, dunnageType: "Bulk"),
                CreateRow("Dunnage", "PART-C", quantity: 60m, weightLbs: null, dunnageType: "Racks"),
            },
        };

        var result = await service.BuildSummaryTablesAsync([section]);

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var summaryTable = result.Data!.Single();

        summaryTable.Columns.Select(column => column.Header)
            .Should()
            .Equal("Type", "Quantity", "Rows");
        summaryTable.Rows.Should().HaveCount(3);
        summaryTable.Rows[0].Cells[0].Value.Should().Be("Bulk");
        summaryTable.Rows[0].Cells[1].Value.Should().Be("600");
        summaryTable.Rows[0].Cells[2].Value.Should().Be("2");
        summaryTable.Rows[1].Cells[0].Value.Should().Be("Racks");
        summaryTable.Rows[1].Cells[1].Value.Should().Be("60");
        summaryTable.Rows[2].IsGrandTotal.Should().BeTrue();
        summaryTable.Rows[2].Cells[0].Value.Should().Be("GRAND TOTAL");
        summaryTable.Rows[2].Cells[1].Value.Should().Be("660");
        summaryTable.Rows[2].Cells[2].Value.Should().Be("3");
        summaryTable.TotalsText.Should().Be("660 units / 3 skids");
    }

    private static Service_Reporting CreateService(string? rulesJson)
    {
        var receivingSettings = new Mock<IService_ReceivingSettings>();
        receivingSettings
            .Setup(settings => settings.GetStringAsync(ReceivingSettingsKeys.PartNumberPadding.RulesJson))
            .ReturnsAsync(rulesJson ?? string.Empty);

        return new Service_Reporting(
            new Dao_Reporting("Server=test;Database=test;"),
            new Mock<IService_LoggingUtility>().Object,
            receivingSettings.Object,
            new Mock<IService_ReportingDunnageImages>().Object
        );
    }

    private static Model_ReportRow CreateRow(
        string sourceModule,
        string partNumber,
        decimal quantity,
        decimal? weightLbs,
        string? dunnageType = null
    )
    {
        return new Model_ReportRow
        {
            SourceModule = sourceModule,
            PartNumber = partNumber,
            Quantity = quantity,
            WeightLbs = weightLbs,
            DunnageType = dunnageType,
            CreatedDate = new DateTime(2026, 12, 3),
        };
    }
}
