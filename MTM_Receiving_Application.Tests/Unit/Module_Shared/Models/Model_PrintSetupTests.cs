using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Models;

public sealed class Model_PrintSetupTests
{
    [Fact]
    public void ResolvePageSize_ShouldTurnTheSheetLandscape_WhenLandscapeIsSet()
    {
        var setup = new Model_PrintSetup();

        var page = setup.ResolvePageSize();

        page.Width.Should().Be(11f);
        page.Height.Should().Be(8.5f);
    }

    [Fact]
    public void ResolvePageSize_ShouldKeepTheSheetPortrait_WhenLandscapeIsCleared()
    {
        var setup = new Model_PrintSetup { Landscape = false };

        var page = setup.ResolvePageSize();

        page.Width.Should().Be(8.5f);
        page.Height.Should().Be(11f);
    }

    [Fact]
    public void ToJson_ShouldRoundTripEveryChosenSetting_WhenReadBack()
    {
        var setup = new Model_PrintSetup
        {
            PrinterName = "Receiving Tag Printer",
            Landscape = false,
            PaperName = "Letter",
            PaperSourceName = "Tray 3",
            PaperSourceRawKind = 7,
            PaperTypeName = "Thick 3",
            PaperTypeRawKind = 260,
            Copies = 3,
        };
        setup.SetDevMode([1, 2, 3, 4]);

        var reloaded = Model_PrintSetup.FromJson(setup.ToJson());

        reloaded.PrinterName.Should().Be("Receiving Tag Printer");
        reloaded.Landscape.Should().BeFalse();
        reloaded.PaperSourceName.Should().Be("Tray 3");
        reloaded.PaperSourceRawKind.Should().Be(7);
        reloaded.PaperTypeName.Should().Be("Thick 3");
        reloaded.PaperTypeRawKind.Should().Be(260);
        reloaded.Copies.Should().Be(3);
        reloaded.GetDevMode().Should().Equal(1, 2, 3, 4);
    }

    [Fact]
    public void FromJson_ShouldGiveADefaultSetup_WhenTheStoredTextIsUnreadable()
    {
        var setup = Model_PrintSetup.FromJson("{not json");

        setup.PrinterName.Should().BeEmpty();
        setup.HasStoredSetup.Should().BeFalse();
    }

    [Fact]
    public void GetDevMode_ShouldIgnoreAStoredBlock_WhenItIsNoLongerReadable()
    {
        var setup = new Model_PrintSetup { DevModeBase64 = "not base64 at all" };

        setup.GetDevMode().Should().BeNull();
        setup.DevModeBase64.Should().BeEmpty();
        setup.HasStoredSetup.Should().BeFalse();
    }

    [Fact]
    public void ResolveCopies_ShouldHoldTheCount_WhenItIsOutsideTheAllowedRange()
    {
        new Model_PrintSetup { Copies = 0 }.ResolveCopies().Should().Be(1);
        new Model_PrintSetup { Copies = 500 }.ResolveCopies().Should().Be(Model_PrintSetup.MaximumCopies);
    }
}
