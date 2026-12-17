using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.RackLabel;

/// <summary>
/// The MTM rack label, built from the layout decoded out of <c>MTM Rack Label Ver. 1.1.lbl</c> with
/// the MTM logo added above the barcode.
/// </summary>
/// <remarks>
/// A 6 x 4 inch landscape tag carrying the company logo, a large Code 39 barcode of the rack location,
/// the location in large type underneath it, and an arrow either side. The original label measures
/// 152.4 x 101.6 mm and prints on the Zebra GC420d; the original counter incremented only the final
/// number of a range, which the page builds before calling this template.
/// </remarks>
public static class Label_RackLabelTemplate
{
    /// <summary>The label this template reproduces, as named in the label file.</summary>
    public const string LabelName = "MTM Rack Label Ver. 1.1";

    /// <summary>
    /// This label's stable key. It uses the shared mini-labels print type so its printer setup matches
    /// every other 6 x 4 inch label.
    /// </summary>
    public const string LabelKey = "RackLabel";

    /// <summary>The width of the tag, in millimetres.</summary>
    public const double PageWidthMillimeters = 152.4;

    /// <summary>The height of the tag, in millimetres.</summary>
    public const double PageHeightMillimeters = 101.6;

    /// <summary>The company logo the label draws at the top of the tag.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    private const double LocationCapHeightMillimeters = 17.0;

    private const double ArrowCapHeightMillimeters = 36.0;

    /// <summary>The 6 x 4 inch tag, landscape.</summary>
    public static Model_LabelPage Page { get; } =
        new(PageWidthMillimeters, PageHeightMillimeters);

    /// <summary>
    /// Builds the label for one rack location.
    /// </summary>
    /// <param name="content">The location to print.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted, which lets a caller render the label
    /// where that asset is not on disk.
    /// </param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(Model_RackLabelContent content, string? logoPath = null)
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;
        var location = Helper_RackLabelLocation.Normalize(content.Location);
        var arrow = Helper_RackLabelLocation.ArrowFor(location);

        var elements = new List<Model_LabelElement>
        {
            Image("Image1", 59.2, 3.0, 93.2, 20.8, logo),
            new Model_LabelBarcodeElement
            {
                Name = "Bar Code 1",
                LeftMillimeters = 16.5,
                TopMillimeters = 23.0,
                RightMillimeters = 135.9,
                BottomMillimeters = 71.0,
                Value = location,
                Symbology = Enum_LabelBarcodeSymbology.Code39,
            },
            Text(
                "HeaderText",
                16.5,
                73.0,
                135.9,
                95.0,
                LocationCapHeightMillimeters,
                Enum_LabelAlignment.Center,
                location,
                bold: true
            ),
            Text(
                "Text1",
                2.0,
                72.0,
                20.0,
                96.5,
                ArrowCapHeightMillimeters,
                Enum_LabelAlignment.Center,
                arrow
            ),
            Text(
                "Text2",
                132.4,
                72.0,
                150.4,
                96.5,
                ArrowCapHeightMillimeters,
                Enum_LabelAlignment.Center,
                arrow
            ),
        };

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    private static Model_LabelTextElement Text(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        double capHeightMillimeters,
        Enum_LabelAlignment alignment,
        string text,
        bool bold = false
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
            Text = text,
            Style = new Model_LabelTextStyle
            {
                FontFamily = "Arial",
                CapHeightMillimeters = capHeightMillimeters,
                Alignment = alignment,
                Bold = bold,
                Colour = Color.Black,
            },
        };

    private static Model_LabelImageElement Image(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        string imagePath
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
            ImagePath = imagePath,
        };
}
