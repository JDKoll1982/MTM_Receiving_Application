using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.DunnageMini;

/// <summary>
/// The miniature dunnage tag, rebuilt from the geometry and rules decoded out of
/// <c>Expo - Mini Dunnage Label App ver 1.0.lbl</c>.
/// </summary>
/// <remarks>
/// A 6 x 4 inch landscape tag for a dunnage load: the part across the top, its custom contents lines, the
/// inventory status, and the location, quantity and operator along the foot. Every frame is the control's
/// own frame from the label file in millimetres.
/// <para>
/// The user-defined lines follow the same bindings as the full dunnage tag, including the cross references:
/// the first line prints <b>slot 2</b> and the second prints <b>slot 4</b>. The third line binds
/// <c>udc_string_3</c>, which the label file carries no definition for, so it prints the third slot under the
/// same suppression rules. The third and fourth lines have no cap height in the decode — the parser found no
/// ink for them — while the design's own rendering shows them larger than the first two, so they are set
/// larger and that measurement is declared rather than read.
/// </para>
/// </remarks>
public static class Label_DunnageMiniTemplate
{
    /// <summary>The label this template reproduces, as named in the label file.</summary>
    public const string LabelName = "Expo - Mini Dunnage Label App ver 1.0";

    /// <summary>This label's stable key.</summary>
    public const string LabelKey = "DunnageMini";

    /// <summary>The caption above the contents lines.</summary>
    public const string ContentsCaption = "Package Contents";

    /// <summary>The 6 x 4 inch tag, landscape.</summary>
    public static Model_LabelPage Page { get; } = new(152.4, 101.6);

    /// <summary>The company logo the label draws in both top corners.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    /// <summary>
    /// Cap heights in millimetres, converted from the pixel heights the label's own preview showed at
    /// 374 pixels for the 101.6 mm height of the tag.
    /// </summary>
    private const double HeaderCapHeightMillimeters = 5.98;

    private const double ContentsCaptionCapHeightMillimeters = 4.08;

    private const double UdcCapHeightMillimeters = 5.16;

    /// <summary>
    /// The third and fourth contents lines, which the decode leaves unmeasured while the design's own
    /// rendering draws them larger. The value fills their row without overflowing it.
    /// </summary>
    private const double LargeUdcCapHeightMillimeters = 8.0;

    private const double StatusCapHeightMillimeters = 3.53;

    private const double FooterCapHeightMillimeters = 2.99;

    private const double QuantityCapHeightMillimeters = 5.98;

    /// <summary>
    /// Builds the tag for one load.
    /// </summary>
    /// <param name="content">The load's values.</param>
    /// <param name="logoPath">The company logo to draw; the deployed asset when omitted.</param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(
        Model_DunnageLabelContent content,
        string? logoPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;

        var elements = new List<Model_LabelElement>
        {
            Image("Image2", 3.2, 5.08, 27.58, 17.78, logo),
            Image("Image1", 125.12, 5.08, 149.5, 17.78, logo),
            Text("HeaderText", 27.58, 2.54, 125.12, 20.32, HeaderCapHeightMillimeters, Enum_LabelAlignment.Center, Dunnage.Label_DunnageTemplate.HeaderText(content), bold: true),
            Line("Line1", 0.0, 22.86, 152.4, 23.36),

            Text("Dunnage Specs Textbox", 0.0, 23.37, 152.4, 30.48, ContentsCaptionCapHeightMillimeters, Enum_LabelAlignment.Center, ContentsCaption),
            Line("Line3", 0.0, 30.48, 152.4, 30.98),

            // The label's own bindings, which cross-reference the slots they print.
            Text("UDC1 Textbox", 6.35, 33.12, 149.5, 41.35, UdcCapHeightMillimeters, Enum_LabelAlignment.Left, Dunnage.Label_DunnageTemplate.UdcLine(content, slot: 2), bold: true),
            Text("ODC2 Textbox", 6.35, 43.66, 149.5, 51.89, UdcCapHeightMillimeters, Enum_LabelAlignment.Left, Dunnage.Label_DunnageTemplate.UdcLine(content, slot: 4), bold: true),
            Text("ODC3 Textbox", 6.35, 54.2, 149.5, 62.43, LargeUdcCapHeightMillimeters, Enum_LabelAlignment.Left, Dunnage.Label_DunnageTemplate.UdcLine(content, slot: 3)),
            Text("ODC4 Textbox", 6.35, 64.77, 149.5, 73.0, LargeUdcCapHeightMillimeters, Enum_LabelAlignment.Left, Dunnage.Label_DunnageTemplate.WalledLine(content)),

            Line("Line4", 0.0, 74.35, 152.4, 74.85),

            // The two status lines share one frame and are mutually exclusive.
            Text("Text4", 0.0, 74.57, 152.4, 82.8, StatusCapHeightMillimeters, Enum_LabelAlignment.Center, Dunnage.Label_DunnageTemplate.InventoriedStatusLine(content)),
            Text("Text5", 0.0, 74.57, 152.4, 82.8, StatusCapHeightMillimeters, Enum_LabelAlignment.Center, Dunnage.Label_DunnageTemplate.NotInventoriedStatusLine(content)),
            Line("Line2", 0.0, 82.55, 152.4, 83.05),

            Text("Location Textbox", 5.08, 84.53, 75.31, 89.33, FooterCapHeightMillimeters, Enum_LabelAlignment.Left, LocationLine(content)),
            Text("Quantity Textbox", 5.08, 89.33, 75.31, 98.93, QuantityCapHeightMillimeters, Enum_LabelAlignment.Left, QuantityLine(content), bold: true),
            Text("Employee Textbox", 78.23, 84.53, 148.46, 89.33, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, EmployeeLine(content)),
            Text("Date Textbox", 78.23, 89.33, 148.46, 94.13, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, DateLine(content)),
            Text("Label Number Textbox", 78.23, 94.13, 148.46, 98.93, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, LabelNumberLine(content)),
        };

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    private static string LocationLine(Model_DunnageLabelContent content) =>
        $"Location: {content.Location?.Trim() ?? string.Empty}";

    /// <summary>"Gallons: 55", with the quantity rounded up the way the label's own expression rounds it.</summary>
    private static string QuantityLine(Model_DunnageLabelContent content) =>
        $"{content.QuantityTypeName?.Trim() ?? string.Empty}: "
        + Math.Ceiling(content.Quantity).ToString("0", CultureInfo.InvariantCulture);

    private static string EmployeeLine(Model_DunnageLabelContent content) =>
        $"Tag Created By: {content.EmployeeNumber.ToString(CultureInfo.InvariantCulture)}";

    private static string DateLine(Model_DunnageLabelContent content) =>
        $"Date: {content.CreatedAt.ToString("M/d/yyyy h:mm:ss tt", CultureInfo.InvariantCulture)}";

    /// <summary>The "x of y" counter falls back to a single tag when the run size is unknown.</summary>
    private static string LabelNumberLine(Model_DunnageLabelContent content) =>
        content.LabelSequence <= 0 || content.LabelTotal <= 0
            ? "Label: 1 of 1"
            : $"Label: {content.LabelSequence} of {content.LabelTotal}";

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
                CapHeightMillimeters = capHeightMillimeters,
                Alignment = alignment,
                Bold = bold,
                Colour = Color.Black,
            },
        };

    private static Model_LabelLineElement Line(
        string name,
        double left,
        double top,
        double right,
        double bottom
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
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
