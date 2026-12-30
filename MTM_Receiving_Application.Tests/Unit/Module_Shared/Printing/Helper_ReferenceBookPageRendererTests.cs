using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.CompilerServices;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

public sealed class Helper_ReferenceBookPageRendererTests
{
    [Fact]
    public void CreateOrientedBitmap_ShouldProduceTheExpectedPixels_ForEachExifOrientation()
    {
        using var source = QuadrantImage();

        AssertOriented(1, "RG/BY");
        AssertOriented(2, "GR/YB");
        AssertOriented(3, "YB/GR");
        AssertOriented(4, "BY/RG");
        AssertOriented(5, "RB/GY");
        AssertOriented(6, "BR/YG");
        AssertOriented(7, "YG/BR");
        AssertOriented(8, "GY/RB");

        void AssertOriented(int orientation, string expected)
        {
            using var oriented =
                Helper_ReferenceBookPageRenderer.CreateOrientedBitmap(source, orientation);

            oriented.Width.Should().Be(4);
            oriented.Height.Should().Be(4);
            var colors =
                $"{Initial(oriented.GetPixel(1, 1))}{Initial(oriented.GetPixel(3, 1))}/"
                + $"{Initial(oriented.GetPixel(1, 3))}{Initial(oriented.GetPixel(3, 3))}";
            colors.Should().Be(expected);
        }
    }

    [Fact]
    public void ReadExifOrientation_ShouldReadTheStoredProperty_WhenTheImageCarriesOne()
    {
        using var image = new Bitmap(4, 4);
        image.SetPropertyItem(OrientationProperty(6));

        Helper_ReferenceBookPageRenderer.ReadExifOrientation(image).Should().Be(6);
    }

    [Fact]
    public void RenderPageToPng_ShouldRotateThePhoto_WhenTheJpegCarriesExifOrientation()
    {
        using var source = QuadrantImage();
        source.SetPropertyItem(OrientationProperty(6));
        using var jpeg = new MemoryStream();
        source.Save(jpeg, ImageFormat.Jpeg);
        var imageBytes = jpeg.ToArray();

        using (var checkStream = new MemoryStream(imageBytes, writable: false))
        using (var checkImage = Image.FromStream(checkStream))
        {
            Helper_ReferenceBookPageRenderer.ReadExifOrientation(checkImage).Should().Be(6);
        }

        var page = new Model_PrintReferencePage(
            Enum_PrintReferencePageKind.Section,
            1,
            1,
            (Model_PrintReferenceElement[])[
                new(
                    Enum_PrintReferenceElementKind.Image,
                    new RectangleF(0f, 0f, 20f, 20f),
                    Image: imageBytes
                ),
            ]
        );

        var png = Helper_ReferenceBookPageRenderer.RenderPageToPng(page, 20f, 20f, 96);
        using var transformed = new Bitmap(new MemoryStream(png));
        var colors =
            $"{Initial(transformed.GetPixel(transformed.Width / 4, transformed.Height / 4))}"
            + $"{Initial(transformed.GetPixel(transformed.Width * 3 / 4, transformed.Height / 4))}/"
            + $"{Initial(transformed.GetPixel(transformed.Width / 4, transformed.Height * 3 / 4))}"
            + $"{Initial(transformed.GetPixel(transformed.Width * 3 / 4, transformed.Height * 3 / 4))}";

        colors.Should().Be("BR/YG");
    }

    [Fact]
    public void RenderPageToPng_ShouldCenterTheSectionNumberGlyph_WhenTheBadgeIsDrawn()
    {
        var book = new Model_PrintReferenceBook(
            "Reference Book",
            "December 28, 2026",
            "TEST-Operator",
            false,
            false,
            Logo: null,
            FallbackPhoto: null,
            (Model_PrintReferenceSection[])[
                new(
                    "Bags",
                    (Model_PrintReferenceCard[])[
                        new("TEST-BAG-001", "TEST-LOC", "Bags", [], null, false),
                    ]
                ),
            ]
        );
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            book.Title,
            "normal-print-paper",
            Blocks: (Model_PrintBlock[])[
                new(Enum_PrintBlockKind.ReferenceBook, ReferenceBook: book),
            ]
        );
        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            new Model_PrintOptions(),
            new RectangleF(4f, 4f, 271.4f, 207.9f),
            new SizeF(279.4f, 215.9f)
        );
        var png = Helper_ReferenceBookPageRenderer.RenderPageToPng(
            plan.Pages[0].Reference!,
            279.4f,
            215.9f,
            150
        );
        using var rendered = new Bitmap(new MemoryStream(png));
        var (square, glyph) = FindBadgeAndGlyph(rendered);

        var squareCenter = (square.Top + square.Bottom) / 2.0;
        var glyphCenter = (glyph.Top + glyph.Bottom) / 2.0;
        Math.Abs(glyphCenter - squareCenter).Should().BeLessThanOrEqualTo(1.0);
    }

    [Fact]
    public void ReadExifOrientation_ShouldDefaultToNormal_WhenTheImageHasNoProperty()
    {
        using var image = new Bitmap(4, 4);

        Helper_ReferenceBookPageRenderer.ReadExifOrientation(image).Should().Be(1);
    }

    private static Bitmap QuadrantImage()
    {
        var image = new Bitmap(4, 4);
        for (var y = 0; y < 4; y++)
        {
            for (var x = 0; x < 4; x++)
            {
                image.SetPixel(
                    x,
                    y,
                    (x < 2, y < 2) switch
                    {
                        (true, true) => Color.Red,
                        (false, true) => Color.Green,
                        (true, false) => Color.Blue,
                        _ => Color.Yellow,
                    }
                );
            }
        }

        return image;
    }

    private static PropertyItem OrientationProperty(ushort orientation)
    {
        var property = (PropertyItem)RuntimeHelpers.GetUninitializedObject(typeof(PropertyItem));
        property.Id = 0x0112;
        property.Type = 3;
        property.Len = 2;
        property.Value = BitConverter.GetBytes(orientation);
        return property;
    }

    private static (Rectangle Square, Rectangle Glyph) FindBadgeAndGlyph(Bitmap bitmap)
    {
        var squareLeft = bitmap.Width;
        var squareTop = bitmap.Height;
        var squareRight = 0;
        var squareBottom = 0;
        var glyphLeft = bitmap.Width;
        var glyphTop = bitmap.Height;
        var glyphRight = 0;
        var glyphBottom = 0;

        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var color = bitmap.GetPixel(x, y);

                if (
                    Math.Abs(color.R - 40) <= 12
                    && Math.Abs(color.G - 88) <= 12
                    && Math.Abs(color.B - 106) <= 12
                    && x < bitmap.Width / 4
                    && y < bitmap.Height / 3
                )
                {
                    squareLeft = Math.Min(squareLeft, x);
                    squareTop = Math.Min(squareTop, y);
                    squareRight = Math.Max(squareRight, x);
                    squareBottom = Math.Max(squareBottom, y);
                }
            }
        }

        for (var y = squareTop + 2; y <= squareBottom - 2; y++)
        {
            for (var x = squareLeft + 2; x <= squareRight - 2; x++)
            {
                var color = bitmap.GetPixel(x, y);

                if (color.R > 220 && color.G > 220 && color.B > 220)
                {
                    glyphLeft = Math.Min(glyphLeft, x);
                    glyphTop = Math.Min(glyphTop, y);
                    glyphRight = Math.Max(glyphRight, x);
                    glyphBottom = Math.Max(glyphBottom, y);
                }
            }
        }

        return (
            Rectangle.FromLTRB(squareLeft, squareTop, squareRight, squareBottom),
            Rectangle.FromLTRB(glyphLeft, glyphTop, glyphRight, glyphBottom)
        );
    }

    private static string Initial(Color color)
    {
        if (color.R > 200 && color.G < 80 && color.B < 80)
        {
            return "R";
        }

        if (color.G > 80 && color.R < 80 && color.B < 80)
        {
            return "G";
        }

        if (color.B > 200 && color.R < 80 && color.G < 80)
        {
            return "B";
        }

        return "Y";
    }
}
