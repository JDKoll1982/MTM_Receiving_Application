using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Turns one page of a print job — the metafile <see cref="System.Drawing.Printing.PreviewPrintController"/>
/// produces — into the bitmap the preview window shows.
/// </summary>
/// <remarks>
/// A preview page is recorded in the printer's own device pixels, so a Letter sheet arrives as something
/// like 6599 x 5112 at 600 dpi. Drawing that straight into an image and handing it to the window makes it a
/// 6599 pixel wide picture of the top-left corner of the page; the sheet is only 11 inches across. This
/// rasterises at a fixed, readable resolution from the page's physical size, and paints the paper first, so
/// the preview looks like the sheet the printer receives rather than a transparent frame.
/// </remarks>
public static class Helper_PreviewPageImage
{
    /// <summary>The resolution a preview page is rasterised at: sharp on screen, cheap to build.</summary>
    public const float DefaultDotsPerInch = 150f;

    /// <summary>The most pixels a preview page may have on one side, so a very large sheet stays small.</summary>
    public const int MaximumPixelsPerSide = 4000;

    private const float FallbackDotsPerInch = 96f;

    /// <summary>
    /// Rasterises one preview page onto white paper, sized by the page's physical size rather than its
    /// device pixels.
    /// </summary>
    /// <param name="page">The page the print controller produced.</param>
    /// <param name="dotsPerInch">The resolution to rasterise at, held to a range a screen can use.</param>
    /// <returns>A bitmap of the whole page, with the paper painted white.</returns>
    /// <exception cref="ArgumentNullException">The page is missing.</exception>
    public static Bitmap Render(Image page, float dotsPerInch = DefaultDotsPerInch)
    {
        ArgumentNullException.ThrowIfNull(page);

        var dpi = Math.Clamp(dotsPerInch, 72f, 600f);
        var (width, height) = ResolvePixelSize(page, dpi);

        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);

        try
        {
            bitmap.SetResolution(dpi, dpi);

            using var graphics = Graphics.FromImage(bitmap);

            graphics.Clear(Color.White);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.DrawImage(page, new Rectangle(0, 0, width, height));

            return bitmap;
        }
        catch (Exception)
        {
            bitmap.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Rasterises one preview page and encodes it as a PNG in a memory stream positioned at the start.
    /// </summary>
    /// <remarks>
    /// The PNG is written to a plain <see cref="MemoryStream"/> rather than a WinRT stream adapter:
    /// GDI+ can leave the adapter's final partial buffer unflushed, so a page whose PNG passes the
    /// adapter's buffer size is handed to the window truncated.
    /// </remarks>
    /// <param name="page">The page the print controller produced.</param>
    /// <param name="dotsPerInch">The resolution to rasterise at, held to a range a screen can use.</param>
    /// <returns>A stream holding the complete PNG, positioned at byte zero.</returns>
    /// <exception cref="ArgumentNullException">The page is missing.</exception>
    public static MemoryStream EncodePng(Image page, float dotsPerInch = DefaultDotsPerInch)
    {
        using var bitmap = Render(page, dotsPerInch);
        var stream = new MemoryStream();

        try
        {
            bitmap.Save(stream, ImageFormat.Png);
            stream.Position = 0;
            return stream;
        }
        catch (Exception)
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>
    /// The bitmap size for a page: its physical size at the chosen resolution, held under
    /// <see cref="MaximumPixelsPerSide"/> so a plotter-sized sheet cannot allocate a wall of memory.
    /// </summary>
    /// <param name="page">The page the print controller produced.</param>
    /// <param name="dotsPerInch">The resolution the page will be rasterised at.</param>
    /// <returns>The width and height in pixels.</returns>
    public static (int Width, int Height) ResolvePixelSize(Image page, float dotsPerInch)
    {
        ArgumentNullException.ThrowIfNull(page);

        var dpi = Math.Clamp(dotsPerInch, 72f, 600f);
        var horizontal = page.HorizontalResolution > 0 ? page.HorizontalResolution : FallbackDotsPerInch;
        var vertical = page.VerticalResolution > 0 ? page.VerticalResolution : FallbackDotsPerInch;

        var width = Math.Max(1d, page.Width / horizontal * dpi);
        var height = Math.Max(1d, page.Height / vertical * dpi);

        var largest = Math.Max(width, height);

        if (largest > MaximumPixelsPerSide)
        {
            var shrink = MaximumPixelsPerSide / largest;
            width *= shrink;
            height *= shrink;
        }

        return (
            Math.Max(1, (int)Math.Round(width)),
            Math.Max(1, (int)Math.Round(height))
        );
    }
}
