using System;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Models;

public sealed class Model_PrintSetupTests
{
    [Fact]
    public void ResolveCopies_ShouldKeepCopiesInRange_WhenTheyAreOutsideIt()
    {
        new Model_PrintSetup { Copies = 0 }.ResolveCopies().Should().Be(1);
        new Model_PrintSetup { Copies = 500 }.ResolveCopies().Should().Be(Model_PrintSetup.MaximumCopies);
    }

    [Fact]
    public void FromJson_ShouldDefaultTheFavoriteSetting_WhenOldTextHasNone()
    {
        var setup = Model_PrintSetup.FromJson("{\"PrinterName\":\"Receiving Printer\"}");

        setup.PrinterName.Should().Be("Receiving Printer");
        setup.FavoriteSettingName.Should().Be(Model_PrinterFavoriteSetting.DefaultSettingName);
        setup.HasStoredSetup.Should().BeTrue();
    }

    [Fact]
    public void RoundTrip_ShouldKeepThePrinterAndFavoriteSetting_WhenSetupIsReadBack()
    {
        var setup = new Model_PrintSetup
        {
            PrinterName = "Receiving Printer",
            FavoriteSettingName = "Label Paper",
            Copies = 2,
        };

        var read = Model_PrintSetup.FromJson(setup.ToJson());

        read.PrinterName.Should().Be("Receiving Printer");
        read.FavoriteSettingName.Should().Be("Label Paper");
        read.Copies.Should().Be(2);
    }

    [Fact]
    public void HasStoredSetup_ShouldBeFalse_WhenNoPrinterIsNamed()
    {
        new Model_PrintSetup().HasStoredSetup.Should().BeFalse();
    }

    [Fact]
    public void Clone_ShouldBeIndependent_WhenTheCopyIsChanged()
    {
        var setup = new Model_PrintSetup { PrinterName = "Receiving Printer" };
        var copy = setup.Clone();

        copy.PrinterName = "Other";

        setup.PrinterName.Should().Be("Receiving Printer");
    }
}