using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;

public sealed class Helper_SharedPrintJobSummaryTextTests
{
    [Fact]
    public void Describe_ShouldReadCountPrinterFavoriteAndDescription_WhenTheJobIsReady()
    {
        var text = Helper_SharedPrintJobSummaryText.Describe(
            new Model_PrintJobSummary
            {
                Count = 12,
                PrinterName = "Receiving Printer",
                FavoriteSettingName = "Label Paper",
                FavoriteSummary = "Tray 2 · Thick 3 · Landscape",
            }
        );

        text.Should().Be("12 pages · Receiving Printer · Label Paper · Tray 2 · Thick 3 · Landscape");
    }

    [Fact]
    public void Describe_ShouldUseTheSingular_WhenOnePageIsAskedFor()
    {
        Helper_SharedPrintJobSummaryText
            .Describe(
                new Model_PrintJobSummary
                {
                    Count = 1,
                    PrinterName = "Receiving Printer",
                    FavoriteSettingName = "Label Paper",
                }
            )
            .Should()
            .Be("1 page · Receiving Printer · Label Paper");
    }

    [Fact]
    public void Describe_ShouldNameTheMissingPrinter_WhenNoneIsChosenYet()
    {
        Helper_SharedPrintJobSummaryText
            .Describe(new Model_PrintJobSummary { Count = 1 })
            .Should()
            .Contain("no printer chosen");
    }

    [Fact]
    public void DescribeDestination_ShouldLeaveTheCountOut_WhenTheSurfaceStatesItSeparately()
    {
        Helper_SharedPrintJobSummaryText
            .DescribeDestination(
                new Model_PrintJobSummary
                {
                    Count = 2,
                    PrinterName = "\\\\mtmanu-dc01\\Receiving Printer Expo",
                    FavoriteSettingName = "Label Paper",
                    FavoriteSummary = "Tray 2 · Thick 3 · Landscape",
                }
            )
            .Should()
            .Be("\\\\mtmanu-dc01\\Receiving Printer Expo · Label Paper · Tray 2 · Thick 3 · Landscape");
    }

    [Fact]
    public void DescribeDestination_ShouldNameDefaultSetting_WhenNoFavoriteDetailExists()
    {
        Helper_SharedPrintJobSummaryText
            .DescribeDestination(new Model_PrintJobSummary { Count = 1, PrinterName = "Zebra" })
            .Should()
            .Be("Zebra · Default Setting");
    }
}