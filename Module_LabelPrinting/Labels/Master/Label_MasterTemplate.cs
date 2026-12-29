using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.Master;

/// <summary>
/// The master receiving label, rebuilt from the geometry and rules decoded out of
/// <c>Expo - Receiving Master Label App ver. 1.0.lbl</c> and widened to list several part / PO lines.
/// </summary>
/// <remarks>
/// An 11 x 8.5 inch landscape tag stating a table of part, quantity and PO-number lines with a grand
/// total, then the operator, date, package breakdown and vendor along the foot. The table accepts one
/// line per distinct part and PO pair: a single line keeps the design's large type, and more lines share
/// the same table height, shrinking to fit. More than <see cref="MaxRowsPerSheet"/> lines continue on
/// another sheet with the same header, footer and total.
/// <para>
/// The design's <c>WeldImage</c> is conditional: a welded coil gets the weld graphic with "Requires
/// Welding" under it, and everything else gets the company logo. Callers supply the welded-coil list,
/// so a label built without one prints the logo.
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

    /// <summary>The most printed lines one sheet carries before the label continues on another sheet.</summary>
    public const int MaxRowsPerSheet = 10;

    private const string TitleText = "MASTER LABEL";
    private const string PartIdCaption = "PART ID";
    private const string QuantityCaption = "QUANTITY";
    private const string PoNumberCaption = "PO NUMBER";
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

    /// <summary>The welder the label draws in its right gutter for a part that must be welded.</summary>
    public static string WeldImagePath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "Weld.png");

    /// <summary>The centre of the right gutter, which the weld graphic and its caption share.</summary>
    private const double RightGutterCentreXMillimeters = 253.87;

    private const double WeldImageTopMillimeters = 12.6;

    private const double WeldImageHeightMillimeters = 25.4;

    /// <summary>
    /// The width-to-height ratio of <c>Assets/Weld.png</c> (219 x 208 pixels), so the renderer's stretch to
    /// the frame does not widen the welder into the logo's oval.
    /// </summary>
    private const double WeldImageAspectRatio = 219d / 208d;

    private const string WeldCaption = "Requires Welding";

    /// <summary>
    /// The empty tick box under the weld notice, which the handler ticks once the coil has been welded.
    /// </summary>
    private const double WeldCheckBoxSizeMillimeters = 6.4;

    private const double WeldCheckBoxTopMillimeters = 45.8;

    private const double WeldCheckBoxLineWidthMillimeters = 0.35;

    private static double WeldImageWidthMillimeters =>
        WeldImageHeightMillimeters * WeldImageAspectRatio;

    /// <summary>
    /// Cap heights in millimetres, converted from the pixel heights the label's own preview showed at
    /// 794 pixels for the 215.9 mm height of the sheet.
    /// </summary>
    private const double TitleCapHeightMillimeters = 15.77;

    private const double CreatedByCapHeightMillimeters = 8.7;

    private const double OperatorCapHeightMillimeters = 14.41;

    private const double RevisionCapHeightMillimeters = 2.72;

    private const double SheetMarkerCapHeightMillimeters = 2.72;

    /// <summary>The table's left and right edges, aligned with the sheet's printed margin.</summary>
    private const double LeftMarginMillimeters = 5.49;

    private const double RightMarginMillimeters = 272.13;

    /// <summary>Where the part column ends and the quantity column begins.</summary>
    private const double PartColumnRightMillimeters = 105.0;

    /// <summary>Where the quantity column ends and the PO-number column begins.</summary>
    private const double QuantityColumnRightMillimeters = 175.0;

    /// <summary>The column heading band, kept below the weld notice in the top-right gutter.</summary>
    private const double TableHeaderTopMillimeters = 52.5;

    private const double TableHeaderBottomMillimeters = 61.0;

    private const double TableHeaderCapHeightMillimeters = 6.8;

    /// <summary>Top of the first row; the header rule sits on this line.</summary>
    private const double TableTopMillimeters = 61.7;

    /// <summary>Bottom of the last row; the bottom rule sits on this line.</summary>
    private const double TableBottomMillimeters = 151.8;

    private const double TableRuleThicknessMillimeters = 0.4;

    /// <summary>The largest cap height a row may set its values in, matching the single-line design.</summary>
    private const double MaximumRowCapHeightMillimeters = 13.0;

    /// <summary>
    /// How much of a row's height its text may take, so a table of many rows still reads as a table.
    /// </summary>
    private const double RowCapHeightFraction = 0.45;

    private const double TotalTopMillimeters = 153.5;

    private const double TotalBottomMillimeters = 168.0;

    private const double TotalCapHeightMillimeters = 9.0;

    /// <summary>The rule above the footer, full width as the design drew it.</summary>
    private const double FooterRuleTopMillimeters = 170.0;

    private const double FooterRuleThicknessMillimeters = 0.4;

    /// <summary>The vertical divider between the left and right footer blocks, centred on the sheet.</summary>
    private const double FooterDividerLeftMillimeters = 139.5;

    private const double FooterDividerRightMillimeters = 139.9;

    private const double FooterLeftRightMillimeters = 135.5;

    private const double FooterRightLeftMillimeters = 144.4;

    private const double FooterCapHeightMillimeters = 8.0;

    private const double FooterLineTopMillimeters = 170.4;

    private const double FooterLineBottomMillimeters = 184.74;

    private const double FooterPackageTopMillimeters = 184.74;

    private const double FooterPackageBottomMillimeters = 199.08;

    private const double FooterVendorTopMillimeters = 199.08;

    private const double FooterVendorBottomMillimeters = 213.43;

    private const double CreatedByTopMillimeters = 174.0;

    private const double CreatedByBottomMillimeters = 189.0;

    private const double OperatorTopMillimeters = 189.0;

    private const double OperatorBottomMillimeters = 213.43;

    /// <summary>
    /// Builds the label for one master tag.
    /// </summary>
    /// <param name="content">The tag's values.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted, which lets a caller render the label
    /// where that asset is not on disk.
    /// </param>
    /// <param name="weldImagePath">
    /// The welder to draw for a part that must be welded; the deployed asset when omitted.
    /// </param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(
        Model_MasterLabelContent content,
        string? logoPath = null,
        string? weldImagePath = null
    ) => CreatePages(content, logoPath, weldImagePath)[0];

    /// <summary>
    /// Builds every sheet the master tag prints: one sheet while its lines fit the table, and further
    /// balanced sheets when the label covers more lines than one table can hold.
    /// </summary>
    /// <param name="content">The tag's values.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted.
    /// </param>
    /// <param name="weldImagePath">
    /// The welder to draw for a part that must be welded; the deployed asset when omitted.
    /// </param>
    /// <returns>The sheets in print order.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static IReadOnlyList<Model_LabelLayout> CreatePages(
        Model_MasterLabelContent content,
        string? logoPath = null,
        string? weldImagePath = null
    )
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;
        var weld = weldImagePath ?? WeldImagePath;
        var lines = NormalizedLines(content);

        var pageCount = (lines.Count + MaxRowsPerSheet - 1) / MaxRowsPerSheet;
        var linesPerPage = (int)Math.Ceiling(lines.Count / (double)pageCount);
        var pages = new List<Model_LabelLayout>(pageCount);

        for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            var pageLines = lines.Skip(pageIndex * linesPerPage).Take(linesPerPage).ToList();
            pages.Add(
                CreatePage(content, lines, pageLines, pageIndex + 1, pageCount, logo, weld)
            );
        }

        return pages;
    }

    private static IReadOnlyList<Model_MasterLabelLine> NormalizedLines(
        Model_MasterLabelContent content
    )
    {
        if (content.Lines is { Count: > 0 })
        {
            return content.Lines;
        }

        // A label with no lines still prints its frame, with one empty row, rather than throwing.
        return
        (Model_MasterLabelLine[])[
            new Model_MasterLabelLine
            {
                PartId = string.Empty,
                PoNumber = string.Empty,
                PieceQuantity = 0m,
            },
        ];
    }

    private static Model_LabelLayout CreatePage(
        Model_MasterLabelContent content,
        IReadOnlyList<Model_MasterLabelLine> allLines,
        IReadOnlyList<Model_MasterLabelLine> pageLines,
        int pageNumber,
        int pageCount,
        string logo,
        string weld
    )
    {
        var elements = new List<Model_LabelElement>
        {
            Image("Image1", 0.0, 12.7, 50.8, 38.1, logo),

            // The design's WeldCheck swaps this graphic for the welder when the coil must be welded.
            content.RequiresWeld
                ? Image("WeldImage", RightGutterCentreXMillimeters - (WeldImageWidthMillimeters / 2d), WeldImageTopMillimeters, RightGutterCentreXMillimeters + (WeldImageWidthMillimeters / 2d), WeldImageTopMillimeters + WeldImageHeightMillimeters, weld)
                : Image("WeldImage", 228.47, 12.6, 279.27, 38.0, logo),

            Text("RevisionNumberLabel", 140.41, 0.0, 279.27, 11.73, RevisionCapHeightMillimeters, Enum_LabelAlignment.Right, Revision, colour: s_revisionColour),
            Text("NormalLabelTagText", 50.01, 8.53, 227.68, 42.08, TitleCapHeightMillimeters, Enum_LabelAlignment.Left, TitleText, bold: true, underline: true, colour: s_titleColour),

            Text("PartIdHeader", LeftMarginMillimeters, TableHeaderTopMillimeters, PartColumnRightMillimeters, TableHeaderBottomMillimeters, TableHeaderCapHeightMillimeters, Enum_LabelAlignment.Left, PartIdCaption, bold: true, underline: true),
            Text("QuantityHeader", PartColumnRightMillimeters, TableHeaderTopMillimeters, QuantityColumnRightMillimeters, TableHeaderBottomMillimeters, TableHeaderCapHeightMillimeters, Enum_LabelAlignment.Center, QuantityCaption, bold: true, underline: true),
            Text("PoNumberHeader", QuantityColumnRightMillimeters, TableHeaderTopMillimeters, RightMarginMillimeters, TableHeaderBottomMillimeters, TableHeaderCapHeightMillimeters, Enum_LabelAlignment.Right, PoNumberCaption, bold: true, underline: true),
        };

        if (pageCount > 1)
        {
            elements.Add(
                Text("SheetMarker", LeftMarginMillimeters, 0.0, 140.0, 11.73, SheetMarkerCapHeightMillimeters, Enum_LabelAlignment.Left, $"Sheet {pageNumber} of {pageCount}", colour: s_revisionColour)
            );
        }

        var rowHeight = (TableBottomMillimeters - TableTopMillimeters) / pageLines.Count;
        var rowCapHeight = Math.Min(
            MaximumRowCapHeightMillimeters,
            rowHeight * RowCapHeightFraction
        );

        elements.Add(
            HorizontalRule(
                "TableHeaderRule",
                LeftMarginMillimeters,
                RightMarginMillimeters,
                TableTopMillimeters
            )
        );

        for (var index = 0; index < pageLines.Count; index++)
        {
            var line = pageLines[index];
            var rowTop = TableTopMillimeters + (index * rowHeight);
            var rowBottom = rowTop + rowHeight;
            var rowNumber = index + 1;

            elements.Add(Text($"Row{rowNumber}PartId", LeftMarginMillimeters, rowTop, PartColumnRightMillimeters, rowBottom, rowCapHeight, Enum_LabelAlignment.Left, line.PartId?.Trim() ?? string.Empty, bold: true));
            elements.Add(Text($"Row{rowNumber}Quantity", PartColumnRightMillimeters, rowTop, QuantityColumnRightMillimeters, rowBottom, rowCapHeight, Enum_LabelAlignment.Center, QuantityValue(line), bold: true));
            elements.Add(Text($"Row{rowNumber}PoNumber", QuantityColumnRightMillimeters, rowTop, RightMarginMillimeters, rowBottom, rowCapHeight, Enum_LabelAlignment.Right, PoNumberValue(line), bold: true));

            if (index < pageLines.Count - 1)
            {
                elements.Add(
                    HorizontalRule(
                        $"Row{rowNumber}Rule",
                        LeftMarginMillimeters,
                        RightMarginMillimeters,
                        rowBottom
                    )
                );
            }
        }

        elements.Add(
            HorizontalRule(
                "TableBottomRule",
                LeftMarginMillimeters,
                RightMarginMillimeters,
                TableBottomMillimeters
            )
        );

        elements.Add(
            Text("TotalLine", LeftMarginMillimeters, TotalTopMillimeters, RightMarginMillimeters, TotalBottomMillimeters, TotalCapHeightMillimeters, Enum_LabelAlignment.Center, TotalLineText(allLines), bold: true)
        );

        elements.Add(
            HorizontalRule("Line2", 0.0, 279.4, FooterRuleTopMillimeters, FooterRuleThicknessMillimeters)
        );
        elements.Add(
            Rule(
                "FooterDivider",
                FooterDividerLeftMillimeters,
                FooterDividerRightMillimeters,
                FooterRuleTopMillimeters + FooterRuleThicknessMillimeters,
                Page.HeightMillimeters
            )
        );

        elements.Add(
            Text("Left1TextBox", LeftMarginMillimeters, FooterLineTopMillimeters, FooterLeftRightMillimeters, FooterLineBottomMillimeters, FooterCapHeightMillimeters, Enum_LabelAlignment.Left, CreatedOnLine(content), bold: true)
        );

        var packageSummary = content.PackageSummary?.Trim() ?? string.Empty;
        if (packageSummary.Length > 0)
        {
            elements.Add(
                Text("Left3TextBox", LeftMarginMillimeters, FooterPackageTopMillimeters, FooterLeftRightMillimeters, FooterPackageBottomMillimeters, FooterCapHeightMillimeters, Enum_LabelAlignment.Left, packageSummary, bold: true)
            );
        }

        var vendorLine = VendorLine(content);
        if (vendorLine.Length > 0)
        {
            elements.Add(
                Text("Left2Textbox", LeftMarginMillimeters, FooterVendorTopMillimeters, FooterLeftRightMillimeters, FooterVendorBottomMillimeters, FooterCapHeightMillimeters, Enum_LabelAlignment.Left, vendorLine, bold: true)
            );
        }

        elements.Add(
            Text("Text1", FooterRightLeftMillimeters, CreatedByTopMillimeters, RightMarginMillimeters, CreatedByBottomMillimeters, CreatedByCapHeightMillimeters, Enum_LabelAlignment.Center, CreatedByCaption, bold: true)
        );
        elements.Add(
            Text("Right3TextBox", FooterRightLeftMillimeters, OperatorTopMillimeters, RightMarginMillimeters, OperatorBottomMillimeters, OperatorCapHeightMillimeters, Enum_LabelAlignment.Center, content.OperatorEmployeeNumber.ToString(CultureInfo.InvariantCulture), colour: s_operatorColour)
        );

        if (content.RequiresWeld)
        {
            elements.Add(
                Text("WeldCaption", 228.47, 38.2, 279.27, 44.9, 5.5, Enum_LabelAlignment.Center, WeldCaption, bold: true)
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

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    /// <summary>The line's piece quantity rounded up, which is what the label's own expression prints.</summary>
    private static string QuantityValue(Model_MasterLabelLine line) =>
        Math.Ceiling(line.PieceQuantity).ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>The purchase order with the design's prefix rule, or the reference exactly as typed.</summary>
    private static string PoNumberValue(Model_MasterLabelLine line) =>
        Helper_LabelPurchaseOrderLine.FormatValue(line.PoNumber, string.Empty);

    /// <summary>
    /// The grand total: how many distinct part numbers the label covers and the rounded-up total
    /// quantity of every line.
    /// </summary>
    private static string TotalLineText(IReadOnlyList<Model_MasterLabelLine> lines)
    {
        var partCount = lines
            .Select(line => line.PartId?.Trim() ?? string.Empty)
            .Where(partId => partId.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        var quantity = Math.Ceiling(lines.Sum(line => line.PieceQuantity))
            .ToString("N0", CultureInfo.InvariantCulture);
        var partsLabel = partCount == 1 ? "PART NUMBER" : "PART NUMBERS";

        return $"TOTAL: {partCount} {partsLabel} · {quantity} PCS";
    }

    private static string CreatedOnLine(Model_MasterLabelContent content) =>
        $"Label Created on: {content.WorkDate.ToString("M/d/yyyy", CultureInfo.InvariantCulture)}";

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
            content.Lines.Any(line =>
                string.Equals(
                    line.PoNumber?.Trim(),
                    CustomerSuppliedPo,
                    StringComparison.OrdinalIgnoreCase
                )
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

    private static Model_LabelLineElement HorizontalRule(
        string name,
        double left,
        double right,
        double centreY
    ) =>
        HorizontalRule(name, left, right, centreY, TableRuleThicknessMillimeters);

    private static Model_LabelLineElement HorizontalRule(
        string name,
        double left,
        double right,
        double centreY,
        double thickness
    ) =>
        Rule(
            name,
            left,
            right,
            centreY - (thickness / 2d),
            centreY + (thickness / 2d)
        );

    private static Model_LabelLineElement Rule(
        string name,
        double left,
        double right,
        double top,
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
