using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;

/// <summary>
/// The main receiving label, rebuilt from the geometry and rules decoded out of
/// <c>Expo - Receiving Label App ver 1.1.lbl</c>.
/// </summary>
/// <remarks>
/// Every frame below is the control's own frame from the label file, in millimetres, and every cap
/// height is the height the label's embedded preview showed for that control. The text each control
/// prints follows the label's own expressions, so a tag printed here carries the same words a tag
/// printed from LABELVIEW does. The label file is not read at run time: this type is the label.
/// </remarks>
public static class Label_ReceivingTemplate
{
    /// <summary>The label this template reproduces, as named in the label file.</summary>
    public const string LabelName = "Expo - Receiving Label App ver 1.1";

    /// <summary>
    /// This label's stable key, used to keep its print setup — printer, tray and copies — separate from
    /// the mini receiving label's.
    /// </summary>
    public const string LabelKey = "Receiving";

    private const string Revision = "QF840-3-1 Rev. B.";
    private const string StandardIdCaption = "Standard ID";
    private const string QuantityCaption = "Quantity / Weight";
    private const double ReprintBannerCapHeightMillimeters = 2.5;

    /// <summary>The tag's own red, used by the "Label Created By" line.</summary>
    private static readonly Color s_createdByColour = Color.FromArgb(0, 84, 166);

    private static readonly Color s_reprintBannerColour = Color.Red;

    /// <summary>
    /// Where the lot marking lands, in millimetres from the sheet's corner: the blank gutter the tag's
    /// artwork leaves to the left of the Standard ID block. Taken from a printed tag the receiving room
    /// marked, so the circle sits where theirs does.
    /// </summary>
    private const double LotMarkCentreXMillimeters = 33.3;

    private const double LotMarkCentreYMillimeters = 108.1;

    private const double LotMarkDiameterMillimeters = 1.975 * 25.4;

    /// <summary>
    /// The marked layout's column: the ID and quantity block starts to the right of the marking gutter.
    /// These are the design's narrow controls, which its own expression shows when a part needs its lot
    /// marking.
    /// </summary>
    private const double NarrowColumnLeftMillimeters = 56.6;

    /// <summary>The marked layout's column right edge; the block still ends where the wide block does.</summary>
    private const double NarrowColumnRightMillimeters = 209.0;

    /// <summary>How a tag that must be welded swaps its right-hand logo.</summary>
    private const double RightGutterCentreXMillimeters = 253.9;

    /// <summary>The weld graphic's own frame in the right gutter, sized so the artwork keeps its shape.</summary>
    private const double WeldImageTopMillimeters = 12.6;

    private const double WeldImageHeightMillimeters = 25.4;

    /// <summary>
    /// The width-to-height ratio of <c>Assets/Weld.png</c> (219 x 208 pixels). The renderer stretches an
    /// image to its frame, so the frame carries the ratio and the welder is not widened into the logo's shape.
    /// </summary>
    private const double WeldImageAspectRatio = 219d / 208d;

    private const string WeldCaption = "Requires Welding";

    /// <summary>
    /// The empty tick box under the weld notice, which the handler ticks once the coil has been welded.
    /// </summary>
    private const double WeldCheckBoxSizeMillimeters = 6.4;

    private const double WeldCheckBoxTopMillimeters = 45.8;

    private const double WeldCheckBoxLineWidthMillimeters = 0.35;

    /// <summary>Where the notice's own text starts, under the welder.</summary>
    private const double WeldCaptionTopMillimeters = 38.2;

    private const double WeldCaptionBottomMillimeters = 44.9;

    private static double WeldImageWidthMillimeters =>
        WeldImageHeightMillimeters * WeldImageAspectRatio;

    private static double WeldImageLeftMillimeters =>
        RightGutterCentreXMillimeters - (WeldImageWidthMillimeters / 2d);

    private static double WeldImageRightMillimeters =>
        RightGutterCentreXMillimeters + (WeldImageWidthMillimeters / 2d);

    private static double WeldImageBottomMillimeters =>
        WeldImageTopMillimeters + WeldImageHeightMillimeters;

    /// <summary>The 11 x 8.5 inch sheet the label prints on, landscape.</summary>
    public static Model_LabelPage Page { get; } = new(279.4, 215.9);

    /// <summary>The company logo the label draws in its left and right gutters.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    /// <summary>
    /// The welder the label draws in its right gutter in place of the logo when the part must be welded.
    /// </summary>
    public static string WeldImagePath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "Weld.png");

    /// <summary>
    /// Builds the label for one tag.
    /// </summary>
    /// <param name="content">The tag's values.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted, which lets a caller render the label
    /// where that asset is not on disk.
    /// </param>
    /// <param name="weldImagePath">
    /// The welder to draw in the right gutter for a tag that must be welded; the deployed asset when omitted.
    /// </param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(
        Model_ReceivingLabelContent content,
        string? logoPath = null,
        string? weldImagePath = null
    )
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;
        var weld = weldImagePath ?? WeldImagePath;

        // The label has two layouts for the ID block. A tag that needs its lot marking uses the narrow
        // set, which starts to the right of the marking gutter; every other tag uses the wide set, which
        // runs the full width of the tag. Drawing the wide set under a marking is what put the circle
        // over the part number.
        var marked = content.HasLotMark;
        var idLeft = marked ? NarrowColumnLeftMillimeters : 5.5;
        var idRight = marked ? NarrowColumnRightMillimeters : 209.1;
        var partIdLeft = marked ? NarrowColumnLeftMillimeters : 5.7;
        var partIdRight = marked ? NarrowColumnRightMillimeters : 209.2;
        var quantityLeft = marked ? NarrowColumnLeftMillimeters : 5.4;
        var quantityRight = marked ? NarrowColumnRightMillimeters : 209.0;

        var elements = new List<Model_LabelElement>
        {
            Image("LeftLogo", 0.0, 12.7, 50.8, 38.1, logo),

            // The right gutter is the label's weld notice: a coil that must be welded carries the welder
            // there instead of the logo, which is the swap the design made with its WeldCheck expression.
            content.RequiresWeld
                ? Image("WeldImage", WeldImageLeftMillimeters, WeldImageTopMillimeters, WeldImageRightMillimeters, WeldImageBottomMillimeters, weld)
                : Image("RightLogo", 228.5, 12.6, 279.3, 38.0, logo),
            Text("RevisionNumberLabel", 140.4, 0.0, 279.3, 11.7, 2.71, Enum_LabelAlignment.Right, Revision),
            Text("NormalLabelHeader", 50.4, 11.7, 228.1, 25.3, 8.14, Enum_LabelAlignment.Center, CompanyHeader()),
            Text("NormalLabelTagText", 50.4, 25.3, 228.1, 38.9, 8.68, Enum_LabelAlignment.Center, TagTitle(content)),
            Text("MaterialIDLabel", idLeft, 45.4, idRight, 55.9, 8.41, Enum_LabelAlignment.Center, PartIdCaption(content), underline: true),
            Text("Part ID", partIdLeft, 61.5, partIdRight, 92.0, 19.53, Enum_LabelAlignment.Center, content.PartId, bold: true),

            // The bar code sits beside the value it encodes, so it is drawn before the captions that
            // follow it on the sheet.
            Barcode("Material Barcode", 217.4, 64.1, 266.4, 91.9, content.PartId),
            Text("Quantity/WeightLabel", quantityLeft, 97.4, quantityRight, 108.0, 8.41, Enum_LabelAlignment.Center, QuantityCaption, underline: true),
            Text("Quantity", quantityLeft, 113.5, quantityRight, 143.9, 19.53, Enum_LabelAlignment.Center, QuantityValue(content), bold: true),
            Barcode("Barcode2", 218.0, 116.8, 266.4, 143.9, QuantityValue(content)),
            Text("Description", 5.4, 146.7, 167.2, 159.2, 6.78, Enum_LabelAlignment.Left, DescriptionLine(content)),
            Text("Text2", 173.3, 146.7, 272.1, 159.2, 6.51, Enum_LabelAlignment.Right, LocationLine(content)),
            Text("ScrapType", 5.4, 160.2, 167.2, 172.6, 8.14, Enum_LabelAlignment.Left, ScrapTypeLine(content)),
            Text("Right3TextBox", 173.3, 160.2, 272.1, 172.6, 6.51, Enum_LabelAlignment.Right, CreatedByLine(content), colour: s_createdByColour),
            Line("Line2", 0.0, 174.0, 279.4, 174.5),
            Text("Left1TextBox", 5.5, 175.3, 135.3, 188.0, 6.78, Enum_LabelAlignment.Left, CreatedOnLine(content)),
            Text("Right1TexBox", 142.3, 175.3, 272.1, 188.0, 6.78, Enum_LabelAlignment.Right, LotNumberLine(content)),
            Text("Left2Textbox", 5.5, 188.0, 135.3, 200.7, 6.78, Enum_LabelAlignment.Left, PoNumberLine(content)),
            Text("Right2TextBox", 142.3, 188.0, 272.1, 200.7, 6.51, Enum_LabelAlignment.Right, VendorLine(content)),
            Text("Left3TextBox", 5.5, 200.7, 135.3, 213.4, 6.78, Enum_LabelAlignment.Left, PackageLine(content)),
            Text("Text1", 142.3, 200.7, 272.1, 213.4, 6.78, Enum_LabelAlignment.Right, LabelNumberLine(content)),
        };

        if (content.RequiresWeld)
        {
            elements.Add(
                Text("WeldCaption", 228.5, WeldCaptionTopMillimeters, 279.3, WeldCaptionBottomMillimeters, 5.5, Enum_LabelAlignment.Center, WeldCaption, bold: true)
            );

            // The handler ticks the box once the inner diameter has been welded, so it is printed empty.
            elements.Add(
                CheckBox(
                    "WeldCheckBox",
                    RightGutterCentreXMillimeters - (WeldCheckBoxSizeMillimeters / 2d),
                    WeldCheckBoxTopMillimeters,
                    WeldCheckBoxSizeMillimeters
                )
            );
        }

        if (content.IsReprint)
        {
            elements.Add(
                Text(
                    "Text3",
                    0.0,
                    0.0,
                    138.9,
                    11.78,
                    ReprintBannerCapHeightMillimeters,
                    Enum_LabelAlignment.Left,
                    "Reprinted: Not Original Label",
                    colour: s_reprintBannerColour
                )
            );
        }

        if (content.HasLotMark)
        {
            // The tag carries its own marking now, so it never needs the second overlay pass that the
            // label file could not express.
            elements.Add(
                new Model_LabelLotMarkElement
                {
                    Name = "LotMark",
                    LeftMillimeters = LotMarkCentreXMillimeters - (LotMarkDiameterMillimeters / 2d),
                    TopMillimeters = LotMarkCentreYMillimeters - (LotMarkDiameterMillimeters / 2d),
                    RightMillimeters = LotMarkCentreXMillimeters + (LotMarkDiameterMillimeters / 2d),
                    BottomMillimeters = LotMarkCentreYMillimeters + (LotMarkDiameterMillimeters / 2d),
                    CentreXMillimeters = LotMarkCentreXMillimeters,
                    CentreYMillimeters = LotMarkCentreYMillimeters,
                    DiameterMillimeters = LotMarkDiameterMillimeters,
                    Glyph = content.LotMarkGlyph,
                    FillColor = content.LotMarkFillColor,
                    Caption = content.LotMarkCaption,
                }
            );
        }

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    /// <summary>The company line, which the label hides for an "Old" package type.</summary>
    private static string CompanyHeader() => "Manitowoc Tool and Manufacturing";

    /// <summary>
    /// The caption over the part number. The label's own narrow layout prints
    /// <c>{part_type} &amp; " ID"</c> for a tag that needs its lot marking, and the wide layout prints
    /// "Standard ID"; a marked coil therefore reads "Coil ID", which is what the receiving room expects.
    /// A part type that names nothing keeps the standard caption.
    /// </summary>
    private static string PartIdCaption(Model_ReceivingLabelContent content) =>
        content.HasLotMark && HasNamedPartType(content.PartType)
            ? $"{content.PartType.Trim()} ID"
            : StandardIdCaption;

    private static bool HasNamedPartType(string? partType)
    {
        var value = partType?.Trim() ?? string.Empty;

        return value.Length > 0
            && value != "0"
            && !string.Equals(value, "DEFAULT", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The tag's title: "Receiving Tag" unless the part type names its own, which is the rule the
    /// label's expression applies.
    /// </summary>
    private static string TagTitle(Model_ReceivingLabelContent content)
    {
        var partType = content.PartType?.Trim() ?? string.Empty;

        return partType.Length == 0
            || partType == "0"
            || string.Equals(partType, "DEFAULT", StringComparison.OrdinalIgnoreCase)
            ? "Receiving Tag"
            : $"{partType} Tag";
    }

    /// <summary>Whole number, the way the label's quantity column prints it.</summary>
    private static string QuantityValue(Model_ReceivingLabelContent content) =>
        content.Quantity.ToString(CultureInfo.InvariantCulture);

    private static string DescriptionLine(Model_ReceivingLabelContent content) =>
        string.IsNullOrWhiteSpace(content.PartDescription)
            ? string.Empty
            : $"Description: {content.PartDescription.Trim()}";

    /// <summary>
    /// The location line is replaced by the operator's own variable when one was set, which is what
    /// keeps a hand-written label meaning what it says.
    /// </summary>
    private static string LocationLine(Model_ReceivingLabelContent content)
    {
        if (!string.IsNullOrWhiteSpace(content.UserSetVariable))
        {
            var caption = string.IsNullOrWhiteSpace(content.UserSetVariableLabel)
                ? "User Set Variable"
                : content.UserSetVariableLabel.Trim();

            return $"{caption}: {content.UserSetVariable.Trim()}";
        }

        return string.IsNullOrWhiteSpace(content.InitialLocation)
            ? string.Empty
            : $"Location: {content.InitialLocation.Trim()}";
    }

    /// <summary>The scrap line prints only when a scrap type is known for the part.</summary>
    private static string ScrapTypeLine(Model_ReceivingLabelContent content) =>
        string.IsNullOrWhiteSpace(content.ScrapType)
            ? string.Empty
            : $"Scrap Type: {content.ScrapType.Trim()}";

    private static string CreatedByLine(Model_ReceivingLabelContent content) =>
        content.EmployeeNumber <= 0 ? string.Empty : $"Label Created By: {content.EmployeeNumber}";

    private static string CreatedOnLine(Model_ReceivingLabelContent content) =>
        $"Label Created on: {content.TransactionDate.ToString("M/d/yyyy", CultureInfo.InvariantCulture)}";

    private static string LotNumberLine(Model_ReceivingLabelContent content) =>
        string.IsNullOrWhiteSpace(content.HeatLotNumber)
            ? string.Empty
            : $"Lot Number: {content.HeatLotNumber.Trim()}";

    /// <summary>
    /// The PO line carries the label's own prefix rule: a supplied PO is already a value, everything
    /// else is a number that takes the "PO-" prefix.
    /// </summary>
    private static string PoNumberLine(Model_ReceivingLabelContent content)
    {
        var poNumber = content.PoNumber?.Trim();

        if (string.IsNullOrWhiteSpace(poNumber))
        {
            return string.Empty;
        }

        return poNumber.StartsWith("PO-", StringComparison.OrdinalIgnoreCase)
            ? $"PO Number: {poNumber}"
            : $"PO Number: PO-{poNumber}";
    }

    private static string VendorLine(Model_ReceivingLabelContent content)
    {
        if (string.Equals(content.PoNumber?.Trim(), "Customer Supplied", StringComparison.OrdinalIgnoreCase))
        {
            return "Vendor: Customer Supplied";
        }

        return string.IsNullOrWhiteSpace(content.VendorName)
            ? string.Empty
            : $"Vendor: {content.VendorName.Trim()}";
    }

    /// <summary>
    /// The package line reads as a single package or as a count of packages with the weight of each,
    /// which is the split the label's own expression makes.
    /// </summary>
    private static string PackageLine(Model_ReceivingLabelContent content)
    {
        var packageType = string.IsNullOrWhiteSpace(content.PackageTypeName)
            ? "Skid"
            : content.PackageTypeName.Trim();
        var unit = string.IsNullOrWhiteSpace(content.UnitOfMeasure)
            ? "EA"
            : content.UnitOfMeasure.Trim().ToUpperInvariant();

        if (content.PackagesPerLoad <= 1)
        {
            return $"{packageType}: 1 @ {QuantityValue(content)} {unit}";
        }

        var weight = content.WeightPerPackage.ToString("0.##", CultureInfo.InvariantCulture);

        return $"{packageType}: {content.PackagesPerLoad} (~{weight} {unit} Each)";
    }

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

    /// <summary>
    /// An empty box for a handler to tick by hand. The renderer draws a text element's border whether or
    /// not it carries text, so a bordered element with no text is a rectangle and nothing else.
    /// </summary>
    /// <param name="name">The control's name.</param>
    /// <param name="left">The box's left edge, in millimetres.</param>
    /// <param name="top">The box's top edge, in millimetres.</param>
    /// <param name="size">How wide and tall the box is, in millimetres.</param>
    private static Model_LabelTextElement CheckBox(string name, double left, double top, double size) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = left + size,
            BottomMillimeters = top + size,
            Text = string.Empty,
            BorderColour = Color.Black,
            BorderWidthMillimeters = WeldCheckBoxLineWidthMillimeters,
            Style = new Model_LabelTextStyle { CapHeightMillimeters = size },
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
