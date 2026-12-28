using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Lays a table-shaped document out into pages, once, for both the preview and the printer, so a page
/// shown and a page printed cannot differ (FR-003, FR-019, FR-078).
/// </summary>
/// <remarks>
/// The layout is computed before anything is drawn, into a <see cref="Model_PrintTablePlan"/>. That is
/// what makes the page count and the fit answerable without a printer, which the page indicator and the
/// range check both need, and it is why a clipping regression shows up as geometry in a test rather than
/// as a sheet somebody has to look at.
/// </remarks>
public static class Helper_SharedPrintTablePageRenderer
{
    /// <summary>The height of one body line, in millimetres.</summary>
    public const float BodyHeightMm = 4.8f;

    /// <summary>The height of a table row, in millimetres.</summary>
    public const float RowHeightMm = 5.6f;

    /// <summary>The height of a table's heading row, in millimetres.</summary>
    public const float HeaderHeightMm = 6.2f;

    /// <summary>The space left for a footer, in millimetres.</summary>
    private const float FooterHeightMm = 8f;

    /// <summary>The space between a cell's frame and its text, in millimetres.</summary>
    private const float CellPaddingMm = 1.2f;

    /// <summary>The header the corrections column prints.</summary>
    public const string CorrectionsHeader = "Corrections";

    /// <summary>The width the corrections column takes when the options name none.</summary>
    public const float DefaultCorrectionsWidthMm = 25f;

    /// <summary>
    /// Lays the document out into pages.
    /// </summary>
    /// <param name="document">The document to lay out; its blocks flow in the order given.</param>
    /// <param name="options">The operator's columns, order, sort and corrections.</param>
    /// <param name="area">The page area to fill, in millimetres from the page's corner.</param>
    /// <param name="pageSize">
    /// The physical sheet size in millimetres, when the caller knows it. The reference-book profile uses it
    /// to place its safe insets relative to the paper edges; ordinary tables ignore it.
    /// </param>
    /// <returns>The plan, with no pages when there is nothing to print.</returns>
    public static Model_PrintTablePlan BuildPlan(
        Model_PrintDocument document,
        Model_PrintOptions options,
        RectangleF area,
        SizeF? pageSize = null
    )
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(options);

        var blocks = document.Blocks ?? (Model_PrintBlock[])[];

        if (blocks.Count == 0 || area.Width <= 0f || area.Height <= 0f)
        {
            return new Model_PrintTablePlan((Model_PrintTablePage[])[]);
        }

        if (blocks.Any(block => block.Kind == Enum_PrintBlockKind.ReferenceBook))
        {
            return Helper_ReferenceBookPagePlanner.Build(document, area, pageSize);
        }

        var pages = new List<Model_PrintTablePage>();
        var items = new List<Model_PrintTableItem>();
        var y = area.Top;
        var anyContent = false;

        var footerForPage = (string?)null;

        void FinishPage()
        {
            if (items.Count == 0)
            {
                return;
            }

            pages.Add(new Model_PrintTablePage(items.ToList(), footerForPage));
            items.Clear();
            footerForPage = null;
            y = area.Top;
        }

        foreach (var block in blocks)
        {
            if (block.StartsNewPage && anyContent)
            {
                FinishPage();
            }

            var footer = block.Kind == Enum_PrintBlockKind.Table ? block.Footer : null;
            var bottom = area.Bottom - (footer is null ? 0f : FooterHeightMm);

            switch (block.Kind)
            {
                case Enum_PrintBlockKind.Text:
                {
                    var height = HeightFor(block.Style);

                    if (y + height > bottom && items.Count > 0)
                    {
                        FinishPage();
                    }

                    items.Add(
                        new Model_PrintTableItem(
                            Enum_PrintTableItemKind.Text,
                            new RectangleF(area.Left, y, area.Width, height),
                            block.Text ?? string.Empty,
                            block.Style
                        )
                    );

                    y += height;
                    anyContent = true;
                    break;
                }

                case Enum_PrintBlockKind.Image:
                {
                    var width =
                        block.WidthMm > 0f ? Math.Min(block.WidthMm, area.Width) : area.Width;
                    var height = ImageHeightFor(block, width);

                    if (y + height > bottom && items.Count > 0)
                    {
                        FinishPage();
                    }

                    // A picture taller than what is left is scaled down on both sides, so it keeps its
                    // proportions instead of being squashed into the space that is left.
                    var available = bottom - y;

                    if (height > available && available > 0f && height > 0f)
                    {
                        var scale = available / height;
                        width *= scale;
                        height = available;
                    }

                    var left = area.Left + Math.Max(0f, (area.Width - width) / 2f);

                    items.Add(
                        new Model_PrintTableItem(
                            Enum_PrintTableItemKind.Image,
                            new RectangleF(left, y, width, height),
                            block.Caption,
                            Image: block.Image
                        )
                    );

                    y += height;
                    anyContent = true;
                    break;
                }

                case Enum_PrintBlockKind.Table:
                {
                    var columns = ResolveColumns(block, options);

                    if (columns.Count == 0)
                    {
                        break;
                    }

                    var widths = ResolveWidths(columns, area.Width);
                    var rows = ResolveRows(block, options, columns);

                    footerForPage = footer;

                    if (y + HeaderHeightMm > bottom && items.Count > 0)
                    {
                        FinishPage();
                        footerForPage = footer;
                    }

                    items.Add(HeaderItem(columns, widths, area.Left, area.Width, y));
                    y += HeaderHeightMm;

                    foreach (var row in rows)
                    {
                        if (y + RowHeightMm > bottom)
                        {
                            FinishPage();
                            footerForPage = footer;

                            items.Add(HeaderItem(columns, widths, area.Left, area.Width, y));
                            y += HeaderHeightMm;
                        }

                        items.Add(
                            new Model_PrintTableItem(
                                Enum_PrintTableItemKind.TableRow,
                                new RectangleF(area.Left, y, area.Width, RowHeightMm),
                                    Cells: CellsFor(widths, row, area.Left, columns)
                            )
                        );

                        y += RowHeightMm;
                    }

                    anyContent = true;
                    break;
                }
            }
        }

        FinishPage();

        for (var index = 0; index < pages.Count; index++)
        {
            var page = pages[index];

            if (page.Footer is null)
            {
                continue;
            }

            var footerItem = new Model_PrintTableItem(
                Enum_PrintTableItemKind.Footer,
                new RectangleF(area.Left, area.Bottom - FooterHeightMm, area.Width, FooterHeightMm),
                page.Footer
            );

            pages[index] = page with { Items = page.Items.Append(footerItem).ToList() };
        }

        return new Model_PrintTablePlan(pages);
    }

    /// <summary>
    /// Draws one page of the plan.
    /// </summary>
    /// <param name="graphics">The page's surface; its unit is set to millimetres for the drawing.</param>
    /// <param name="plan">The plan the page belongs to.</param>
    /// <param name="pageIndex">Which page, counted from zero.</param>
    public static void Draw(Graphics graphics, Model_PrintTablePlan plan, int pageIndex)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(plan);

        if (pageIndex < 0 || pageIndex >= plan.Pages.Count)
        {
            return;
        }

        var page = plan.Pages[pageIndex];

        if (page.Reference is not null)
        {
            Helper_ReferenceBookPageRenderer.Draw(graphics, page.Reference);
            return;
        }

        var previousUnit = graphics.PageUnit;
        graphics.PageUnit = GraphicsUnit.Millimeter;

        try
        {
            foreach (var item in page.Items)
            {
                switch (item.Kind)
                {
                    case Enum_PrintTableItemKind.Text:
                    case Enum_PrintTableItemKind.Footer:
                        DrawLine(graphics, item);
                        break;

                    case Enum_PrintTableItemKind.Image:
                        DrawImageItem(graphics, item);
                        break;

                    default:
                        DrawCells(graphics, item);
                        break;
                }
            }
        }
        finally
        {
            graphics.PageUnit = previousUnit;
        }
    }

    /// <summary>
    /// The visible columns in on-screen order, with the corrections column last when it was asked for.
    /// At least one column always remains.
    /// </summary>
    /// <param name="block">The table block.</param>
    /// <param name="options">The operator's choices.</param>
    /// <returns>The columns to print.</returns>
    public static IReadOnlyList<Model_PrintColumn> ResolveColumns(
        Model_PrintBlock block,
        Model_PrintOptions options
    )
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(options);

        var all = block.Columns ?? (Model_PrintColumn[])[];

        if (all.Count == 0)
        {
            return (Model_PrintColumn[])[];
        }

        var visible = options.VisibleColumns ?? (string[])[];
        var chosen = new List<Model_PrintColumn>();

        if (visible.Count == 0)
        {
            chosen.AddRange(all);
        }
        else
        {
            foreach (var key in visible)
            {
                var column = all.FirstOrDefault(candidate => candidate.Key == key);

                if (column is not null)
                {
                    chosen.Add(column);
                }
            }
        }

        if (chosen.Count == 0)
        {
            chosen.AddRange(all);
        }

        if (options.IncludeCorrectionsColumn)
        {
            var width =
                options.CorrectionsColumnWidthMm > 0f
                    ? options.CorrectionsColumnWidthMm
                    : DefaultCorrectionsWidthMm;

            chosen.Add(new Model_PrintColumn(CorrectionsHeader, CorrectionsHeader, width, false));
        }

        return chosen;
    }

    /// <summary>
    /// The rows in the order they print: sorted by the chosen column, or by the first visible column
    /// when the chosen one is no longer visible, with one cell per visible column.
    /// </summary>
    /// <param name="block">The table block.</param>
    /// <param name="options">The operator's choices.</param>
    /// <param name="columns">The visible columns, in on-screen order.</param>
    /// <returns>The rows to print.</returns>
    public static IReadOnlyList<IReadOnlyList<string>> ResolveRows(
        Model_PrintBlock block,
        Model_PrintOptions options,
        IReadOnlyList<Model_PrintColumn> columns
    )
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(columns);

        var source = block.Rows ?? (IReadOnlyList<string>[])[];
        var all = block.Columns ?? (Model_PrintColumn[])[];
        var corrections = options.IncludeCorrectionsColumn;

        var projected = new List<IReadOnlyList<string>>(source.Count);

        foreach (var row in source)
        {
            var cells = new List<string>(columns.Count);

            foreach (var column in columns)
            {
                if (corrections && column.Key == CorrectionsHeader)
                {
                    cells.Add(string.Empty);
                    continue;
                }

                var index = IndexOf(all, column.Key);
                cells.Add(index >= 0 && index < row.Count ? row[index] : string.Empty);
            }

            projected.Add(cells);
        }

        var sortKey = options.SortColumnKey;

        if (string.IsNullOrWhiteSpace(sortKey))
        {
            return projected;
        }

        var sortIndex = IndexOf(columns, sortKey);

        // A sort whose column was hidden falls back to the first visible column rather than sorting by
        // something the operator cannot see.
        if (sortIndex < 0)
        {
            sortIndex = 0;
        }

        var ordered = projected
            .OrderBy(row => row[sortIndex], StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (options.SortDescending)
        {
            ordered.Reverse();
        }

        return ordered;
    }

    /// <summary>
    /// Column widths that add up to the page: fixed widths are kept where they fit and the rest share
    /// what is left; when the fixed widths alone overflow, the whole set is scaled down so nothing is
    /// clipped.
    /// </summary>
    /// <param name="columns">The columns to measure.</param>
    /// <param name="pageWidth">The width available, in millimetres.</param>
    /// <returns>One width per column, in millimetres.</returns>
    public static IReadOnlyList<float> ResolveWidths(
        IReadOnlyList<Model_PrintColumn> columns,
        float pageWidth
    )
    {
        ArgumentNullException.ThrowIfNull(columns);

        var widths = new float[columns.Count];

        if (columns.Count == 0 || pageWidth <= 0f)
        {
            return widths;
        }

        var fixedTotal = columns.Where(column => column.WidthMm > 0f).Sum(column => column.WidthMm);
        var flexible = columns.Count(column => column.WidthMm <= 0f);
        var share = flexible > 0 ? Math.Max(0f, pageWidth - fixedTotal) / flexible : 0f;

        for (var index = 0; index < columns.Count; index++)
        {
            widths[index] = columns[index].WidthMm > 0f ? columns[index].WidthMm : share;
        }

        var total = widths.Sum();

        if (total <= 0f)
        {
            for (var index = 0; index < widths.Length; index++)
            {
                widths[index] = pageWidth / columns.Count;
            }

            return widths;
        }

        if (total > pageWidth)
        {
            var scale = pageWidth / total;

            for (var index = 0; index < widths.Length; index++)
            {
                widths[index] *= scale;
            }
        }

        return widths;
    }

    /// <summary>The height of a text block's line, in millimetres.</summary>
    /// <param name="style">The type ramp role.</param>
    /// <returns>The height.</returns>
    public static float HeightFor(Enum_PrintTextStyle style) =>
        style switch
        {
            Enum_PrintTextStyle.Title => BodyHeightMm * 2.2f,
            Enum_PrintTextStyle.Subtitle => BodyHeightMm * 1.5f,
            _ => BodyHeightMm,
        };

    /// <summary>
    /// The point size a text item is drawn at, so the sheet and the saved PDF set the same type.
    /// </summary>
    /// <param name="style">The type ramp role.</param>
    /// <returns>The size in points.</returns>
    public static float PointSizeFor(Enum_PrintTextStyle style)
    {
        // A capital letter is about 72% of the em, and there are 72 points to 25.4 millimetres.
        var points = (float)(HeightFor(style) * 0.72 * 72 / 25.4);

        return Math.Max(6f, points);
    }

    private static Model_PrintTableItem HeaderItem(
        IReadOnlyList<Model_PrintColumn> columns,
        IReadOnlyList<float> widths,
        float left,
        float width,
        float top
    )
    {
        var heads = columns.Select(column => column.Header).ToList();

        return new Model_PrintTableItem(
            Enum_PrintTableItemKind.TableHeader,
            new RectangleF(left, top, width, HeaderHeightMm),
            Cells: CellsFor(widths, heads, left, columns)
        );
    }

    private static List<Model_PrintTableCell> CellsFor(
        IReadOnlyList<float> widths,
        IReadOnlyList<string> texts,
        float left,
        IReadOnlyList<Model_PrintColumn>? columns
    )
    {
        var cells = new List<Model_PrintTableCell>(widths.Count);
        var x = left;

        for (var index = 0; index < widths.Count; index++)
        {
            cells.Add(
                new Model_PrintTableCell(
                    new RectangleF(x, 0f, widths[index], RowHeightMm),
                    index < texts.Count ? texts[index] : string.Empty,
                    columns is not null && index < columns.Count && columns[index].AlignRight
                )
            );

            x += widths[index];
        }

        return cells;
    }

    private static void DrawLine(Graphics graphics, Model_PrintTableItem item)
    {
        using var font = FontFor(item.Style);
        using var brush = new SolidBrush(Color.Black);

        graphics.DrawString(
            item.Text ?? string.Empty,
            font,
            brush,
            item.Bounds,
            new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap,
            }
        );
    }

    private static void DrawImageItem(Graphics graphics, Model_PrintTableItem item)
    {
        using var image = Decode(item.Image);

        if (image is null)
        {
            return;
        }

        graphics.DrawImage(image, item.Bounds);
    }

    private static void DrawCells(Graphics graphics, Model_PrintTableItem item)
    {
        if (item.Cells is null)
        {
            return;
        }

        using var font = FontFor(Enum_PrintTextStyle.Body);
        using var brush = new SolidBrush(Color.Black);
        using var pen = new Pen(Color.Black, 0.2f);

        foreach (var cell in item.Cells)
        {
            var frame = new RectangleF(
                cell.Bounds.Left,
                item.Bounds.Top,
                cell.Bounds.Width,
                item.Bounds.Height
            );

            graphics.DrawString(
                cell.Text,
                font,
                brush,
                RectangleF.Inflate(frame, -CellPaddingMm, 0f),
                new StringFormat
                {
                    Alignment = cell.AlignRight ? StringAlignment.Far : StringAlignment.Near,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap,
                }
            );
        }

        graphics.DrawLine(
            pen,
            item.Bounds.Left,
            item.Bounds.Bottom,
            item.Bounds.Right,
            item.Bounds.Bottom
        );
    }

    private static int IndexOf(IReadOnlyList<Model_PrintColumn> columns, string key)
    {
        for (var index = 0; index < columns.Count; index++)
        {
            if (columns[index].Key == key)
            {
                return index;
            }
        }

        return -1;
    }

    private static Font FontFor(Enum_PrintTextStyle style) =>
        new(
            "Segoe UI",
            PointSizeFor(style),
            style == Enum_PrintTextStyle.Body ? FontStyle.Regular : FontStyle.Bold,
            GraphicsUnit.Point
        );

    private static float ImageHeightFor(Model_PrintBlock block, float width)
    {
        var target = block.WidthMm > 0f ? Math.Min(block.WidthMm, width) : width;

        using var image = Decode(block.Image);

        if (image is null || image.Width <= 0)
        {
            return target * 0.6f;
        }

        return target * image.Height / image.Width;
    }

    private static Image? Decode(byte[]? png)
    {
        if (png is null || png.Length == 0)
        {
            return null;
        }

        try
        {
            return Image.FromStream(new MemoryStream(png, writable: false));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
