using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.Master;

/// <summary>
/// The master receiving label, rebuilt from the geometry and rules decoded out of
/// <c>Expo - Receiving Master Label App ver. 1.0.lbl</c>.
/// </summary>
/// <remarks>
/// An 11 x 8.5 inch landscape tag stating one part and one total quantity at a size readable across a
/// bay, with a bar code beside each value and the operator, PO and vendor recorded along the foot. Every
/// frame is the control's own frame from the label file in millimetres; every cap height is the height
/// the label's embedded preview showed, converted at that preview's scale.
/// <para>
/// Two things are declared rather than reproduced. The bar code named <c>Material Barcode</c> records
/// <c>GENFOAM3</c> where its value should be, which is the designer's sample rather than a field name, so
/// it encodes the part id — the same value the similarly named bar code encodes on the receiving label.
/// And the design's <c>WeldImage</c> is conditional: a welded coil gets a weld graphic from a network share
/// this application does not have, and everything else gets the company logo. The logo is what prints.
/// </para>
/// </remarks>
public static class Label_MasterTemplate
{
    /// <summary>The label this template reproduces, as named in the label file.</summary>
    public const string LabelName = "Expo - Receiving Master Label App ver. 1.0";

    /// <summary>This label's stable key, which keeps its print setup separate from the other labels'.</summary>
    public const string LabelKey = "Master";

    /// <summary>The revision stamp the label prints in its top-right corner.</summary>
    public const string Revision = "QF840-3-1 Rev. B.";

    private const string TitleText = "MASTER LABEL";
    private const string PartIdCaption = "Part ID";
    private const string QuantityCaption = "Quantity / Weight";
    private const string CreatedByCaption = "Created By:";

    /// <summary>The purchase order that names its vendor in the order rather than in a vendor record.</summary>
    private const string CustomerSuppliedPo = "Customer Supplied";

    /// <summary>The blue the title is set in.</summary>
    private static readonly Color s_titleColour = Color.FromArgb(1, 6, 248);

    /// <summary>The dark blue the revision stamp is set in.</summary>
    private static readonly Color s_revisionColour = Color.FromArgb(5, 12, 100);

    /// <summary>The red the operator's number is set in.</summary>
    private static readonly Color s_operatorColour = Color.FromArgb(219, 32, 4);

    /// <summary>The 11 x 8.5 inch sheet the label prints on, landscape.</summary>
    public static Model_LabelPage Page { get; } = new(279.4, 215.9);

    /// <summary>The company logo the label draws in both top corners.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    /// <summary>
    /// Cap heights in millimetres, converted from the pixel heights the label's own preview showed at
    /// 794 pixels for the 215.9 mm height of the sheet.
    /// </summary>
    private const double ValueCapHeightMillimeters = 24.75;

    private const double TitleCapHeightMillimeters = 15.77;

    private const double CaptionCapHeightMillimeters = 8.43;

    private const double FooterCapHeightMillimeters = 6.8;

    private const double OperatorCapHeightMillimeters = 14.41;

    private const double CreatedByCapHeightMillimeters = 8.7;

    private const double RevisionCapHeightMillimeters = 2.72;

    /// <summary>
    /// Builds the label for one master tag.
    /// </summary>
    /// <param name="content">The tag's values.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted, which lets a caller render the label
    /// where that asset is not on disk.
    /// </param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(
        Model_MasterLabelContent content,
        string? logoPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;
        var quantity = QuantityValue(content);

        var elements = new List<Model_LabelElement>
        {
            Image("Image1", 0.0, 12.7, 50.8, 38.1, logo),
            Image("WeldImage", 228.47, 12.6, 279.27, 38.0, logo),

            Text("RevisionNumberLabel", 140.41, 0.0, 279.27, 11.73, RevisionCapHeightMillimeters, Enum_LabelAlignment.Left, Revision, colour: s_revisionColour),
            Text("NormalLabelTagText", 50.01, 8.53, 227.68, 42.08, TitleCapHeightMillimeters, Enum_LabelAlignment.Left, TitleText, bold: true, underline: true, colour: s_titleColour),

            Text("MaterialIDLabel", 5.49, 51.79, 209.05, 62.31, CaptionCapHeightMillimeters, Enum_LabelAlignment.Left, PartIdCaption, underline: true),
            Text("Part ID", 5.49, 64.03, 209.05, 102.46, ValueCapHeightMillimeters, Enum_LabelAlignment.Left, content.PartId?.Trim() ?? string.Empty, bold: true),

            // Declared assumption: the design's own value for this bar code is a sample part type, not a
            // field name, so it encodes the part id the caption above it names.
            Barcode("Material Barcode", 216.76, 64.03, 266.45, 102.46, content.PartId?.Trim() ?? string.Empty),

            Text("Quantity/WeightLabel", 5.49, 117.5, 209.05, 128.02, CaptionCapHeightMillimeters, Enum_LabelAlignment.Left, QuantityCaption, underline: true),
            Text("Quantity", 5.49, 128.73, 209.05, 167.16, ValueCapHeightMillimeters, Enum_LabelAlignment.Left, quantity, bold: true),
            Barcode("Barcode2", 216.16, 128.75, 266.45, 167.18, quantity),

            Line("Line2", 0.0, 173.99, 279.4, 174.49),

            Text("Left1TextBox", 5.49, 175.34, 138.84, 188.04, FooterCapHeightMillimeters, Enum_LabelAlignment.Left, CreatedOnLine(content)),
            Text("Left2Textbox", 5.49, 188.04, 173.77, 200.74, FooterCapHeightMillimeters, Enum_LabelAlignment.Left, PoNumberLine(content)),
            Text("Text1", 172.69, 175.34, 272.13, 188.83, CreatedByCapHeightMillimeters, Enum_LabelAlignment.Left, CreatedByCaption, bold: true),
            Text("Right3TextBox", 172.7, 188.82, 272.14, 213.43, OperatorCapHeightMillimeters, Enum_LabelAlignment.Right, content.OperatorEmployeeNumber.ToString(CultureInfo.InvariantCulture), colour: s_operatorColour),
        };

        // A vendor the application does not know prints no line at all, rather than a dangling "Vendor:"
        // with nothing after it.
        var vendorLine = VendorLine(content);

        if (vendorLine.Length > 0)
        {
            elements.Add(
                Text("Right2TextBox", 5.48, 200.74, 173.76, 213.44, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, vendorLine)
            );
        }

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    /// <summary>The piece quantity rounded up, which is what the label's own expression prints.</summary>
    private static string QuantityValue(Model_MasterLabelContent content) =>
        Math.Ceiling(content.PieceQuantity).ToString("0", CultureInfo.InvariantCulture);

    private static string CreatedOnLine(Model_MasterLabelContent content) =>
        $"Label Created on: {content.WorkDate.ToString("M/d/yyyy", CultureInfo.InvariantCulture)}";

    /// <summary>
    /// The PO line, which supplies its own "PO-" unless the number is a customer-supplied or a return
    /// one, and leaves a blank number blank rather than prefixing it.
    /// </summary>
    private static string PoNumberLine(Model_MasterLabelContent content)
    {
        var po = content.PoNumber?.Trim() ?? string.Empty;

        if (po.Length == 0)
        {
            return "PO Number: ";
        }

        var filled =
            po.Contains("Return", StringComparison.OrdinalIgnoreCase)
            || po.Contains("PO-", StringComparison.OrdinalIgnoreCase)
                ? po
                : $"PO-{po}";

        return $"PO Number: {filled}";
    }

    /// <summary>
    /// The vendor line. The design reads it from a user-set customer field this application does not
    /// collect for a master label, and the Infor Visual part lookup does not expose a vendor either, so a
    /// caller passes what it knows and an empty value prints no line at all.
    /// </summary>
    /// <remarks>
    /// The one case the application can settle by itself is the design's own rule: a purchase order placed
    /// against <c>Customer Supplied</c> names the vendor in the order, so the line says so whatever else is
    /// known.
    /// </remarks>
    private static string VendorLine(Model_MasterLabelContent content)
    {
        if (
            string.Equals(
                content.PoNumber?.Trim(),
                CustomerSuppliedPo,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            return $"Vendor: {CustomerSuppliedPo}";
        }

        return string.IsNullOrWhiteSpace(content.VendorName)
            ? string.Empty
            : $"Vendor: {content.VendorName.Trim()}";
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
