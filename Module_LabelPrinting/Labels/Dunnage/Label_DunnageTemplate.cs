using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.Dunnage;

/// <summary>
/// The dunnage tag, rebuilt from the geometry and rules decoded out of
/// <c>Expo - Dunnage Label App ver 1.0.lbl</c>.
/// </summary>
/// <remarks>
/// An 11 x 8.5 inch landscape tag that names the dunnage part and how much of it there is, and states
/// whether it has to be inventoried. Every frame is the control's own frame from the label file in
/// millimetres; every cap height is the height the label's embedded preview showed, converted at that
/// preview's scale.
/// <para>
/// The user-defined lines are reproduced exactly as the label defines them, including the cross references
/// that read oddly. The line drawn where <c>UDC1</c> sits prints <b>slot 2's</b> name and value, and the
/// line where <c>ODC2</c> sits prints <b>slot 4's</b>, because those are the expressions the label binds to
/// those controls. Tidying that mapping to match the control names would print something the design does not.
/// <c>ODC3</c> binds <c>udc_string_3</c>, which the label file carries no definition for, so it prints the
/// third slot under the same suppression rules the defined lines use; an assumption of the same shape as the
/// other labels', listed in the module change log.
/// </para>
/// </remarks>
public static class Label_DunnageTemplate
{
    /// <summary>The label this template reproduces, as named in the label file.</summary>
    public const string LabelName = "Expo - Dunnage Label App ver 1.0";

    /// <summary>This label's stable key.</summary>
    public const string LabelKey = "Dunnage";

    /// <summary>The company line above the tag's title.</summary>
    public const string CompanyHeader = "Manitowoc Tool and Manufacturing";

    /// <summary>The slot name whose value becomes the header when a dunnage type defines one.</summary>
    private const string LabelTextSlotName = "Label Text";

    /// <summary>The slot name that means the line belongs to the customer and is not printed twice.</summary>
    private const string CustomerSlotName = "Customer";

    /// <summary>The statuses that mean a part must be inventoried.</summary>
    private static readonly string[] s_inventoriedStatuses = ["Adjust In", "Receive In", "WIP"];

    /// <summary>The 11 x 8.5 inch sheet the label prints on, landscape.</summary>
    public static Model_LabelPage Page { get; } = new(279.4, 215.9);

    /// <summary>The company logo the label draws in both top corners.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    /// <summary>
    /// Cap heights in millimetres, converted from the pixel heights the label's own preview showed at
    /// 794 pixels for the 215.9 mm height of the sheet.
    /// </summary>
    private const double HeaderCapHeightMillimeters = 8.16;

    private const double TagTitleCapHeightMillimeters = 13.6;

    private const double PartCapHeightMillimeters = 26.38;

    private const double QuantityCapHeightMillimeters = 20.12;

    private const double StatusCapHeightMillimeters = 9.25;

    private const double UdcCapHeightMillimeters = 5.98;

    private const double FooterCapHeightMillimeters = 5.71;

    private const double PoCapHeightMillimeters = 5.44;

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
            Image("Image1", 0.0, 12.7, 50.8, 38.1, logo),
            Image("WeldImage", 228.47, 12.6, 279.27, 38.0, logo),

            Text("NormalLabelHeader", 50.8, 11.76, 228.47, 25.32, HeaderCapHeightMillimeters, Enum_LabelAlignment.Left, CompanyHeader),
            Text("NormalLabelTagText", 50.01, 25.3, 227.68, 50.93, TagTitleCapHeightMillimeters, Enum_LabelAlignment.Left, TagTitle(content)),

            Text("HeaderText", 0.0, 63.3, 279.27, 115.19, PartCapHeightMillimeters, Enum_LabelAlignment.Left, HeaderText(content), bold: true),
            Line("Line3", 0.86, 114.68, 279.4, 115.18),

            Text("Quantity Textbox", 0.74, 114.68, 279.4, 150.87, QuantityCapHeightMillimeters, Enum_LabelAlignment.Center, QuantityLine(content), bold: true),
            Line("Line1", 0.61, 150.37, 279.4, 150.87),

            // The two status lines share one frame and are mutually exclusive: the label's own two
            // expressions each print nothing in the other's case.
            Text("Inventory Status Textbox", 3.15, 150.37, 276.68, 167.08, StatusCapHeightMillimeters, Enum_LabelAlignment.Center, InventoriedStatusLine(content), bold: true),
            Text("Not Inventoried", 3.15, 150.37, 276.68, 167.08, StatusCapHeightMillimeters, Enum_LabelAlignment.Center, NotInventoriedStatusLine(content), bold: true),
            Line("Line2", 0.0, 166.57, 279.4, 167.07),
            Line("Line5", 140.56, 166.83, 141.06, 216.15),

            // The label's own bindings, which cross-reference the slots they print.
            Text("UDC1 Textbox", 4.45, 170.59, 134.42, 180.09, UdcCapHeightMillimeters, Enum_LabelAlignment.Left, UdcLine(content, slot: 2), bold: true),
            Text("ODC2 Textbox", 4.45, 181.2, 134.42, 190.7, UdcCapHeightMillimeters, Enum_LabelAlignment.Right, UdcLine(content, slot: 4), bold: true),
            Text("ODC3 Textbox", 4.45, 191.82, 134.42, 201.32, UdcCapHeightMillimeters, Enum_LabelAlignment.Left, UdcLine(content, slot: 3), bold: true),
            Text("ODC4 Textbox", 4.45, 202.46, 134.42, 211.96, UdcCapHeightMillimeters, Enum_LabelAlignment.Left, WalledLine(content), bold: true),

            Text("PO Textbox", 143.08, 170.59, 273.05, 179.48, PoCapHeightMillimeters, Enum_LabelAlignment.Right, PoNumberLine(content), bold: true),
            Text("Date Textbox", 143.08, 181.2, 273.05, 190.09, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, DateLine(content), bold: true),
            Text("Employee Textbox", 143.08, 192.23, 273.05, 201.12, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, EmployeeLine(content), bold: true),
            Text("Label Number Textbox", 143.08, 203.07, 273.05, 211.96, FooterCapHeightMillimeters, Enum_LabelAlignment.Right, LabelNumberLine(content), bold: true),
        };

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    /// <summary>The tag's title: the dunnage type's name plus " Tag".</summary>
    public static string TagTitle(Model_DunnageLabelContent content) =>
        $"{content.DunnageTypeName?.Trim() ?? string.Empty} Tag";

    /// <summary>
    /// The header: the first user-defined slot named "Label Text", in slot order, and the part id when no
    /// slot carries that name.
    /// </summary>
    public static string HeaderText(Model_DunnageLabelContent content)
    {
        for (var slot = 1; slot <= 10; slot++)
        {
            if (
                string.Equals(
                    content.UdcName(slot).Trim(),
                    LabelTextSlotName,
                    StringComparison.OrdinalIgnoreCase
                )
                && content.UdcValue(slot).Trim().Length > 0
            )
            {
                return content.UdcValue(slot).Trim();
            }
        }

        return content.PartId?.Trim() ?? string.Empty;
    }

    /// <summary>"Crates: 6", with the quantity rounded up the way the label's own expression rounds it.</summary>
    public static string QuantityLine(Model_DunnageLabelContent content) =>
        $"{content.QuantityTypeName?.Trim() ?? string.Empty}: "
        + Math.Ceiling(content.Quantity).ToString("0", CultureInfo.InvariantCulture);

    /// <summary>The line that prints when the part must be inventoried.</summary>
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
            ? "This MUST be Inventoried into WIP"
            : "This MUST be Inventoried into VISUAL";
    }

    /// <summary>The line that prints when the part need not be inventoried.</summary>
    public static string NotInventoriedStatusLine(Model_DunnageLabelContent content) =>
        MustBeInventoried(content) ? string.Empty : "This does NOT need to be Inventoried";

    /// <summary>
    /// One user-defined line, as the label's own expression draws it: nothing at all when any of the first
    /// four slots mentions a walled or a single-wall dunnage, and nothing when the slot belongs to the
    /// customer or is the header's own text.
    /// </summary>
    /// <param name="content">The load's values.</param>
    /// <param name="slot">The slot this line prints, which the label's bindings choose.</param>
    /// <returns>The line, or empty.</returns>
    public static string UdcLine(Model_DunnageLabelContent content, int slot)
    {
        if (AnyWalledOrSingle(content))
        {
            return string.Empty;
        }

        var name = content.UdcName(slot).Trim();

        if (
            name.Contains(CustomerSlotName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, LabelTextSlotName, StringComparison.OrdinalIgnoreCase)
        )
        {
            return string.Empty;
        }

        var value = content.UdcValue(slot).Trim();

        return name.Length == 0 && value.Length == 0 ? string.Empty : $"{name}: {value}";
    }

    /// <summary>
    /// The walled line: "Single Walled" when the first four slots mention both a walled and a single-wall
    /// dunnage, "Double Walled" when they mention only a walled one, and nothing otherwise.
    /// </summary>
    public static string WalledLine(Model_DunnageLabelContent content)
    {
        if (!AnyWalled(content))
        {
            return string.Empty;
        }

        return AnySingle(content) ? "Single Walled" : "Double Walled";
    }

    private static bool MustBeInventoried(Model_DunnageLabelContent content) =>
        s_inventoriedStatuses.Contains(
            content.PartInventoryStatus?.Trim() ?? string.Empty,
            StringComparer.OrdinalIgnoreCase
        );

    private static bool AnyWalled(Model_DunnageLabelContent content) =>
        FirstFour(content).Any(value => value.Contains("Walled", StringComparison.OrdinalIgnoreCase));

    private static bool AnySingle(Model_DunnageLabelContent content) =>
        FirstFour(content).Any(value => value.Contains("Single", StringComparison.OrdinalIgnoreCase));

    private static bool AnyWalledOrSingle(Model_DunnageLabelContent content) =>
        FirstFour(content)
            .Any(value =>
                value.Contains("Walled", StringComparison.OrdinalIgnoreCase)
                || value.Contains("Single", StringComparison.OrdinalIgnoreCase)
            );

    private static IEnumerable<string> FirstFour(Model_DunnageLabelContent content) =>
        Enumerable.Range(1, 4).Select(slot => content.UdcValue(slot));

    private static string PoNumberLine(Model_DunnageLabelContent content)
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

    private static string DateLine(Model_DunnageLabelContent content) =>
        $"Date: {content.CreatedAt.ToString("M/d/yyyy h:mm:ss tt", CultureInfo.InvariantCulture)}";

    private static string EmployeeLine(Model_DunnageLabelContent content) =>
        $"Tag Created By: {content.EmployeeNumber.ToString(CultureInfo.InvariantCulture)}";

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
