using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

public sealed class Helper_ReceivingLabelContentTests
{
    [Fact]
    public void Build_ShouldNumberTheTagsPerPart_WhenAPartIsSplitAcrossLoads()
    {
        var loads = new List<Model_ReceivingLoad>
        {
            CreateLoad("961614", 1200m),
            CreateLoad("961614", 1200m),
            CreateLoad("800120", 40m),
        };

        var tags = Helper_ReceivingLabelContent.Build(loads);

        tags.Select(tag => tag.SkidSequence).Should().Equal(1, 2, 1);
        tags.Select(tag => tag.SkidTotal).Should().Equal(2, 2, 1);
    }

    [Fact]
    public void Build_ShouldRoundTheQuantity_WhenTheLoadCarriesAFraction()
    {
        var tags = Helper_ReceivingLabelContent.Build((Model_ReceivingLoad[])[CreateLoad("961614", 2400.5m)]);

        tags[0].Quantity.Should().Be(2401);
    }

    [Fact]
    public void Build_ShouldKeepTheDateOnly_WhenTheLoadWasReceivedWithATime()
    {
        var load = CreateLoad("961614", 2400m);
        load.ReceivedDate = new DateTime(2026, 12, 8, 8, 15, 0);

        var tags = Helper_ReceivingLabelContent.Build((Model_ReceivingLoad[])[load]);

        tags[0].TransactionDate.Should().Be(new DateTime(2026, 12, 8));
    }

    [Fact]
    public void Build_ShouldDefaultTheLocation_WhenNoLocationWasEntered()
    {
        var load = CreateLoad("961614", 2400m);
        load.InitialLocation = "   ";

        var tags = Helper_ReceivingLabelContent.Build((Model_ReceivingLoad[])[load]);

        tags[0].InitialLocation.Should().Be("Nothing Entered");
    }

    [Fact]
    public void Build_ShouldCarryTheLoadValues_WhenTheLoadIsComplete()
    {
        var load = CreateLoad("961614", 2400m);
        load.PartDescription = "Nut, Weld M8";
        load.PoNumber = "PO-066868";
        load.PoVendor = "Facil North America Inc";
        load.HeatLotNumber = "TC093B908";
        load.EmployeeNumber = 6229;
        load.PackagesPerLoad = 2;
        load.PackageTypeName = "Boxes";

        var tags = Helper_ReceivingLabelContent.Build((Model_ReceivingLoad[])[load]);

        tags[0].PartId.Should().Be("961614");
        tags[0].PartDescription.Should().Be("Nut, Weld M8");
        tags[0].PoNumber.Should().Be("PO-066868");
        tags[0].VendorName.Should().Be("Facil North America Inc");
        tags[0].HeatLotNumber.Should().Be("TC093B908");
        tags[0].EmployeeNumber.Should().Be(6229);
        tags[0].PackagesPerLoad.Should().Be(2);
        tags[0].PackageTypeName.Should().Be("Boxes");
    }

    [Fact]
    public void Build_ShouldCarryTheLotsMarking_WhenThePartNeedsOne()
    {
        var load = CreateLoad("961614", 2400m);
        load.HeatLotNumber = "TC093B908";
        load.HeatShapeCode = "⭕";
        load.HeatColorCode = "BLUE";

        var tags = Helper_ReceivingLabelContent.Build((Model_ReceivingLoad[])[load]);

        tags[0].HasLotMark.Should().BeTrue();
        tags[0].LotMarkGlyph.Should().Be("⭕");
        tags[0].LotMarkCaption.Should().Be("Blue Circle");
        tags[0].LotMarkFillColor.Should().Be(Color.FromArgb(30, 111, 217));
    }

    [Fact]
    public void Build_ShouldLeaveTheTagUnmarked_WhenThePartIsNotOnTheLotMarkingList()
    {
        var tags = Helper_ReceivingLabelContent.Build((Model_ReceivingLoad[])[CreateLoad("TEST-961614", 2400m)]);

        tags[0].HasLotMark.Should().BeFalse();
        tags[0].LotMarkCaption.Should().BeEmpty();
    }

    [Fact]
    public void Build_ShouldMarkTheTagItself_WhenTheOverlayPassNoLongerExists()
    {
        // The removal's precondition: the tag carries its own marking, so deleting the overlay pass that
        // used to stamp an already printed tag loses nothing (FR-048).
        var load = CreateLoad("TEST-961614", 2400m);
        load.HeatLotNumber = "TEST-TC093B908";
        load.HeatShapeCode = "⭕";
        load.HeatColorCode = "BLUE";

        var tags = Helper_ReceivingLabelContent.Build((Model_ReceivingLoad[])[load]);

        var marked = tags.Should().ContainSingle().Subject;
        marked.HasLotMark.Should().BeTrue();
        marked.LotMarkGlyph.Should().Be("⭕");
        marked.LotMarkCaption.Should().Be("Blue Circle");
        marked.LotMarkFillColor.Should().Be(Color.FromArgb(30, 111, 217));
        marked.HeatLotNumber.Should().Be("TEST-TC093B908");
    }

    [Fact]
    public void Build_ShouldLeaveTheTagUnmarked_WhenThePartsLotsCodeIsDisabled()
    {
        // A part taken off the lot-marking list keeps the shape it was saved with, so the list decides
        // whether the tag prints it: a disabled part prints no lot code at all.
        var load = CreateLoad("TEST-MMC0000651", 3626m);
        load.HeatLotNumber = "33643";
        load.HeatShapeCode = "⚡";
        load.HeatColorCode = "PURPLE";

        var tags = Helper_ReceivingLabelContent.Build(
            (Model_ReceivingLoad[])[load],
            new HashSet<string>((string[])["TEST-OTHER-PART"], StringComparer.OrdinalIgnoreCase)
        );

        tags[0].HasLotMark.Should().BeFalse();
        tags[0].LotMarkCaption.Should().BeEmpty();
        tags[0].HeatLotNumber.Should().Be("33643", "the lot number still prints; only the code does not");
    }

    [Fact]
    public void Build_ShouldKeepTheLotsCode_WhenThePartIsStillOnTheEnabledList()
    {
        var load = CreateLoad("TEST-MMC0000651", 3626m);
        load.HeatLotNumber = "33643";
        load.HeatShapeCode = "⚡";
        load.HeatColorCode = "PURPLE";

        var tags = Helper_ReceivingLabelContent.Build(
            (Model_ReceivingLoad[])[load],
            new HashSet<string>((string[])["test-mmc0000651"], StringComparer.OrdinalIgnoreCase)
        );

        tags[0].HasLotMark.Should().BeTrue("the list is matched without regard to case");
        tags[0].LotMarkCaption.Should().Be("Purple Lightning Bolt");
    }

    [Fact]
    public void Build_ShouldThrow_WhenTheLoadsAreMissing()
    {
        var build = () => Helper_ReceivingLabelContent.Build(null!);

        build.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Build_ShouldAskForAWeld_WhenThePartIsOnTheWeldedCoilList()
    {
        var tags = Helper_ReceivingLabelContent.Build(
            (Model_ReceivingLoad[])[CreateLoad("TEST-MMC0000887", 1200m)],
            weldedParts: new HashSet<string>((string[])["test-mmc0000887"], StringComparer.OrdinalIgnoreCase)
        );

        tags[0].RequiresWeld.Should().BeTrue("the list is matched without regard to case");
    }

    [Fact]
    public void Build_ShouldPrintTheCompanyLogo_WhenThePartIsNotOnTheWeldedCoilList()
    {
        var tags = Helper_ReceivingLabelContent.Build(
            (Model_ReceivingLoad[])[CreateLoad("TEST-MMC0000887", 1200m)],
            weldedParts: new HashSet<string>((string[])["TEST-OTHER-PART"], StringComparer.OrdinalIgnoreCase)
        );

        tags[0].RequiresWeld.Should().BeFalse();
    }

    [Fact]
    public void Build_ShouldPrintTheCompanyLogo_WhenTheWeldedCoilListCouldNotBeRead()
    {
        var tags = Helper_ReceivingLabelContent.Build((Model_ReceivingLoad[])[CreateLoad("TEST-MMC0000887", 1200m)]);

        tags[0].RequiresWeld.Should().BeFalse(
            "the weld graphic is a manufacturing instruction, so only a listed part claims one"
        );
    }

    private static Model_ReceivingLoad CreateLoad(string partId, decimal quantity) =>
        new()
        {
            PartID = partId,
            WeightQuantity = quantity,
            ReceivedDate = new DateTime(2026, 12, 8, 8, 15, 0),
            UnitOfMeasure = "LBS",
            PackageTypeName = "Boxes",
        };
}
