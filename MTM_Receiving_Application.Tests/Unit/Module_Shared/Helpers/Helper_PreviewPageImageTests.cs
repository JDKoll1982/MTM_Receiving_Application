using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;

/// <summary>
/// The preview window's page image. A preview page is recorded in the printer's device pixels, so a Letter
/// sheet arrives around 600 dpi wide; the window has to show the whole sheet, on white paper, at a size a
/// screen can hold. A page taken at face value shows one corner of it instead (FR-003, FR-078).
/// </summary>
public sealed class Helper_PreviewPageImageTests
{
    /// <summary>An opaque white pixel, which is what the paper is painted.</summary>
    private const int OpaqueWhite = unchecked((int)0xFFFFFFFF);

    /// <summary>A Letter sheet as the preview controller reports it: 1100 x 850 device pixels at 600 dpi.</summary>
    private static Bitmap Page(int width, int height, float dotsPerInch)
    {
        var page = new Bitmap(width, height);
        page.SetResolution(dotsPerInch, dotsPerInch);

        return page;
    }

    [Fact]
    public void ResolvePixelSize_ShouldFollowTheSheetsPhysicalSize_WhenTheDriverRecordsHighResolutionPixels()
    {
        using var page = Page(1100, 850, 600f);

        var (width, height) = Helper_PreviewPageImage.ResolvePixelSize(
            page,
            Helper_PreviewPageImage.DefaultDotsPerInch
        );

        // 1100 / 600 = 1.83 in of paper, which is 275 px at 150 dpi — not the 1100 device pixels.
        width.Should().Be(275);
        height.Should().Be(212);
    }

    [Fact]
    public void ResolvePixelSize_ShouldHoldTheLongEdgeUnderTheCap_WhenTheSheetIsVeryLarge()
    {
        using var page = Page(2000, 1500, 20f);

        var (width, height) = Helper_PreviewPageImage.ResolvePixelSize(
            page,
            Helper_PreviewPageImage.DefaultDotsPerInch
        );

        width.Should().Be(Helper_PreviewPageImage.MaximumPixelsPerSide);
        height.Should().Be(3000);
    }

    [Fact]
    public void Render_ShouldSizeTheImageForThePage_WhenThePageIsSixHundredDotsPerInch()
    {
        using var page = Page(1100, 850, 600f);

        using var image = Helper_PreviewPageImage.Render(page);

        image.Width.Should().Be(275);
        image.Height.Should().Be(212);
    }

    [Fact]
    public void Render_ShouldPaintThePaperWhite_WhenNothingIsDrawnOnThePage()
    {
        using var page = Page(1100, 850, 100f);

        using var image = Helper_PreviewPageImage.Render(page);

        image.GetPixel(0, 0).ToArgb().Should().Be(OpaqueWhite, "the paper is opaque white");
        image
            .GetPixel(image.Width / 2, image.Height / 2)
            .ToArgb()
            .Should()
            .Be(OpaqueWhite, "the paper is opaque white");
    }

    [Fact]
    public void EncodePng_ShouldKeepTheWholePage_WhenThePngExceedsTheStreamAdapterBuffer()
    {
        const int width = 1650;
        const int height = 1275;
        const int noisyRows = 230;

        using var page = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        page.SetResolution(150f, 150f);

        var bounds = new Rectangle(0, 0, width, height);
        var data = page.LockBits(bounds, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

        try
        {
            var bytes = new byte[Math.Abs(data.Stride) * height];
            Array.Fill(bytes, (byte)255);

            uint state = 0x12345678u;
            var noiseLength = Math.Min(bytes.Length, Math.Abs(data.Stride) * noisyRows);

            for (var index = 0; index + 3 < noiseLength; index += 4)
            {
                state = (state * 1664525u) + 1013904223u;
                bytes[index] = (byte)(state >> 24);
                bytes[index + 1] = (byte)(state >> 16);
                bytes[index + 2] = (byte)(state >> 8);
                bytes[index + 3] = 255;
            }

            Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
        }
        finally
        {
            page.UnlockBits(data);
        }

        var bottomPixel = page.GetPixel(10, height - 1).ToArgb();

        using var encoded = Helper_PreviewPageImage.EncodePng(page);

        encoded.Length.Should().BeGreaterThan(131072, "this page outgrows the WinRT stream adapter's buffer");
        encoded.Position.Should().Be(0);

        using var decoded = new Bitmap(encoded);

        decoded.Width.Should().Be(width);
        decoded.Height.Should().Be(height);
        decoded
            .GetPixel(10, height - 1)
            .ToArgb()
            .Should()
            .Be(bottomPixel, "the whole sheet must survive encoding, not only the first buffer");
    }

    [Fact]
    public void Render_ShouldKeepTheContentWhereThePagePutIt_WhenThePageIsRasterised()
    {
        const int opaqueWhite = OpaqueWhite;

        using var page = Page(1100, 850, 100f);

        using (var graphics = Graphics.FromImage(page))
        using (var ink = new SolidBrush(Color.Black))
        {
            // A tenth of the way in, a fifth of the sheet wide: the same place the label draws its content.
            graphics.FillRectangle(ink, 110, 85, 220, 170);
        }

        using var image = Helper_PreviewPageImage.Render(page);

        // 150 dpi over 100 dpi pixels: every page pixel is one and a half image pixels.
        image
            .GetPixel(200, 150)
            .ToArgb()
            .Should()
            .NotBe(opaqueWhite, "the ink stayed inside its frame");
        image
            .GetPixel(150, 120)
            .ToArgb()
            .Should()
            .Be(opaqueWhite, "the paper before the frame is untouched");
        image
            .GetPixel(520, 400)
            .ToArgb()
            .Should()
            .Be(opaqueWhite, "the ink did not grow past the frame the page drew");
    }
}


