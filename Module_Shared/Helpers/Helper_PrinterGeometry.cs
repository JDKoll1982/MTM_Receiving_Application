using System;
using System.Drawing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Turns what a printer driver reports for a page into the printable area, in millimetres.
/// </summary>
/// <remarks>
/// <para>
/// A printer's <see cref="Graphics"/> usually reports its clip in hundredths of an inch even after
/// <see cref="Graphics.PageUnit"/> is switched — measured on the receiving printer, the clip stays at
/// 1066 x 816 for an 11 x 8.5 sheet. Some devices honour the switch and answer in millimetres. The two
/// are told apart against the page size, which is always in hundredths, so the area is converted
/// exactly once: converting twice would shrink the label to a quarter of its size.
/// </para>
/// <para>
/// The geometry is pure so the media this application really prints on — 8.5 x 11 sheets, 6 x 4 thermal
/// labels on a Zebra printer, and 8.5 x 11 thick label stock — can be exercised without a printer
/// installed, and so every caller resolves the printable area the same way.
/// </para>
/// </remarks>
public static class Helper_PrinterGeometry
{
    /// <summary>Hundredths of an inch, the unit most printer graphics report, to millimetres.</summary>
    public const float HundredthsOfInchToMillimeters = 25.4f / 100f;

    /// <summary>
    /// A clip larger than the page by this factor is the page in hundredths of an inch, not a millimetre
    /// clip that overflows: a real millimetre clip can never exceed the sheet.
    /// </summary>
    private const float HundredthsOfInchSlack = 1.5f;

    /// <summary>
    /// Resolves the printable area in millimetres from a clip already read in millimetres, falling back
    /// to the page settings when the graphics reported nothing usable.
    /// </summary>
    /// <param name="clipInMillimeters">The clip read while <see cref="Graphics.PageUnit"/> was millimetres.</param>
    /// <param name="pageBoundsHundredths">The page bounds, always in hundredths of an inch.</param>
    /// <param name="settingsPrintableAreaHundredths">The page settings area, in hundredths of an inch.</param>
    /// <returns>The area the printer will mark, in millimetres.</returns>
    public static RectangleF ResolvePrintableArea(
        RectangleF clipInMillimeters,
        Rectangle pageBoundsHundredths,
        SizeF settingsPrintableAreaHundredths
    )
    {
        if (IsUsable(clipInMillimeters))
        {
            return IsHundredthsOfInch(clipInMillimeters, pageBoundsHundredths)
                ? ToMillimeters(clipInMillimeters)
                : clipInMillimeters;
        }

        return ToMillimeters(
            new RectangleF(0f, 0f, settingsPrintableAreaHundredths.Width, settingsPrintableAreaHundredths.Height)
        );
    }

    /// <summary>
    /// Resolves the printable area in millimetres from what a printer reports for the sheet itself, in the
    /// frame the page uses. A driver states its printable area for the media as it sits in the printer, so a
    /// landscape page has to have the sides and margins swapped: asking the page settings is what the print
    /// preview does instead of opening a device context, whose clip can be either frame depending on the
    /// driver.
    /// </summary>
    /// <param name="printableAreaHundredths">The page settings' printable area, in hundredths of an inch.</param>
    /// <param name="landscape">Whether the page is turned on its side.</param>
    /// <returns>The area the printer will mark, in millimetres, measured from the page's own corner.</returns>
    public static RectangleF ResolvePrintableArea(
        RectangleF printableAreaHundredths,
        bool landscape
    )
    {
        var x = landscape ? printableAreaHundredths.Y : printableAreaHundredths.X;
        var y = landscape ? printableAreaHundredths.X : printableAreaHundredths.Y;
        var width = landscape ? printableAreaHundredths.Height : printableAreaHundredths.Width;
        var height = landscape ? printableAreaHundredths.Width : printableAreaHundredths.Height;

        return ToMillimeters(new RectangleF(x, y, width, height));
    }

    /// <summary>
    /// Resolves a printable area that carries no margin offset, in the frame the page uses.
    /// </summary>
    /// <param name="printableAreaHundredths">The printable area's width and height, in hundredths of an inch.</param>
    /// <param name="landscape">Whether the page is turned on its side.</param>
    /// <returns>The area the printer will mark, in millimetres, anchored at the page's corner.</returns>
    public static RectangleF ResolvePrintableArea(SizeF printableAreaHundredths, bool landscape) =>
        ResolvePrintableArea(
            new RectangleF(0f, 0f, printableAreaHundredths.Width, printableAreaHundredths.Height),
            landscape
        );

    /// <summary>True when an area is big enough, and finite enough, to draw into.</summary>
    /// <param name="areaMillimeters">The area to test.</param>
    public static bool IsUsable(RectangleF areaMillimeters) =>
        areaMillimeters.Width > 1f
        && areaMillimeters.Height > 1f
        && !float.IsNaN(areaMillimeters.Width)
        && !float.IsNaN(areaMillimeters.Height)
        && !float.IsInfinity(areaMillimeters.Width)
        && !float.IsInfinity(areaMillimeters.Height);

    /// <summary>
    /// True when an area read in millimetres is really the page measured in hundredths of an inch: a
    /// genuine millimetre clip always fits inside the page, which is 3.937 times smaller in those units.
    /// </summary>
    /// <param name="areaMillimeters">The clip read while the unit was millimetres.</param>
    /// <param name="pageBoundsHundredths">The page bounds, in hundredths of an inch.</param>
    public static bool IsHundredthsOfInch(RectangleF areaMillimeters, Rectangle pageBoundsHundredths)
    {
        var pageWidthMm = pageBoundsHundredths.Width * HundredthsOfInchToMillimeters;
        var pageHeightMm = pageBoundsHundredths.Height * HundredthsOfInchToMillimeters;

        return pageWidthMm > 0f
            && pageHeightMm > 0f
            && (
                areaMillimeters.Width > pageWidthMm * HundredthsOfInchSlack
                || areaMillimeters.Height > pageHeightMm * HundredthsOfInchSlack
            );
    }

    /// <summary>Converts a rectangle in hundredths of an inch to millimetres.</summary>
    /// <param name="hundredthsOfInch">The rectangle to convert.</param>
    public static RectangleF ToMillimeters(RectangleF hundredthsOfInch) =>
        new(
            hundredthsOfInch.X * HundredthsOfInchToMillimeters,
            hundredthsOfInch.Y * HundredthsOfInchToMillimeters,
            hundredthsOfInch.Width * HundredthsOfInchToMillimeters,
            hundredthsOfInch.Height * HundredthsOfInchToMillimeters
        );
}
