using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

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
/// The four contents lines print slots 1-4 with the label's own compact <c>Name:Value</c> form (no space
/// after the colon), suppressing a slot named for the customer, named "Label Text", or empty in both parts.
/// The header and specification caption both have a "Raffle" branch: a raffle prints <b>Raffle Tag</b> and
/// <b>Package Contents</b>, while any other type prints the first "Label Text" slot (or the part id) and
/// its own type name with "Specifications". The status lines carry the design's leading and trailing
/// asterisks.
/// </para>
/// <para>
/// ODC3 and ODC4 have no ink in the embedded preview, so their style cannot be measured; they are drawn
/// with the same cap height and weight as the two contents lines above them, which share their frame size.
/// </para>
/// <para>
/// The PO number is drawn just below the part number in a smaller centered line. A non-PO reference such
/// as "Customer Supplied" prints without the PO caption or prefix.
/// </para>
/// </remarks>
public static class Label_DunnageMiniTemplate
{
    /// <summary>The label this template reproduces, as named in the label file.</summary>
    public const string LabelName = "Expo - Mini Dunnage Label App ver 1.0";

    /// <summary>This label's stable key.</summary>
    public const string LabelKey = "DunnageMini";

    /// <summary>The caption a raffle tag shows above its contents lines.</summary>
    public const string ContentsCaption = "Package Contents";

    private const string SpecificationsSuffix = " Specifications";

    private const string RaffleDunnageTypeName = "Raffle";

    private const string RaffleTagTitle = "Raffle Tag";

    private const string LabelTextSlotName = "Label Text";

    private const string CustomerSlotName = "Customer";

    private static readonly string[] s_inventoriedStatuses = ["Adjust In", "Receive In", "WIP"];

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

    private const double StatusCapHeightMillimeters = 3.53;

    private const double PoNumberCapHeightMillimeters = 3.53;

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
            Text("HeaderText", 27.58, 2.54, 125.12, 20.32, HeaderCapHeightMillimeters, Enum_LabelAlignment.Center, HeaderText(content), bold: true),
            Text("PO Textbox", 6.35, 15.5, 146.05, 22.2, PoNumberCapHeightMillimeters, Enum_LabelAlignment.Center, PoNumberLine(content), bold: true),
            Line("Line1", 0.0, 22.86, 152.4, 23.36),

            Text("Dunnage Specs Textbox", 0.0, 23.37, 152.4, 30.48, ContentsCaptionCapHeightMillimeters, Enum_LabelAlignment.Center, SpecHeaderText(content)),
            Line("Line3", 0.0, 30.48, 152.4, 30.98),

            // The four contents lines print slots 1-4 in the design's compact Name:Value form.
            Text("UDC1 Textbox", 6.35, 33.12, 149.5, 41.35, UdcCapHeightMillimeters, Enum_LabelAlignment.Left, UdcLine(content, slot: 1), bold: true),
            Text("ODC2 Textbox", 6.35, 43.66, 149.5, 51.89, UdcCapHeightMillimeters, Enum_LabelAlignment.Left, UdcLine(content, slot: 2), bold: true),
            Text("ODC3 Textbox", 6.35, 54.2, 149.5, 62.43, UdcCapHeightMillimeters, Enum_LabelAlignment.Left, UdcLine(content, slot: 3), bold: true),
            Text("ODC4 Textbox", 6.35, 64.77, 149.5, 73.0, UdcCapHeightMillimeters, Enum_LabelAlignment.Left, UdcLine(content, slot: 4), bold: true),

            Line("Line4", 0.0, 74.35, 152.4, 74.85),

            // The two status lines share one frame and are mutually exclusive.
            Text("Text4", 0.0, 74.57, 152.4, 82.8, StatusCapHeightMillimeters, Enum_LabelAlignment.Center, InventoriedStatusLine(content), colour: Color.Red),
            Text("Text5", 0.0, 74.57, 152.4, 82.8, StatusCapHeightMillimeters, Enum_LabelAlignment.Center, NotInventoriedStatusLine(content)),
            Line("Line2", 0.0, 82.55, 152.4, 83.05),

            Text("Location Textbox", 5.08, 84.53, 75.31, 89.33, FooterCapHeightMillimeters, Enum_LabelAlignment.Left, LocationLine(content)),
            Text("Quantity Textbox", 5.08, 89.33, 75.31, 98.93, QuantityCapHeightMillimeters, Enum_LabelAlignment.Left, QuantityLine(content), bold: true),
            Text("Employee Textbox", 78.23, 84.53, 148.46, 89.33, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, EmployeeLine(content)),
            Text("Date Textbox", 78.23, 89.33, 148.46, 94.13, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, DateLine(content)),
            Text("Label Number Textbox", 78.23, 94.13, 148.46, 98.93, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, LabelNumberLine(content)),
        };

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    private static string PoNumberLine(Model_DunnageLabelContent content) =>
        Helper_LabelPurchaseOrderLine.Format(content.PoNumber, "PO Number: PO-");

    /// <summary>
    /// The header: "Raffle Tag" for a raffle, otherwise the first slot named "Label Text" (even when its
    /// value is blank), otherwise the part id.
    /// </summary>
    /// <param name="content">The load's values.</param>
    /// <returns>The header text.</returns>
    public static string HeaderText(Model_DunnageLabelContent content)
    {
        if (IsRaffle(content))
        {
            return RaffleTagTitle;
        }

        for (var slot = 1; slot <= 10; slot++)
        {
            if (
                string.Equals(
                    content.UdcName(slot).Trim(),
                    LabelTextSlotName,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                return content.UdcValue(slot).Trim();
            }
        }

        return content.PartId?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// The caption above the contents lines: "Package Contents" for a raffle, otherwise the dunnage type's
    /// own name followed by " Specifications".
    /// </summary>
    /// <param name="content">The load's values.</param>
    /// <returns>The caption text.</returns>
    public static string SpecHeaderText(Model_DunnageLabelContent content) =>
        IsRaffle(content)
            ? ContentsCaption
            : $"{content.DunnageTypeName?.Trim() ?? string.Empty}{SpecificationsSuffix}";

    /// <summary>
    /// One contents line in the label's compact <c>Name:Value</c> form, suppressed when the slot is the
    /// customer's, is the header's own text, or carries neither a name nor a value.
    /// </summary>
    /// <param name="content">The load's values.</param>
    /// <param name="slot">The slot number, 1 to 10.</param>
    /// <returns>The line, or empty.</returns>
    public static string UdcLine(Model_DunnageLabelContent content, int slot)
    {
        var name = content.UdcName(slot).Trim();

        if (
            name.Contains(CustomerSlotName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, LabelTextSlotName, StringComparison.OrdinalIgnoreCase)
        )
        {
            return string.Empty;
        }

        var value = content.UdcValue(slot).Trim();

        return string.Equals($"{name}:{value}", ":", StringComparison.Ordinal)
            ? string.Empty
            : $"{name}:{value}";
    }

    /// <summary>The status line for a part that must be inventoried, with the design's asterisks.</summary>
    /// <param name="content">The load's values.</param>
    /// <returns>The line, or empty when the part need not be inventoried.</returns>
    public static string InventoriedStatusLine(Model_DunnageLabelContent content)
    {
        if (!MustBeInventoried(content))
        {
            return string.Empty;
        }

        return string.Equals(
            content.PartInventoryStatus?.Trim(),
            "WIP",
            StringComparison.OrdinalIgnoreCase
        )
            ? "*** This MUST be Inventoried into WIP ***"
            : "*** This MUST be Inventoried into VISUAL ***";
    }

    /// <summary>The status line for a part that need not be inventoried.</summary>
    /// <param name="content">The load's values.</param>
    /// <returns>The line, or empty when the part must be inventoried.</returns>
    public static string NotInventoriedStatusLine(Model_DunnageLabelContent content) =>
        MustBeInventoried(content) ? string.Empty : "This does NOT need to be Inventoried";

    private static bool IsRaffle(Model_DunnageLabelContent content) =>
        string.Equals(
            content.DunnageTypeName?.Trim(),
            RaffleDunnageTypeName,
            StringComparison.OrdinalIgnoreCase
        );

    private static bool MustBeInventoried(Model_DunnageLabelContent content) =>
        s_inventoriedStatuses.Contains(
            content.PartInventoryStatus?.Trim() ?? string.Empty,
            StringComparer.OrdinalIgnoreCase
        );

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
        bool bold = false,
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
