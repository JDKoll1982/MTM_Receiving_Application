using System;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

/// <summary>
/// A duplicate the label queue refuses is only a verified replay when the stored row carries the
/// values the operator submitted; any changed receipt value is a conflict that names the load.
/// </summary>
public sealed class Helper_Receiving_ReceiptReplayTests
{
    [Fact]
    public void Compare_ShouldReportVerifiedReplay_WhenTheStoredRowMatchesTheSubmittedRow()
    {
        var submitted = CreateLoad();
        var stored = CreateLoad(submitted.LoadID);

        var comparison = Helper_Receiving_ReceiptReplay.Compare(stored, submitted);

        comparison.IsReplay.Should().BeTrue();
        comparison.IsConflict.Should().BeFalse();
        comparison.DifferingFields.Should().BeEmpty();
        comparison.LoadId.Should().Be(submitted.LoadID);
    }

    [Fact]
    public void Compare_ShouldReportConflictNamingTheLoadIdentifier_WhenAReceiptValueChanged()
    {
        var submitted = CreateLoad();
        var stored = CreateLoad(submitted.LoadID, weightQuantity: submitted.WeightQuantity + 1m);

        var comparison = Helper_Receiving_ReceiptReplay.Compare(stored, submitted);

        comparison.IsConflict.Should().BeTrue();
        comparison.IsReplay.Should().BeFalse();
        comparison.DifferingFields.Should().Contain(nameof(Model_ReceivingLoad.WeightQuantity));
        comparison.LoadIdentifier.Should().Be(submitted.LoadID.ToString("D"));
    }

    [Fact]
    public void Compare_ShouldReportConflictNamingTheLoadIdentifier_WhenALotOrMarkingValueChanged()
    {
        var submitted = CreateLoad();
        var stored = CreateLoad(submitted.LoadID);
        stored.HeatColorCode = "NAVY";

        var comparison = Helper_Receiving_ReceiptReplay.Compare(stored, submitted);

        comparison.IsConflict.Should().BeTrue();
        comparison.DifferingFields.Should().Contain(nameof(Model_ReceivingLoad.HeatColorCode));
        comparison.LoadIdentifier.Should().Be(submitted.LoadID.ToString("D"));
    }

    [Fact]
    public void Compare_ShouldReportVerifiedReplay_WhenOnlyCaseAndOuterWhitespaceDiffer()
    {
        var submitted = CreateLoad();
        var stored = CreateLoad(submitted.LoadID);
        stored.PartDescription = submitted.PartDescription!.ToUpperInvariant();
        stored.PoVendor = $"  {submitted.PoVendor!.ToLowerInvariant()}  ";

        var comparison = Helper_Receiving_ReceiptReplay.Compare(stored, submitted);

        comparison.IsReplay.Should().BeTrue("the queue collation compares text without case");
        comparison.DifferingFields.Should().BeEmpty();
    }

    private static Model_ReceivingLoad CreateLoad(
        Guid? loadId = null,
        decimal weightQuantity = 500m
    ) =>
        new()
        {
            LoadID = loadId ?? Guid.NewGuid(),
            LoadNumber = 1,
            PartID = "TEST-961614",
            PartDescription = "TEST- part for the receipt replay test",
            PartType = "Standard",
            PoNumber = "PO-000123",
            PoLineNumber = "1",
            PoVendor = "TEST- Vendor",
            PoStatus = "C",
            PoDueDate = new DateTime(2026, 12, 20),
            QtyOrdered = weightQuantity,
            UnitOfMeasure = "EA",
            RemainingQuantity = 0,
            WeightQuantity = weightQuantity,
            EmployeeNumber = 42,
            UserId = "test.user",
            UserSetCustomerName = "TEST- Customer",
            UserSetVariable = "TEST-VARIABLE",
            HeatLotNumber = "TEST-HEAT",
            ReceivedDate = new DateTime(2026, 12, 22, 8, 0, 0),
            InitialLocation = "TEST-LOC",
            PackagesPerLoad = 1,
            PackageTypeName = "Skid",
            WeightPerPackage = weightQuantity,
            IsNonPOItem = false,
            IsQualityHoldRequired = false,
            IsQualityHoldAcknowledged = false,
            QualityHoldRestrictionType = string.Empty,
            HeatShapeCode = "\u2B50",
            HeatColorCode = "TEAL",
        };
}
