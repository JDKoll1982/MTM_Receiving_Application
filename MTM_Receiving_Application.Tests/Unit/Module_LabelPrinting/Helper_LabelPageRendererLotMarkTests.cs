using System.Drawing;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Helper_LabelPageRendererLotMarkTests
{
    [Fact]
    public void Render_ShouldFillTheCircleWithTheLotsColour_WhenTheTagCarriesAMarking()
    {
        using var bitmap = Render(Service_LabelPrintingTests.SampleTag() with
        {
            LotMarkGlyph = "⭕",
            LotMarkFillColor = ColorTranslator.FromHtml("#1E6FD9"),
            LotMarkCaption = "Blue Circle",
        });

        // The circle's centre, well inside the shape, has to carry the palette blue.
        var centre = PixelAtMillimeters(bitmap, 30.1, 103.5);

        centre.B.Should().BeGreaterThan(150);
        centre.R.Should().BeLessThan(120);
    }

    [Fact]
    public void Render_ShouldDrawTheShapeInWhite_WhenTheFillIsTooDarkForBlackInk()
    {
        using var bitmap = Render(Service_LabelPrintingTests.SampleTag() with
        {
            LotMarkGlyph = "⭐",
            LotMarkFillColor = ColorTranslator.FromHtml("#202124"),
            LotMarkCaption = "Black Star",
        });

        // A white shape on a near-black fill: the brightest pixel inside the circle is the shape.
        var brightest = BrightestInsideCircle(bitmap, 30.1, 103.5, 18f);

        brightest.Should().BeGreaterThan(200);
    }

    [Fact]
    public void Render_ShouldDrawNoCircle_WhenTheTagCarriesNoMarking()
    {
        using var bitmap = Render(Service_LabelPrintingTests.SampleTag());

        // The gutter is blank on an unmarked tag, so its centre is plain paper.
        var centre = PixelAtMillimeters(bitmap, 30.1, 103.5);

        centre.R.Should().BeGreaterThan(240);
        centre.G.Should().BeGreaterThan(240);
        centre.B.Should().BeGreaterThan(240);
    }

    [Fact]
    public void InkFor_ShouldUseBlackOnALightFill_AndWhiteOnANearBlackOne()
    {
        Helper_LabelPageRenderer.InkFor(Color.White).Should().Be(Color.Black);
        Helper_LabelPageRenderer.InkFor(ColorTranslator.FromHtml("#1E6FD9")).Should().Be(Color.Black);
        Helper_LabelPageRenderer.InkFor(ColorTranslator.FromHtml("#7B1FA2")).Should().Be(Color.Black);
        Helper_LabelPageRenderer.InkFor(ColorTranslator.FromHtml("#202124")).Should().Be(Color.White);
    }

    [Fact]
    public void Render_ShouldKeepTheLongCaptionOnThePaper_WhenItWouldRunOffTheEdge()
    {
        using var bitmap = Render(Service_LabelPrintingTests.SampleTag() with
        {
            LotMarkGlyph = "⚡",
            LotMarkFillColor = ColorTranslator.FromHtml("#E8A0A8"),
            LotMarkCaption = "Pink Lightning Bolt",
        });

        // "Pink Lightning Bolt" centred on a circle this close to the edge used to print as
        // "ink Lightning Bolt"; nothing may be drawn in the paper at the sheet's left margin.
        CountDarkPixels(bitmap, 0, (int)(130f * DotsPerMillimeter), (int)(2f * DotsPerMillimeter), (int)(150f * DotsPerMillimeter))
            .Should()
            .Be(0);
    }

    private const double DotsPerMillimeter = 150d / 25.4d;

    private static Bitmap Render(Model_ReceivingLabelContent tag) =>
        Helper_LabelPageRenderer.Render(
            Label_ReceivingTemplate.Create(tag, Service_LabelPrintingTests.MissingLogoPath),
            150f
        );

    private static int CountDarkPixels(Bitmap bitmap, int left, int top, int right, int bottom)
    {
        var count = 0;

        for (var y = top; y < bottom; y++)
        {
            for (var x = left; x < right; x++)
            {
                var pixel = bitmap.GetPixel(x, y);

                if (pixel.R < 128 && pixel.G < 128 && pixel.B < 128)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static Color PixelAtMillimeters(Bitmap bitmap, double xMillimeters, double yMillimeters)
    {
        const double dotsPerMillimeter = 150d / 25.4d;

        return bitmap.GetPixel(
            (int)(xMillimeters * dotsPerMillimeter),
            (int)(yMillimeters * dotsPerMillimeter)
        );
    }

    private static int BrightestInsideCircle(
        Bitmap bitmap,
        double centreXMillimeters,
        double centreYMillimeters,
        double radiusMillimeters
    )
    {
        const double dotsPerMillimeter = 150d / 25.4d;
        var brightest = 0;

        for (
            var y = (int)((centreYMillimeters - radiusMillimeters) * dotsPerMillimeter);
            y < (int)((centreYMillimeters + radiusMillimeters) * dotsPerMillimeter);
            y++
        )
        {
            for (
                var x = (int)((centreXMillimeters - radiusMillimeters) * dotsPerMillimeter);
                x < (int)((centreXMillimeters + radiusMillimeters) * dotsPerMillimeter);
                x++
            )
            {
                var pixel = bitmap.GetPixel(x, y);
                var brightness = (pixel.R + pixel.G + pixel.B) / 3;

                if (brightness > brightest)
                {
                    brightest = brightness;
                }
            }
        }

        return brightest;
    }
}
