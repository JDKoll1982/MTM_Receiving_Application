using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.ReceivingMini;

/// <summary>
/// The miniature receiving label, rebuilt from the geometry and rules decoded out of
/// <c>Expo - Mini RECV Label - App ver. 1.0.lbl</c>.
/// </summary>
/// <remarks>
/// A 6 x 4 inch landscape tag carrying the part type across the top, then weight, PO, lot, description,
/// and a bottom band of date, location, vendor, employee and the "of" counter. Every frame is the
/// control's own frame from the label file in millimetres; every cap height is the height the label's
/// embedded preview showed for that control, converted at that preview's scale.
/// <para>
/// Three lines of the original are declared rather than reproduced, because the label file does not
/// carry enough to build them. Each is recorded in the module change log and waits on the owner's
/// sign-off: <c>Text9</c>'s binding is assumed to be the part type, the revision stamp
/// (<c>QFCode - DONT DELETE</c>) is rotated a quarter turn which this renderer does not do, and
/// <c>RCKFormula</c>'s red warning border is not in the decoded record. The LABELVIEW path stays offered
/// until that sign-off exists.
/// </para>
/// </remarks>
public static class Label_ReceivingMiniTemplate
{
    /// <summary>The label this template reproduces, as named in the label file.</summary>
    public const string LabelName = "Expo - Mini RECV Label - App ver. 1.0";

    /// <summary>This label's stable key, which keeps its print setup separate from the main label's.</summary>
    public const string LabelKey = "ReceivingMini";

    /// <summary>The revision stamp the label prints a quarter turn down its right edge.</summary>
    public const string Revision = "QF840-3-2 Rev. A.";

    /// <summary>
    /// The colour of the box the design draws around the RCK25 warning, sampled from the label's own
    /// rendering because the decoded record carries no border properties.
    /// </summary>
    private static readonly Color s_warningBorderColour = Color.FromArgb(220, 20, 20);

    /// <summary>The thickness of that box, measured from the same rendering.</summary>
    private const double WarningBorderWidthMillimeters = 0.27;

    /// <summary>The text the RCK25 warning carries, exactly as the label's own expression spells it.</summary>
    public const string Rck25Warning = "This MUST be transfered to WC in Visual";

    /// <summary>The width of the tag, in millimetres.</summary>
    public const double PageWidthMillimeters = 152.4;

    /// <summary>The height of the tag, in millimetres.</summary>
    public const double PageHeightMillimeters = 101.6;

    /// <summary>The part whose tags carry the transfer warning instead of a quantity and heat.</summary>
    private const string Rck25PartId = "RCK25";

    /// <summary>The blue the label sets its caption band in.</summary>
    private static readonly Color s_captionColour = Color.FromArgb(85, 165, 235);

    /// <summary>The 6 x 4 inch tag, landscape.</summary>
    public static Model_LabelPage Page { get; } =
        new(PageWidthMillimeters, PageHeightMillimeters);

    /// <summary>The company logo the label draws at the foot of the tag.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    /// <summary>
    /// Cap heights in millimetres, converted from the pixel heights the label's own preview showed at
    /// 374 pixels for the 101.6 mm height of the tag.
    /// </summary>
    private const double TitleCapHeightMillimeters = 17.11;

    private const double CaptionCapHeightMillimeters = 2.72;

    private const double BodyCapHeightMillimeters = 5.43;

    private const double WarningCapHeightMillimeters = 28.8;

    /// <summary>The revision stamp's cap height, which fits the tag's right edge after the quarter turn.</summary>
    private const double RevisionCapHeightMillimeters = 18.2;

    /// <summary>
    /// Builds the label for one tag.
    /// </summary>
    /// <param name="content">The tag's values.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted, which lets a caller render the label
    /// where that asset is not on disk.
    /// </param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(
        Model_ReceivingLabelContent content,
        string? logoPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;
        var rck25 = IsRck25Part(content);

        var elements = new List<Model_LabelElement>
        {
            // Declared assumption: the label's own preview prints a part-type value across the top, and
            // the label file does not record where it comes from. The sibling receiving label prints the
            // same value in the same band, so this one prints it too, without the " Tag" suffix the
            // larger tag adds.
            Text("Text9", 6.405, 2.815, 139.755, 34.565, TitleCapHeightMillimeters, Enum_LabelAlignment.Center, PartTypeTitle(content)),

            Text("QuantityText", 3.1, 37.64, 149.3, 46.25, BodyCapHeightMillimeters, Enum_LabelAlignment.Left, QuantityLine(content, rck25), bold: true),
            Text("POText", 3.1, 49.3, 149.3, 57.91, BodyCapHeightMillimeters, Enum_LabelAlignment.Left, PoNumberLine(content, rck25), bold: true),
            Text("HeatText", 3.1, 60.96, 149.3, 69.57, BodyCapHeightMillimeters, Enum_LabelAlignment.Left, HeatLine(content, rck25), bold: true),

            // The warning's red box comes from the label's own rendering, because the decoded record
            // carries no border properties. Declared for the owner in the module change log.
            Text("RCKFormula", 3.1, 37.64, 149.3, 69.57, WarningCapHeightMillimeters, Enum_LabelAlignment.Left, rck25 ? Rck25Warning : string.Empty) with
            {
                BorderColour = rck25 ? s_warningBorderColour : null,
                BorderWidthMillimeters = WarningBorderWidthMillimeters,
            },
            Text("DescriptionText", 3.1, 72.62, 149.3, 81.23, BodyCapHeightMillimeters, Enum_LabelAlignment.Left, DescriptionLine(content), bold: true),
            Line("LowLine", 0.0, 82.55, 152.4, 83.05),

            Text("Text16", 1.27, 84.12, 58.55, 88.31, CaptionCapHeightMillimeters, Enum_LabelAlignment.Left, DateLine(content), colour: s_captionColour),
            Text("Text14", 1.26, 90.11, 58.54, 94.3, CaptionCapHeightMillimeters, Enum_LabelAlignment.Center, VendorLine(content), colour: s_captionColour),
            Text("Text13", 1.27, 96.14, 58.55, 100.33, CaptionCapHeightMillimeters, Enum_LabelAlignment.Left, PackageLine(content), colour: s_captionColour),
            Text("Text12", 63.21, 84.1, 120.49, 88.29, CaptionCapHeightMillimeters, Enum_LabelAlignment.Center, LocationLine(content), colour: s_captionColour),
            Text("Text11", 63.22, 90.09, 120.5, 94.28, CaptionCapHeightMillimeters, Enum_LabelAlignment.Left, EmployeeLine(content), colour: s_captionColour),
            Text("Text20", 63.22, 96.11, 120.5, 100.3, CaptionCapHeightMillimeters, Enum_LabelAlignment.Left, LabelNumberLine(content), colour: s_captionColour),

            // The revision stamp prints a quarter turn counter-clockwise down the tag's right edge, which
            // is how the label file records it. The parser's own thumbnail drew it unrotated and clipped
            // it at the sheet edge, so the thumbnail is not evidence of its printed appearance.
            Text("QFCode - DONT DELETE", 145.77, 2.82, 150.14, 22.56, RevisionCapHeightMillimeters, Enum_LabelAlignment.Left, Revision, colour: s_captionColour, underline: true) with
            {
                RotationDegrees = 90,
            },

            Image("Image1", 120.47, 84.1, 150.19, 100.31, logo),
        };

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    /// <summary>True when the tag belongs to the part whose tags carry the transfer warning.</summary>
    private static bool IsRck25Part(Model_ReceivingLabelContent content) =>
        string.Equals(content.PartId.Trim(), Rck25PartId, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The title band. A part with no type, the type "0" and the type "DEFAULT" all print nothing,
    /// because the label's own design-time value is a real type name rather than a placeholder.
    /// </summary>
    private static string PartTypeTitle(Model_ReceivingLabelContent content)
    {
        var partType = content.PartType?.Trim() ?? string.Empty;

        return partType.Length == 0
            || partType == "0"
            || string.Equals(partType, "DEFAULT", StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : partType;
    }

    /// <summary>
    /// "Weight:" for a part measured in pounds and "Quantity:" for everything else, so the tag says which
    /// of the two the number is. A tag carrying the transfer warning prints neither.
    /// </summary>
    private static string QuantityLine(Model_ReceivingLabelContent content, bool rck25)
    {
        if (rck25)
        {
            return string.Empty;
        }

        var caption = string.Equals(
            content.UnitOfMeasure?.Trim(),
            "LBS",
            StringComparison.OrdinalIgnoreCase
        )
            ? "Weight: "
            : "Quantity: ";

        return caption + content.Quantity.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The lot line, which a tag carrying the transfer warning leaves off.</summary>
    private static string HeatLine(Model_ReceivingLabelContent content, bool rck25) =>
        rck25
            ? string.Empty
            : $"Lot / Heat : {content.HeatLotNumber?.Trim() ?? string.Empty}";

    /// <summary>
    /// The PO line, which supplies its own "PO-" when the number lacks one. A tag carrying the transfer
    /// warning leaves this line off as well: the warning's box covers the quantity, PO and lot rows, and
    /// the label's own rendering shows only the warning inside it.
    /// </summary>
    private static string PoNumberLine(Model_ReceivingLabelContent content, bool rck25)
    {
        if (rck25)
        {
            return string.Empty;
        }

        var po = content.PoNumber?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(po))
        {
            return "PO Number: ";
        }

        var filled =
            po.Contains("PO-", StringComparison.OrdinalIgnoreCase) ? po : $"PO-{po}";

        return $"PO Number: {filled}";
    }

    private static string DescriptionLine(Model_ReceivingLabelContent content) =>
        string.IsNullOrWhiteSpace(content.PartDescription)
            ? string.Empty
            : $"Description: {content.PartDescription.Trim()}";

    private static string VendorLine(Model_ReceivingLabelContent content) =>
        string.IsNullOrWhiteSpace(content.VendorName)
            ? string.Empty
            : $"Vendor: {content.VendorName.Trim()}";

    /// <summary>The transaction date in the shape the label's own sample shows.</summary>
    private static string DateLine(Model_ReceivingLabelContent content) =>
        $"Date: {content.TransactionDate.ToString("M/d/yyyy", CultureInfo.InvariantCulture)}";

    private static string EmployeeLine(Model_ReceivingLabelContent content) =>
        $"Employee: {content.EmployeeNumber.ToString(CultureInfo.InvariantCulture)}";

    private static string LocationLine(Model_ReceivingLabelContent content) =>
        $"Location: {content.InitialLocation?.Trim() ?? string.Empty}";

    /// <summary>"Boxes: 27 (1250.00 LBS Each)", which is what the tag says a package of this part holds.</summary>
    private static string PackageLine(Model_ReceivingLabelContent content) =>
        $"{content.PackageTypeName?.Trim() ?? string.Empty}: "
        + $"{content.PackagesPerLoad.ToString(CultureInfo.InvariantCulture)} "
        + $"({content.WeightPerPackage.ToString("0.00", CultureInfo.InvariantCulture)} "
        + $"{content.UnitOfMeasure?.Trim() ?? string.Empty} Each)";

    /// <summary>The "x of y" counter falls back to a single tag when the sequence is unknown.</summary>
    private static string LabelNumberLine(Model_ReceivingLabelContent content) =>
        content.SkidSequence <= 0 || content.SkidTotal <= 0
            ? "Label Number: 1 of 1"
            : $"Label Number: {content.SkidSequence} of {content.SkidTotal}";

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
}
