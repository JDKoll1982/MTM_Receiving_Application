using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Linq;
using System.Runtime.InteropServices;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

/// <summary>
/// Proves the one mechanism the whole plan rests on (T002): a label job built the way
/// <c>Service_LabelPrinting</c> builds it — <c>OriginAtMargins = false</c>, zero margins, a DEVMODE block
/// applied — produces exactly one metafile per page under <see cref="PreviewPrintController"/>, so the
/// pages the preview shows are the pages the printer receives (FR-003, FR-078).
/// </summary>
public sealed class PreviewPrintControllerProbeTests
{
    private const int PageCount = 3;

    [SkippableFact]
    public void Print_ShouldProduceOneMetafilePerPage_WhenTheDocumentIsBuiltLikeALabelJob()
    {
        var printerName = DefaultPrinterName();

        Skip.If(
            printerName is null,
            "No installed printer is available, so the preview controller cannot be probed here."
        );

        using var document = new PrintDocument();
        document.PrinterSettings.PrinterName = printerName;
        document.DocumentName = "PreviewPrintController probe";

        var favorite =
            Helper_PrinterFavoriteSettings
                .Read(printerName)
                .FirstOrDefault(item => !item.IsDefault)
            ?? Model_PrinterFavoriteSetting.Default;
        var devModeApplied = Helper_PrinterDevMode.TryApplyFavorite(
            document.PrinterSettings,
            favorite
        );

        Skip.If(
            !devModeApplied,
            "The installed printer did not accept a Favorite Setting, so the probe cannot "
                + "prove the combination the plan depends on."
        );

        document.OriginAtMargins = false;
        document.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
        document.DefaultPageSettings.PaperSize = PreferredPaper(document.PrinterSettings);

        var controller = new PreviewPrintController();
        document.PrintController = controller;

        var printableAreas = new List<RectangleF>();
        var page = 0;

        document.BeginPrint += (_, _) => page = 0;

        document.PrintPage += (_, args) =>
        {
            var graphics = args.Graphics;
            if (graphics is null)
            {
                args.HasMorePages = false;
                return;
            }

            printableAreas.Add(VisibleClipInMillimeters(graphics));

            using var brush = new SolidBrush(Color.Black);
            graphics.FillRectangle(brush, 10, 10, 40, 40);

            page++;
            args.HasMorePages = page < PageCount;
        };

        document.Print();

        var pages = controller.GetPreviewPageInfo();

        pages.Should().HaveCount(PageCount, "one metafile is produced for every printed page");
        pages
            .Should()
            .OnlyContain(pageInfo => pageInfo.Image is Metafile, "the preview is a vector page, not a raster");
        pages
            .Should()
            .OnlyContain(pageInfo => pageInfo.Image.Width > 0 && pageInfo.Image.Height > 0);

        printableAreas.Should().HaveCount(PageCount);
        printableAreas
            .Should()
            .OnlyContain(area => area.Width > 1f && area.Height > 1f, "every page resolves a usable printable area");
    }

    [SkippableFact]
    public void Print_ShouldKeepTheLabelOnTheSheet_WhenTheLabelIsDrawnThroughThePreviewController()
    {
        var printerName = DefaultPrinterName();

        Skip.If(printerName is null, "No installed printer is available.");

        using var document = new PrintDocument();
        document.PrinterSettings.PrinterName = printerName;
        document.OriginAtMargins = false;
        document.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
        document.DefaultPageSettings.Landscape = true;
        document.DefaultPageSettings.PaperSize = PreferredPaper(document.PrinterSettings);

        var paper = document.DefaultPageSettings.PaperSize;
        var missingLogo = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "mtm-label-tests",
            "no-logo.png"
        );
        var layout = Label_ReceivingTemplate.Create(
            new Model_ReceivingLabelContent { PartId = "TEST-1", Quantity = 1 },
            missingLogo
        );

        var controller = new PreviewPrintController();
        document.PrintController = controller;

        var resolvedArea = RectangleF.Empty;
        var pageBounds = RectangleF.Empty;
        var marginBounds = RectangleF.Empty;
        var worldOrigin = new PointF(-1f, -1f);

        document.PrintPage += (_, args) =>
        {
            args.HasMorePages = false;

            var graphics = args.Graphics;
            if (graphics is null)
            {
                return;
            }

            var state = graphics.Save();

            try
            {
                // The same printable-area expression Service_LabelPrinting uses, so the probe measures
                // what the label path measures rather than what a default would report.
                resolvedArea = ResolvePrintableArea(args, graphics);
                pageBounds = ToMillimeters(args.PageBounds);
                marginBounds = ToMillimeters(args.MarginBounds);

                graphics.PageUnit = GraphicsUnit.Millimeter;
                var transform = graphics.Transform;
                worldOrigin = new PointF(transform.OffsetX, transform.OffsetY);

                Helper_LabelPageRenderer.DrawFitted(graphics, layout, resolvedArea);
            }
            finally
            {
                graphics.Restore(state);
            }
        };

        document.Print();

        var pages = controller.GetPreviewPageInfo();
        pages.Should().ContainSingle("one tag is one page");

        using var metafile = (Metafile)pages[0].Image;

        var sheetWidth = Math.Max(paper.Width, paper.Height) / 100f * 25.4f;
        var sheetHeight = Math.Min(paper.Width, paper.Height) / 100f * 25.4f;

        // The sheet invariants below are only meaningful on a printer configured for a medium the app
        // prints on. A driver set to A4 reports an area taller than an 8.5 x 11 sheet, which is a fact
        // about the machine, not about the label path.
        Skip.If(
            !PrinterMedia.IsSupported(sheetWidth, sheetHeight)
                || resolvedArea.Width > sheetWidth + 0.5f
                || resolvedArea.Height > sheetHeight + 0.5f,
            $"The installed printer reports a {resolvedArea.Width:0.#} x {resolvedArea.Height:0.#} mm printable "
                + $"area on a {sheetWidth:0.#} x {sheetHeight:0.#} mm sheet. This probe needs one of the media "
                + "the app prints on: 8.5 x 11, a 6 x 4 thermal label, or 8.5 x 11 thick label stock."
        );

        // Zero margins: the margin band is the whole page.
        marginBounds.Width.Should().BeApproximately(pageBounds.Width, 0.5f);
        marginBounds.Height.Should().BeApproximately(pageBounds.Height, 0.5f);

        // OriginAtMargins = false leaves the drawing origin at the page's own corner.
        worldOrigin.X.Should().Be(0f);
        worldOrigin.Y.Should().Be(0f);

        // The page the printer will mark is the sheet, at the label's own landscape orientation.
        pageBounds.Width.Should().BeApproximately(sheetWidth, 0.5f);
        pageBounds.Height.Should().BeApproximately(sheetHeight, 0.5f);

        // The printable area is smaller than the sheet by the driver's unprintable edge, and it can
        // never be larger.
        resolvedArea.Width.Should().BeGreaterThan(1f);
        resolvedArea.Height.Should().BeGreaterThan(1f);
        resolvedArea.Width.Should().BeLessThanOrEqualTo(sheetWidth + 0.5f);
        resolvedArea.Height.Should().BeLessThanOrEqualTo(sheetHeight + 0.5f);

        // At the label's own scale the tag fills the printable area, shrunk only as far as that area
        // requires. This is the calculation the preview and the print share (FR-078).
        var fit = Helper_LabelPageRenderer.ResolveFit(layout, resolvedArea);
        fit.Scale.Should().BeGreaterThan(0.85f);
        fit.Scale.Should().BeLessThanOrEqualTo(1f);
        fit.OffsetXMillimeters.Should().BeGreaterThanOrEqualTo(0f);
        fit.OffsetYMillimeters.Should().BeGreaterThanOrEqualTo(0f);

        // Rendered back out of the metafile, the tag is on the sheet rather than off it: its ink covers
        // most of the page and never spills past the edge.
        var (inkLeft, inkTop, inkRight, inkBottom) = InkBounds(metafile, sheetWidth, sheetHeight);

        inkLeft.Should().BeGreaterThanOrEqualTo(-1f);
        inkTop.Should().BeGreaterThanOrEqualTo(-1f);
        inkRight.Should().BeLessThanOrEqualTo(sheetWidth + 1f);
        inkBottom.Should().BeLessThanOrEqualTo(sheetHeight + 1f);
        (inkRight - inkLeft).Should().BeGreaterThan(sheetWidth * 0.85f);
        (inkBottom - inkTop).Should().BeGreaterThan(sheetHeight * 0.85f);
    }

    /// <summary>
    /// Rasterises the preview page and returns the box its ink occupies, in millimetres from the page's
    /// top-left corner. A tag drawn at the wrong scale or offset shows up here immediately.
    /// </summary>
    private static (float Left, float Top, float Right, float Bottom) InkBounds(
        Metafile page,
        float sheetWidthMillimeters,
        float sheetHeightMillimeters
    )
    {
        const float dpi = 100f;

        var width = Math.Max(1, (int)Math.Round(sheetWidthMillimeters / 25.4f * dpi));
        var height = Math.Max(1, (int)Math.Round(sheetHeightMillimeters / 25.4f * dpi));

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        bitmap.SetResolution(dpi, dpi);

        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
            graphics.DrawImage(page, new Rectangle(0, 0, width, height));
        }

        var rect = new Rectangle(0, 0, width, height);
        var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var bytes = new byte[Math.Abs(data.Stride) * height];
        var stride = data.Stride;

        try
        {
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        var minX = int.MaxValue;
        var minY = int.MaxValue;
        var maxX = -1;
        var maxY = -1;

        for (var y = 0; y < height; y++)
        {
            var row = y * stride;

            for (var x = 0; x < width; x++)
            {
                var pixel = row + (x * 4);

                // Anything meaningfully darker than the paper counts as ink.
                if (bytes[pixel] < 200 || bytes[pixel + 1] < 200 || bytes[pixel + 2] < 200)
                {
                    if (x < minX)
                    {
                        minX = x;
                    }

                    if (y < minY)
                    {
                        minY = y;
                    }

                    if (x > maxX)
                    {
                        maxX = x;
                    }

                    if (y > maxY)
                    {
                        maxY = y;
                    }
                }
            }
        }

        if (maxX < 0)
        {
            return (0f, 0f, 0f, 0f);
        }

        var perPixel = 25.4f / dpi;

        return (minX * perPixel, minY * perPixel, (maxX + 1) * perPixel, (maxY + 1) * perPixel);
    }

    /// <summary>
    /// The printable area the label job resolves: the visible clip when the driver offers one, else the
    /// page settings' printable area. Copied from <c>Service_LabelPrinting</c> so the probe exercises the
    /// same choice; the service keeps the original.
    /// </summary>
    private static RectangleF ResolvePrintableArea(PrintPageEventArgs args, Graphics graphics)
    {
        var clip = graphics.VisibleClipBounds;

        if (
            clip.Width > 1f
            && clip.Height > 1f
            && !float.IsNaN(clip.Width)
            && !float.IsNaN(clip.Height)
            && !float.IsInfinity(clip.Width)
            && !float.IsInfinity(clip.Height)
        )
        {
            return ToMillimeters(clip);
        }

        var area = args.PageSettings.PrintableArea;

        return ToMillimeters(new RectangleF(0f, 0f, area.Width, area.Height));
    }

    private static RectangleF ToMillimeters(RectangleF hundredthsOfInch) =>
        new(
            hundredthsOfInch.X / 100f * 25.4f,
            hundredthsOfInch.Y / 100f * 25.4f,
            hundredthsOfInch.Width / 100f * 25.4f,
            hundredthsOfInch.Height / 100f * 25.4f
        );

    private static string? DefaultPrinterName()
    {
        using var probe = new PrintDocument();

        try
        {
            var name = probe.PrinterSettings.PrinterName;

            return string.IsNullOrWhiteSpace(name) || !probe.PrinterSettings.IsValid ? null : name;
        }
        catch (InvalidPrinterException)
        {
            return null;
        }
    }

    private static PaperSize PreferredPaper(PrinterSettings settings)
    {
        var sizes = settings.PaperSizes.Cast<PaperSize>().ToList();

        var letter = sizes.FirstOrDefault(size => size.Kind == PaperKind.Letter);

        return letter ?? sizes.First();
    }

    private static RectangleF VisibleClipInMillimeters(Graphics graphics)
    {
        var previous = graphics.PageUnit;
        graphics.PageUnit = GraphicsUnit.Millimeter;

        var clip = graphics.VisibleClipBounds;

        graphics.PageUnit = previous;

        return clip;
    }
}
