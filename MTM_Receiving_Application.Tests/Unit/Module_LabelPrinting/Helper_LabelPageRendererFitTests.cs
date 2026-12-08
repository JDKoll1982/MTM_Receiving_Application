using System.Drawing;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Helper_LabelPageRendererFitTests
{
    [Fact]
    public void ResolveFit_ShouldDrawAtTheDesignSize_WhenThePrinterCanMarkTheWholeSheet()
    {
        var layout = Label_ReceivingTemplate.Create(Service_LabelPrintingTests.SampleTag());

        var fit = Helper_LabelPageRenderer.ResolveFit(
            layout,
            new RectangleF(0f, 0f, 279.4f, 215.9f)
        );

        fit.Scale.Should().Be(1f);
        fit.OffsetXMillimeters.Should().Be(0f);
        fit.OffsetYMillimeters.Should().Be(0f);
    }

    [Fact]
    public void ResolveFit_ShouldShrinkAndCentreTheLabel_WhenThePrintableAreaIsSmaller()
    {
        var layout = Label_ReceivingTemplate.Create(Service_LabelPrintingTests.SampleTag());

        // A printer that cannot mark the outer five millimetres of an 11 x 8.5 sheet.
        var fit = Helper_LabelPageRenderer.ResolveFit(
            layout,
            new RectangleF(5f, 5f, 269.4f, 205.9f)
        );

        fit.Scale.Should().BeLessThan(1f);
        fit.Scale.Should().BeApproximately(205.9f / 215.9f, 0.0001f);

        // The scaled label is centred, so no frame is cut off by the unprintable edge.
        var drawnWidth = 279.4f * fit.Scale;
        var drawnHeight = 215.9f * fit.Scale;
        (fit.OffsetXMillimeters + drawnWidth).Should().BeLessThanOrEqualTo(269.4f + 0.01f);
        (fit.OffsetYMillimeters + drawnHeight).Should().BeLessThanOrEqualTo(205.9f + 0.01f);
        fit.OffsetXMillimeters.Should().BeApproximately((269.4f - drawnWidth) / 2f, 0.0001f);
    }

    [Fact]
    public void ResolveFit_ShouldNeverEnlargeTheLabel_WhenThePrintableAreaIsLarger()
    {
        var layout = Label_ReceivingTemplate.Create(Service_LabelPrintingTests.SampleTag());

        var fit = Helper_LabelPageRenderer.ResolveFit(
            layout,
            new RectangleF(0f, 0f, 400f, 300f)
        );

        fit.Scale.Should().Be(1f);
    }

    [Fact]
    public void ResolveFit_ShouldFallBackToTheDesignSize_WhenTheAreaIsUnusable()
    {
        var layout = Label_ReceivingTemplate.Create(Service_LabelPrintingTests.SampleTag());

        var fit = Helper_LabelPageRenderer.ResolveFit(layout, RectangleF.Empty);

        fit.Scale.Should().Be(1f);
        fit.OffsetXMillimeters.Should().Be(0f);
        fit.OffsetYMillimeters.Should().Be(0f);
    }

    [Fact]
    public void DrawFitted_ShouldKeepEveryFrameInsideThePrintableArea_WhenThePrinterHasEdgesItCannotMark()
    {
        var layout = Label_ReceivingTemplate.Create(
            Service_LabelPrintingTests.SampleTag(),
            Service_LabelPrintingTests.MissingLogoPath
        );

        // Five millimetres of paper the printer cannot reach on every edge, which is what clipped the
        // printed tag's last columns before the label was fitted.
        var printable = new RectangleF(5f, 5f, 269.4f, 205.9f);
        const float dotsPerMillimetre = 4f;

        using var bitmap = new Bitmap(
            (int)(279.4f * dotsPerMillimetre),
            (int)(215.9f * dotsPerMillimetre)
        );
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
            Helper_LabelPageRenderer.DrawFitted(graphics, layout, printable);
        }

        CountDarkPixels(
                bitmap,
                0,
                0,
                (int)(5f * dotsPerMillimetre),
                bitmap.Height,
                dotsPerMillimetre
            )
            .Should()
            .Be(0, "nothing may be drawn in the paper the printer cannot mark");

        CountDarkPixels(
                bitmap,
                0,
                bitmap.Height - (int)(5f * dotsPerMillimetre),
                bitmap.Width,
                bitmap.Height,
                dotsPerMillimetre
            )
            .Should()
            .Be(0);

        CountDarkPixels(bitmap, 0, 0, bitmap.Width, bitmap.Height, dotsPerMillimetre)
            .Should()
            .BeGreaterThan(1000, "the label itself still has to be drawn");
    }

    private static int CountDarkPixels(
        Bitmap bitmap,
        int left,
        int top,
        int right,
        int bottom,
        float dotsPerMillimetre
    )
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
}
