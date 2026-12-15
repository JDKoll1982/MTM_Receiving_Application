using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.Volvo;

/// <summary>
/// The Volvo tag, rebuilt from the geometry and rules decoded out of
/// <c>Expo - Volvo Label App ver 1.1.lbl</c>.
/// </summary>
/// <remarks>
/// An 11 x 8.5 inch landscape tag: the company name and the tag's own caption across the top between the
/// logo, the dunnage id at reading size with its bar code beside it, the quantity the same way, and a ruled
/// foot carrying the description, the date, the operator's number in the design's red and the label's place
/// in the shipment. Every frame is the control's own frame from the label file in millimetres; every cap
/// height is the height the label's embedded preview showed, converted at that preview's scale of 796 pixels
/// for the sheet's 215.9 mm.
/// <para>
/// Three things are declared rather than copied from the decoded record. <c>NormalLabel</c> records no
/// binding and the designer's own preview prints the company name between the logos, so that line is that
/// name as a literal. Seven text controls are centred where the decode records left or right alignment —
/// the company line, the tag caption, both captions and their values, and the label number line — because
/// the preview centres them. And the two bar codes are Code 128, the application's symbology, because the
/// decode does not record one. <c>LabelCatalog</c> carries these as owner sign-off items.
/// </para>
/// </remarks>
public static class Label_VolvoTemplate
{
    /// <summary>The label this template reproduces, as named in the label file.</summary>
    public const string LabelName = "Expo - Volvo Label App ver 1.1";

    /// <summary>This label's stable key, which keeps its print setup separate from the other labels'.</summary>
    public const string LabelKey = "Volvo";

    /// <summary>The revision stamp the label prints in its top-right corner.</summary>
    public const string Revision = "QF840-3-1 Rev. B.";

    private const string CompanyName = "Manitowoc Tool and Manufacturing";
    private const string PartTypeCaption = "V-EMB Tag";
    private const string PartIdCaption = "Dunnage ID";
    private const string QuantityCaption = "Quantity";

    /// <summary>The word the label's own expression prints in place of a blank part number.</summary>
    private const string EmptyPartText = "Empty";

    /// <summary>The red the operator's number is set in, sampled from the design's rendering.</summary>
    private static readonly Color s_operatorColour = Color.FromArgb(209, 44, 7);

    /// <summary>The 11 x 8.5 inch sheet the label prints on, landscape.</summary>
    public static Model_LabelPage Page { get; } = new(279.4, 215.9);

    /// <summary>The company logo the label draws in both top corners.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    /// <summary>
    /// Cap heights in millimetres, converted from the pixel heights the label's own preview showed at
    /// 796 pixels for the 215.9 mm height of the sheet.
    /// </summary>
    private const double CompanyNameCapHeightMillimeters = 8.14;

    private const double PartTypeCapHeightMillimeters = 8.68;

    private const double CaptionCapHeightMillimeters = 8.41;

    private const double ValueCapHeightMillimeters = 26.85;

    private const double QuantityCaptionCapHeightMillimeters = 8.14;

    private const double QuantityCapHeightMillimeters = 27.67;

    private const double RevisionCapHeightMillimeters = 2.71;

    private const double FooterCapHeightMillimeters = 6.51;

    /// <summary>
    /// Builds the label for one Volvo tag.
    /// </summary>
    /// <param name="content">The tag's values.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted, which lets a caller render the label
    /// where that asset is not on disk.
    /// </param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(
        Model_VolvoLabelContent content,
        string? logoPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;
        var part = PartValue(content);
        var quantity = content.Quantity.ToString(CultureInfo.InvariantCulture);

        var elements = new List<Model_LabelElement>
        {
            Image("Image1", 0.0, 12.7, 50.8, 38.1, logo),
            Image("Image2", 228.47, 12.7, 279.27, 38.1, logo),

            // The preview prints the company name between the logos; the file records no binding for this
            // control, so the designer's own rendering is the evidence for the literal.
            Text("NormalLabel", 50.8, 11.84, 228.47, 25.4, CompanyNameCapHeightMillimeters, Enum_LabelAlignment.Center, CompanyName),
            Text("PartTypeTextbox", 50.01, 25.4, 227.68, 38.96, PartTypeCapHeightMillimeters, Enum_LabelAlignment.Center, PartTypeCaption),
            Text("RevisionNumberLabel", 241.96, 3.4, 273.92, 7.59, RevisionCapHeightMillimeters, Enum_LabelAlignment.Left, Revision),

            // The preview centres both captions and their values even though the decode records left
            // alignment for all four; the picture wins, as it does for the header and label number line.
            Text("MaterialIDLabel", 5.44, 45.42, 209.0, 55.94, CaptionCapHeightMillimeters, Enum_LabelAlignment.Center, PartIdCaption, underline: true),
            Text("Part ID", 5.44, 59.74, 209.0, 101.65, ValueCapHeightMillimeters, Enum_LabelAlignment.Center, part, bold: true),
            Barcode("Material Barcode", 211.42, 57.05, 266.45, 98.95, part),

            Text("Quantity/WeightLabel", 5.44, 105.46, 209.0, 115.98, QuantityCaptionCapHeightMillimeters, Enum_LabelAlignment.Center, QuantityCaption, underline: true),
            Text("Quantity", 5.44, 119.84, 209.0, 161.75, QuantityCapHeightMillimeters, Enum_LabelAlignment.Center, quantity, bold: true),
            Barcode("Barcode2", 216.84, 119.84, 266.45, 161.74, quantity),

            Line("Line2", 0.0, 173.99, 279.4, 174.49),

            Text("Description", 2.57, 176.45, 272.11, 188.92, FooterCapHeightMillimeters, Enum_LabelAlignment.Left, DescriptionLine(content)),
            Text("Left1TextBox", 2.57, 189.84, 135.92, 202.31, FooterCapHeightMillimeters, Enum_LabelAlignment.Left, DateLine(content)),
            Text("Right3TextBox", 170.64, 189.84, 272.11, 202.31, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, ReceivedByLine(content), colour: s_operatorColour),

            // The preview centres this line although the decode records right alignment.
            Text("Text1", 2.57, 200.99, 272.11, 213.46, FooterCapHeightMillimeters, Enum_LabelAlignment.Center, LabelNumberLine(content)),
        };

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    /// <summary>The part, or the word the label's own expression substitutes for a blank one.</summary>
    private static string PartValue(Model_VolvoLabelContent content) =>
        string.IsNullOrEmpty(content.PartNumber) ? EmptyPartText : content.PartNumber;

    /// <summary>
    /// The label's date line. The decoded <c>DateFormula</c> reads the row's own timestamp and falls back
    /// to the Date variable, which the preview renders as today's date in <c>MM/dd/yyyy</c> form.
    /// </summary>
    private static string DateLine(Model_VolvoLabelContent content) =>
        content.CreatedAt is { } createdAt
            ? $"Date: {createdAt.ToString("M/d/yyyy h:mm:ss tt", CultureInfo.InvariantCulture)}"
            : $"Date: {DateTime.Today.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)}";

    private static string DescriptionLine(Model_VolvoLabelContent content) =>
        $"Description: {content.PartDescription ?? string.Empty}";

    private static string ReceivedByLine(Model_VolvoLabelContent content) =>
        $"Received By: {content.EmployeeNumber.ToString(CultureInfo.InvariantCulture)}";

    private static string LabelNumberLine(Model_VolvoLabelContent content) =>
        $"Label Number: {content.SkidNumber.ToString(CultureInfo.InvariantCulture)} of {content.TotalSkids.ToString(CultureInfo.InvariantCulture)}";

    private static Model_LabelTextElement Text(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        double capHeightMillimeters,
        Enum_LabelAlignment alignment,
        string text,
        bool bold = false,
        bool underline = false,
        Color? colour = null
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
                Underlined = underline,
                Colour = colour ?? Color.Black,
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

    private static Model_LabelBarcodeElement Barcode(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        string value
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
            Value = value,
            Symbology = Enum_LabelBarcodeSymbology.Code128,
        };
}
