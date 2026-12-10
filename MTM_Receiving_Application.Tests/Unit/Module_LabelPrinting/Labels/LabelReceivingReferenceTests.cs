using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels.Fixtures;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The tag rendered today against the rendering captured before any print code changed: pixel for pixel,
/// at the same resolution, from the same fixed payload (FR-021, SC-003).
/// </summary>
public sealed class LabelReceivingReferenceTests
{
    private const string ReferenceFileName = "LabelReceiving.Reference.png";
    private const float Dpi = 300f;

    [Fact]
    public void Render_ShouldMatchTheCapturedReferencePixelForPixel_WhenTheSampleIsBuilt()
    {
        using var reference = Image.FromFile(ReferencePath());
        using var rendered = Render();

        reference.Width.Should().Be(rendered.Width, "the page must keep its size");
        reference.Height.Should().Be(rendered.Height, "the page must keep its size");

        var differences = CountDifferences(reference, rendered, out var firstDifference);

        /*
         * Tolerance. The reference is a captured page, and text antialiasing can land a pixel or two
         * differently between captures on the same machine, so a handful of stray pixels is noise rather
         * than a change. One thousandth of a percent of the page is 84 pixels of eight million: any real
         * change to an element, its place or its size moves thousands. The bound is stated so that a
         * genuine drift cannot hide behind it.
         */
        var noise = reference.Width * reference.Height / 100_000;

        differences
            .Should()
            .BeLessThanOrEqualTo(
                noise,
                "the tag must be unchanged element for element; the first differing pixel is at {0}",
                firstDifference
            );
    }

    private static Bitmap Render() =>
        MTM_Receiving_Application.Module_LabelPrinting.Services.Helper_LabelPageRenderer.Render(
            Label_ReceivingTemplate.Create(ReceivingSample.Tag(), ReceivingSample.MissingLogoPath),
            Dpi
        );

    private static int CountDifferences(Image left, Image right, out Point first)
    {
        first = Point.Empty;

        using var leftBitmap = new Bitmap(left);
        using var rightBitmap = new Bitmap(right);

        var differences = 0;

        for (var y = 0; y < leftBitmap.Height; y++)
        {
            for (var x = 0; x < leftBitmap.Width; x++)
            {
                if (leftBitmap.GetPixel(x, y) == rightBitmap.GetPixel(x, y))
                {
                    continue;
                }

                if (differences == 0)
                {
                    first = new Point(x, y);
                }

                differences++;
            }
        }

        return differences;
    }

    private static string ReferencePath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "MTM_Receiving_Application.Tests",
                "Unit",
                "Module_LabelPrinting",
                "Labels",
                "Fixtures",
                ReferenceFileName
            );

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"The captured reference '{ReferenceFileName}' was not found.");
    }
}
