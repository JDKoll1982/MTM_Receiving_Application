using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.Raffle;

/// <summary>
/// The MTM raffle label: a 6 x 4 inch landscape prize tag used for dunnage loads whose type is
/// <c>Raffle</c>. It replaces the normal miniature dunnage tag for those loads while printing through
/// the same non-inventoried workflow and shared <c>mini-labels</c> printer setup.
/// </summary>
/// <remarks>
/// The tag shows the item, its PO number, when and by whom it was received, and the item's quantity.
/// It uses the company logo and an Apache-2.0 gift box graphic instead of the dunnage UDC lines.
/// </remarks>
public static class Label_RaffleTemplate
{
    /// <summary>The layout's name, shown in the print preview and job title.</summary>
    public const string LabelName = "MTM Raffle Label";

    /// <summary>The dunnage type name that selects this layout.</summary>
    public const string RaffleDunnageTypeName = "Raffle";

    /// <summary>The width of the tag, in millimetres.</summary>
    public const double PageWidthMillimeters = 152.4;

    /// <summary>The height of the tag, in millimetres.</summary>
    public const double PageHeightMillimeters = 101.6;

    /// <summary>The company logo the label draws in the header.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    /// <summary>The gift box graphic the label draws at the right of the header.</summary>
    public static string GiftGraphicPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "RaffleGift.png");

    private const string HeaderCaption = "RAFFLE PRIZE";

    private const string FooterCaption = "RAFFLE PRIZE  -  NO INVENTORY REQUIRED";

    private const double LeftEdge = 6.0;

    private const double RightEdge = 146.4;

    private const double HeaderTop = 3.8;

    private const double LogoRight = 27.4;

    private const double LogoBottom = 15.1;

    private const double GiftLeft = 128.0;

    private const double GiftTop = 2.8;

    private const double GiftBottom = 18.9;

    private const double HeaderRuleTop = 20.6;

    private const double HeaderRuleBottom = 22.0;

    private const double HeaderCapHeight = 10.0;

    private const double CaptionCapHeight = 3.2;

    private const double ItemCapHeight = 13.0;

    private const double ValueCapHeight = 6.5;

    private const double DateCapHeight = 5.6;

    private const double FooterCapHeight = 3.2;

    /// <summary>The 6 x 4 inch tag, landscape.</summary>
    public static Model_LabelPage Page { get; } =
        new(PageWidthMillimeters, PageHeightMillimeters);

    /// <summary>True when the load's dunnage type is Raffle.</summary>
    /// <param name="content">The load's values.</param>
    /// <returns>True when this load should print the raffle layout.</returns>
    public static bool IsRaffle(Model_DunnageLabelContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        return string.Equals(
            content.DunnageTypeName?.Trim(),
            RaffleDunnageTypeName,
            StringComparison.OrdinalIgnoreCase
        );
    }

    /// <summary>
    /// Builds the raffle tag for one load.
    /// </summary>
    /// <param name="content">The load's values.</param>
    /// <param name="logoPath">The company logo to draw; the deployed asset when omitted.</param>
    /// <param name="giftGraphicPath">The gift graphic to draw; the deployed asset when omitted.</param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(
        Model_DunnageLabelContent content,
        string? logoPath = null,
        string? giftGraphicPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;
        var gift = giftGraphicPath ?? GiftGraphicPath;
        var item = Clean(content.PartId);
        if (item.Length == 0)
        {
            item = "Raffle Prize";
        }

        var elements = new List<Model_LabelElement>
        {
            Image("Image1", LeftEdge, HeaderTop, LogoRight, LogoBottom, logo),
            Text("HeaderText", 30.0, 4.5, 124.0, 17.5, HeaderCapHeight, Enum_LabelAlignment.Center, HeaderCaption),
            Image("Image2", GiftLeft, GiftTop, RightEdge, GiftBottom, gift),
            Line("HeaderRule", LeftEdge, HeaderRuleTop, RightEdge, HeaderRuleBottom),

            Text("ItemCaption", 8.0, 24.0, 60.0, 28.4, CaptionCapHeight, Enum_LabelAlignment.Left, "ITEM"),
            Text("QuantityText", 96.0, 24.0, 144.4, 28.4, CaptionCapHeight, Enum_LabelAlignment.Right, QuantityLine(content)),
            Text("ItemText", 8.0, 28.4, 144.4, 48.0, ItemCapHeight, Enum_LabelAlignment.Center, item, bold: true),
            Line("ItemDivider", 8.0, 49.5, 144.4, 50.1),

            Text("PurchaseOrderCaption", 8.0, 53.0, 74.0, 57.0, CaptionCapHeight, Enum_LabelAlignment.Left, "PO NUMBER"),
            Text(
                "PurchaseOrderText",
                8.0,
                57.0,
                74.0,
                66.5,
                ValueCapHeight,
                Enum_LabelAlignment.Left,
                Helper_LabelPurchaseOrderLine.FormatValue(content.PoNumber, "—"),
                bold: true
            ),
            Text("ReceivedByCaption", 78.4, 53.0, 144.4, 57.0, CaptionCapHeight, Enum_LabelAlignment.Left, "RECEIVED BY"),
            Text("ReceivedByText", 78.4, 57.0, 144.4, 66.5, ValueCapHeight, Enum_LabelAlignment.Left, EmployeeLine(content), bold: true),
            Line("DetailsDivider", 76.0, 53.0, 76.4, 67.0),
            Line("DetailsRule", 8.0, 68.2, 144.4, 68.8),

            Text("DateCaption", 8.0, 70.8, 60.0, 74.8, CaptionCapHeight, Enum_LabelAlignment.Left, "DATE"),
            Text("DateText", 8.0, 74.8, 144.4, 84.0, DateCapHeight, Enum_LabelAlignment.Left, DateLine(content), bold: true),

            Line("FooterRule", 8.0, 86.8, 144.4, 87.4),
            Text("FooterText", 8.0, 88.4, 144.4, 95.2, FooterCapHeight, Enum_LabelAlignment.Center, FooterCaption),
        };

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    private static string QuantityLine(Model_DunnageLabelContent content)
    {
        var type = Clean(content.QuantityTypeName);
        if (type.Length == 0)
        {
            type = "Qty";
        }

        return $"{type}: {Math.Ceiling(content.Quantity).ToString("0", CultureInfo.InvariantCulture)}";
    }

    private static string EmployeeLine(Model_DunnageLabelContent content) =>
        content.EmployeeNumber > 0
            ? content.EmployeeNumber.ToString(CultureInfo.InvariantCulture)
            : "—";

    private static string DateLine(Model_DunnageLabelContent content) =>
        content.CreatedAt.ToString("M/d/yyyy h:mm:ss tt", CultureInfo.InvariantCulture);

    private static string Clean(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Trim();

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
