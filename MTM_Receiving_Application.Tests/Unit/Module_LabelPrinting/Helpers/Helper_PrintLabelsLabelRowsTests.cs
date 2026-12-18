using System;
using System.Collections.Generic;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Volvo.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Helpers;

public sealed class Helper_PrintLabelsLabelRowsTests
{
    private static Model_ReceivingLoad CreateLoad(
        string partId = "TEST-PART",
        string heatLot = "TEST-LOT",
        string shapeCode = "S",
        int employeeNumber = 42
    ) => new()
    {
        PartID = partId,
        HeatLotNumber = heatLot,
        HeatShapeCode = shapeCode,
        EmployeeNumber = employeeNumber,
        ReceivedDate = new DateTime(2026, 1, 2),
        WeightQuantity = 10m,
        PackageTypeName = "Skid",
    };

    [Fact]
    public void NeedsLotCodeCard_ShouldReturnTrue_WhenLotShapeAndEnabledPartPresent()
    {
        var load = CreateLoad();
        var enabled = new HashSet<string>((string[])["TEST-PART"], StringComparer.OrdinalIgnoreCase);

        Helper_PrintLabelsLabelRows.NeedsLotCodeCard(load, enabled).Should().BeTrue();
    }

    [Fact]
    public void NeedsLotCodeCard_ShouldReturnFalse_WhenShapeCodeMissing()
    {
        var load = CreateLoad(shapeCode: " ");

        Helper_PrintLabelsLabelRows.NeedsLotCodeCard(load, null).Should().BeFalse();
    }

    [Fact]
    public void NeedsLotCodeCard_ShouldReturnTrue_WhenEnabledListUnreadableAndLotShapePresent()
    {
        var load = CreateLoad();

        Helper_PrintLabelsLabelRows.NeedsLotCodeCard(load, null).Should().BeTrue();
    }

    [Fact]
    public void NeedsLotCodeCard_ShouldReturnFalse_WhenPartNotOnEnabledList()
    {
        var load = CreateLoad(partId: "TEST-OTHER");
        var enabled = new HashSet<string>((string[])["TEST-PART"], StringComparer.OrdinalIgnoreCase);

        Helper_PrintLabelsLabelRows.NeedsLotCodeCard(load, enabled).Should().BeFalse();
    }

    [Fact]
    public void HasLotCodeCardRows_ShouldReturnFalse_WhenLoadsAreNull()
    {
        Helper_PrintLabelsLabelRows.HasLotCodeCardRows(null, null).Should().BeFalse();
    }

    [Fact]
    public void BuildReceivingMasterRows_ShouldKeepOnlyOperatorRows_WhenMixedOperators()
    {
        var loads = new List<Model_ReceivingLoad>
        {
            CreateLoad(employeeNumber: 42),
            CreateLoad(employeeNumber: 99),
        };

        var rows = Helper_PrintLabelsLabelRows.BuildReceivingMasterRows(loads, 42);

        rows.Should().HaveCount(1);
        rows[0].Module.Should().Be("Receiving");
        rows[0].PartId.Should().Be("TEST-PART");
    }

    [Fact]
    public void BuildReceivingSavedRows_ShouldSetRequiresLotCode_WhenRowNeedsCard()
    {
        var loads = new List<Model_ReceivingLoad> { CreateLoad() };
        var enabled = new HashSet<string>((string[])["TEST-PART"], StringComparer.OrdinalIgnoreCase);

        var rows = Helper_PrintLabelsLabelRows.BuildReceivingSavedRows(loads, enabled);

        rows[0].RequiresLotCode.Should().BeTrue();
        rows[0].PartId.Should().Be("TEST-PART");
    }

    [Fact]
    public void BuildVolvoMasterRows_ShouldAttachPoNumber_WhenShipmentKnown()
    {
        var generated = new List<Model_VolvoGeneratedLabelData>
        {
            new()
            {
                Id = 7,
                ShipmentId = 3,
                PartNumber = "TEST-VOLVO",
                Quantity = 5,
                ShipmentDate = new DateTime(2026, 1, 2),
                EmployeeNumber = 42,
            },
        };
        var poNumbers = new Dictionary<int, string> { [3] = "TEST-PO-3" };

        var rows = Helper_PrintLabelsLabelRows.BuildVolvoMasterRows(generated, 42, poNumbers);

        rows.Should().HaveCount(1);
        rows[0].PoNumber.Should().Be("TEST-PO-3");
        rows[0].Module.Should().Be("Volvo");
    }
}
