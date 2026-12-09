using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels.Fixtures;

/// <summary>
/// The reference-band technique the label fixtures share: crop one band out of the designer's own
/// rendering, crop the same band out of ours, and compare where the ink sits inside each as fractions of
/// the frame. Fractions make the comparison independent of the two images' resolutions, and comparing ink
/// rather than glyphs means a band whose text comes from a declared assumption can still be checked for
/// its size and its centring (FR-074).
/// </summary>
public static class LabelReferenceBand
{
    /// <summary>The folder the crops are stored in, relative to the repository root.</summary>
    public const string FixtureFolder =
        "MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/Fixtures";

    /// <summary>The resolution a band is rendered at, matching the designer's own preview scale.</summary>
    public const float ThumbnailDpi = 93.7f;

    /// <summary>
    /// Crops a fixed rectangle of the sheet, in millimetres, out of a page this application rendered.
    /// </summary>
    /// <remarks>
    /// The rectangle is given rather than read from an element on purpose: a crop that followed the element
    /// would move with it, and a band drawn in the wrong place would still fill its own frame. Passing the
    /// decoded rectangle means a moved, resized or misaligned control shows up as ink where the design has
    /// none.
    /// </remarks>
    /// <param name="layout">The layout to render.</param>
    /// <param name="region">The rectangle to crop, in millimetres from the sheet's corner.</param>
    /// <returns>The cropped band.</returns>
    public static Bitmap CropRenderedAt(Model_LabelLayout layout, RectangleF region)
    {
        ArgumentNullException.ThrowIfNull(layout);

        using var page = Helper_LabelPageRenderer.Render(layout, ThumbnailDpi);

        return Crop(page, region, ThumbnailDpi / 25.4f);
    }

    /// <summary>
    /// Crops one element's frame out of a page this application rendered.
    /// </summary>
    /// <param name="layout">The layout to render.</param>
    /// <param name="element">The element whose frame is the crop.</param>
    /// <returns>The cropped band.</returns>
    public static Bitmap CropRendered(Model_LabelLayout layout, Model_LabelElement element)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(element);

        return CropRenderedAt(layout, FrameOf(element));
    }

    /// <summary>
    /// Crops the same fixed rectangle out of the designer's own rendering of the label, which is a raster
    /// of the whole sheet at its own scale.
    /// </summary>
    /// <param name="layout">The layout, for the sheet's size.</param>
    /// <param name="region">The rectangle to crop, in millimetres from the sheet's corner.</param>
    /// <param name="designerPreview">The designer's rendering of the whole sheet.</param>
    /// <returns>The cropped band.</returns>
    public static Bitmap CropDesigner(
        Model_LabelLayout layout,
        RectangleF region,
        string designerPreview
    )
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentException.ThrowIfNullOrWhiteSpace(designerPreview);

        using var sheet = Image.FromFile(designerPreview);
        using var page = new Bitmap(sheet);

        // The designer's raster is the whole sheet, so its own pixels-per-millimetre converts the
        // rectangle into its pixels.
        return Crop(page, region, sheet.Width / (float)layout.Page.WidthMillimeters);
    }

    /// <summary>
    /// Where the ink sits inside an image, as fractions of its height and width.
    /// </summary>
    /// <param name="image">The band to measure.</param>
    /// <returns>The top, bottom and horizontal centre of the ink.</returns>
    public static (double Top, double Bottom, double Centre) InkProfile(Bitmap image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var rows = new List<int>();
        var columns = new List<int>();

        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                if (!IsInk(image.GetPixel(x, y)))
                {
                    continue;
                }

                rows.Add(y);
                columns.Add(x);
            }
        }

        if (rows.Count == 0)
        {
            return (0, 0, 0);
        }

        return (
            rows.Min() / (double)image.Height,
            rows.Max() / (double)image.Height,
            (columns.Min() + columns.Max()) / 2.0 / image.Width
        );
    }

    /// <summary>The fraction of an image's pixels that carry ink, so an empty band can be told from a full one.</summary>
    /// <param name="image">The band to measure.</param>
    /// <returns>The fraction between 0 and 1.</returns>
    public static double InkCoverage(Bitmap image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var inked = 0;

        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                if (IsInk(image.GetPixel(x, y)))
                {
                    inked++;
                }
            }
        }

        return inked / (double)Math.Max(1, image.Width * image.Height);
    }

    /// <summary>Loads one stored crop from the fixtures folder, walking up from the test output.</summary>
    /// <param name="fileName">The crop's file name.</param>
    /// <returns>Its pixels, as a fresh bitmap.</returns>
    /// <exception cref="FileNotFoundException">The crop is not in the fixtures folder.</exception>
    public static Bitmap Reference(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var path = Path.Combine(SourceFixturesPath(), fileName);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"The designer's band crop '{fileName}' was not found under {FixtureFolder}."
            );
        }

        using var image = Image.FromFile(path);
        return new Bitmap(image);
    }

    /// <summary>Saves a crop into the fixtures folder in the source tree, so it is committed with the test.</summary>
    /// <param name="image">The crop to write.</param>
    /// <param name="fileName">The name to write it under.</param>
    /// <returns>The path it was written to.</returns>
    public static string SaveFixture(Bitmap image, string fileName)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var path = Path.Combine(SourceFixturesPath(), fileName);
        image.Save(path, System.Drawing.Imaging.ImageFormat.Png);

        return path;
    }

    /// <summary>The designer's rendering of one label, found in the decode folder.</summary>
    /// <param name="labelFolder">The decode folder's name, which is the label's own name.</param>
    /// <returns>The path to its <c>preview.png</c>.</returns>
    public static string DesignerPreview(string labelFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(labelFolder);

        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "docs",
                "labelview",
                "decryption_notes",
                labelFolder,
                $"{labelFolder}.preview.png"
            );

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"The designer's rendering for '{labelFolder}' was not found in docs/labelview/decryption_notes."
        );
    }

    private static string SourceFixturesPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var project = Path.Combine(
                directory.FullName,
                "MTM_Receiving_Application.Tests",
                "MTM_Receiving_Application.Tests.csproj"
            );

            if (File.Exists(project))
            {
                return Path.Combine(
                    directory.FullName,
                    "MTM_Receiving_Application.Tests",
                    "Unit",
                    "Module_LabelPrinting",
                    "Labels",
                    "Fixtures"
                );
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            $"The fixtures folder was not found under {FixtureFolder}."
        );
    }

    private static Bitmap Crop(
        Bitmap page,
        Model_LabelElement element,
        float pixelsPerMillimeter
    ) => Crop(page, FrameOf(element), pixelsPerMillimeter);

    private static Bitmap Crop(Bitmap page, RectangleF region, float pixelsPerMillimeter)
    {
        var rectangle = new Rectangle(
            (int)Math.Round(region.X * pixelsPerMillimeter),
            (int)Math.Round(region.Y * pixelsPerMillimeter),
            Math.Max(1, (int)Math.Round(region.Width * pixelsPerMillimeter)),
            Math.Max(1, (int)Math.Round(region.Height * pixelsPerMillimeter))
        );

        rectangle.Intersect(new Rectangle(0, 0, page.Width, page.Height));

        return page.Clone(rectangle, page.PixelFormat);
    }

    private static RectangleF FrameOf(Model_LabelElement element) =>
        new(
            (float)element.LeftMillimeters,
            (float)element.TopMillimeters,
            (float)element.WidthMillimeters,
            (float)element.HeightMillimeters
        );

    private static bool IsInk(Color colour) => colour.R < 160 || colour.G < 160 || colour.B < 160;
}
