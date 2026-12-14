using System.Drawing;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;

/// <summary>
/// The printable-area rules that the print path and the preview path share. Every case here is a fake
/// printer: the numbers are the ones an 8.5 x 11 laser, a 6 x 4 Zebra thermal label and 8.5 x 11 thick
/// label stock actually report, so the rules are proven without a driver installed.
/// </summary>
public sealed class Helper_PrinterGeometryTests
{
    private const float Tolerance = 0.01f;

    /// <summary>8.5 x 11 in landscape, in hundredths of an inch: 11 x 8.5 in.</summary>
    private static readonly Rectangle s_sheetPageBounds = new(0, 0, 1100, 850);

    /// <summary>6 x 4 in thermal label: 600 x 400 hundredths of an inch.</summary>
    private static readonly Rectangle s_thermalLabelPageBounds = new(0, 0, 600, 400);

    [Theory]
    [InlineData(1100, 850)]
    [InlineData(600, 400)]
    public void ResolvePrintableArea_ShouldConvertTheClipOnce_WhenTheDriverAnswersInHundredthsOfAnInch(
        int pageWidthHundredths,
        int pageHeightHundredths
    )
    {
        // A driver that ignores the unit switch reports the page in hundredths while the unit reads mm.
        var clip = new RectangleF(0f, 0f, pageWidthHundredths, pageHeightHundredths);

        var area = Helper_PrinterGeometry.ResolvePrintableArea(
            clip,
            new Rectangle(0, 0, pageWidthHundredths, pageHeightHundredths),
            new SizeF(pageWidthHundredths, pageHeightHundredths)
        );

        var expectedWidth = pageWidthHundredths * Helper_PrinterGeometry.HundredthsOfInchToMillimeters;
        var expectedHeight = pageHeightHundredths * Helper_PrinterGeometry.HundredthsOfInchToMillimeters;

        area.Width.Should().BeApproximately(expectedWidth, Tolerance);
        area.Height.Should().BeApproximately(expectedHeight, Tolerance);
    }

    [Theory]
    [InlineData(1100, 850, 270.9f, 207.4f)]
    [InlineData(600, 400, 152.4f, 101.6f)]
    public void ResolvePrintableArea_ShouldKeepTheClip_WhenTheDriverAnswersInMillimetres(
        int pageWidthHundredths,
        int pageHeightHundredths,
        float printableWidthMillimeters,
        float printableHeightMillimeters
    )
    {
        var clip = new RectangleF(0f, 0f, printableWidthMillimeters, printableHeightMillimeters);

        var area = Helper_PrinterGeometry.ResolvePrintableArea(
            clip,
            new Rectangle(0, 0, pageWidthHundredths, pageHeightHundredths),
            new SizeF(pageWidthHundredths, pageHeightHundredths)
        );

        area.Width.Should().BeApproximately(printableWidthMillimeters, Tolerance);
        area.Height.Should().BeApproximately(printableHeightMillimeters, Tolerance);
    }

    [Theory]
    [InlineData(1100, 850, 270.9f, 207.4f)]
    [InlineData(600, 400, 152.4f, 101.6f)]
    public void ResolvePrintableArea_ShouldFitInsideTheSheet_WhenTheDriverReportsAUsableArea(
        int pageWidthHundredths,
        int pageHeightHundredths,
        float printableWidthMillimeters,
        float printableHeightMillimeters
    )
    {
        var area = Helper_PrinterGeometry.ResolvePrintableArea(
            new RectangleF(0f, 0f, printableWidthMillimeters, printableHeightMillimeters),
            new Rectangle(0, 0, pageWidthHundredths, pageHeightHundredths),
            new SizeF(printableWidthMillimeters, printableHeightMillimeters)
        );

        var sheetWidth = pageWidthHundredths * Helper_PrinterGeometry.HundredthsOfInchToMillimeters;
        var sheetHeight = pageHeightHundredths * Helper_PrinterGeometry.HundredthsOfInchToMillimeters;

        area.Width.Should().BeLessThanOrEqualTo(sheetWidth);
        area.Height.Should().BeLessThanOrEqualTo(sheetHeight);
    }

    [Fact]
    public void ResolvePrintableArea_ShouldFallBackToThePageSettings_WhenTheClipIsUnusable()
    {
        var area = Helper_PrinterGeometry.ResolvePrintableArea(
            RectangleF.Empty,
            s_sheetPageBounds,
            new SizeF(1066f, 816f)
        );

        area.Width.Should().BeApproximately(1066f * Helper_PrinterGeometry.HundredthsOfInchToMillimeters, Tolerance);
        area.Height.Should().BeApproximately(816f * Helper_PrinterGeometry.HundredthsOfInchToMillimeters, Tolerance);
    }

    [Fact]
    public void ResolvePrintableArea_ShouldReturnTheClipUnchanged_WhenTheDriverReportsMoreThanTheSheet()
    {
        // This is the failure the machine's default driver shows: A4 geometry (297 mm less margins) on a
        // sheet whose short side is 215.9 mm. The rule cannot invent a smaller area, so it hands the value
        // back and the geometry probes refuse to run rather than blame the label code.
        var clip = new RectangleF(0f, 0f, 190.5f, 273.47f);

        var area = Helper_PrinterGeometry.ResolvePrintableArea(
            clip,
            s_sheetPageBounds,
            new SizeF(1100f, 850f)
        );

        area.Width.Should().BeApproximately(190.5f, Tolerance);
        area.Height.Should().BeApproximately(273.47f, Tolerance);
    }

    [Fact]
    public void IsHundredthsOfInch_ShouldBeFalse_WhenTheClipFitsTheSheet()
    {
        Helper_PrinterGeometry.IsHundredthsOfInch(new RectangleF(0f, 0f, 270.9f, 207.4f), s_sheetPageBounds).Should().BeFalse();
        Helper_PrinterGeometry.IsHundredthsOfInch(new RectangleF(0f, 0f, 152.4f, 101.6f), s_thermalLabelPageBounds).Should().BeFalse();
    }

    [Fact]
    public void IsHundredthsOfInch_ShouldBeTrue_WhenTheClipIsThePageInHundredthsReadAsMillimetres()
    {
        Helper_PrinterGeometry.IsHundredthsOfInch(new RectangleF(0f, 0f, 1100f, 850f), s_sheetPageBounds).Should().BeTrue();
        Helper_PrinterGeometry.IsHundredthsOfInch(new RectangleF(0f, 0f, 600f, 400f), s_thermalLabelPageBounds).Should().BeTrue();
    }

    [Theory]
    [InlineData(1100, 850)]
    [InlineData(600, 400)]
    public void ResolvePrintableArea_ShouldSwapTheSides_WhenThePageIsLandscape(
        int sheetWidthHundredths,
        int sheetHeightHundredths
    )
    {
        // A driver states its printable area for the media as it sits in the printer, so a landscape page
        // has to have the sides swapped; without this the label is fitted into a portrait area on a
        // landscape sheet and half of it falls off the page.
        var printableArea = new SizeF(sheetHeightHundredths, sheetWidthHundredths);

        var area = Helper_PrinterGeometry.ResolvePrintableArea(printableArea, landscape: true);

        area.Width.Should().BeApproximately(sheetWidthHundredths * Helper_PrinterGeometry.HundredthsOfInchToMillimeters, Tolerance);
        area.Height.Should().BeApproximately(sheetHeightHundredths * Helper_PrinterGeometry.HundredthsOfInchToMillimeters, Tolerance);
    }

    [Fact]
    public void ResolvePrintableArea_ShouldKeepTheSides_WhenThePageIsPortrait()
    {
        var area = Helper_PrinterGeometry.ResolvePrintableArea(new SizeF(817f, 1067f), landscape: false);

        area.Width.Should().BeApproximately(207.52f, Tolerance);
        area.Height.Should().BeApproximately(271.02f, Tolerance);
    }

    [Fact]
    public void ResolvePrintableArea_ShouldKeepTheMarginOffset_WhenTheLandscapeSheetReportsMargins()
    {
        var printable = new RectangleF(16.67f, 16.67f, 816.67f, 1066.67f);

        var area = Helper_PrinterGeometry.ResolvePrintableArea(printable, landscape: true);

        area.X.Should().BeApproximately(4.23f, Tolerance);
        area.Y.Should().BeApproximately(4.23f, Tolerance);
        area.Width.Should().BeApproximately(270.93f, Tolerance);
        area.Height.Should().BeApproximately(207.43f, Tolerance);
    }

    [Fact]
    public void ToMillimeters_ShouldConvertHundredthsOfAnInch_WhenTheValueIsAPageWidth()
    {
        var converted = Helper_PrinterGeometry.ToMillimeters(new RectangleF(0f, 0f, 850f, 1100f));

        converted.Width.Should().BeApproximately(215.9f, Tolerance);
        converted.Height.Should().BeApproximately(279.4f, Tolerance);
    }
}
