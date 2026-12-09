using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.LotCodeCard;

/// <summary>
/// The cut-out lot code card sheet: one 8.5 x 11 inch page holding eight cards, four across and two down,
/// with cut lines between them.
/// </summary>
/// <remarks>
/// Each card carries the part number across the top, the lot's marking — a filled circle with its shape and
/// the words underneath — and the lot along the bottom. There is no heading above the circle, because the
/// card has nothing else on it and a heading there would only take the room the shape needs.
/// <para>
/// The cards are drawn inside the page margin rather than to the paper's edge, so a printer that cannot
/// reach the edge still prints the outer cut lines. A sheet carries the same card eight times, which is why
/// a run asks how many sheets a lot needs rather than how many cards.
/// </para>
/// </remarks>
public static class Label_LotCodeCardTemplate
{
    /// <summary>The label this template prints, as it reads in the print setup.</summary>
    public const string LabelName = "Lot Code Cards";

    /// <summary>This label's stable key.</summary>
    public const string LabelKey = "LotCodeCards";

    /// <summary>The page: 8.5 x 11 inches, portrait.</summary>
    public const double PageWidthMillimeters = 215.9;

    /// <summary>The page height.</summary>
    public const double PageHeightMillimeters = 279.4;

    /// <summary>How many cards across the sheet.</summary>
    public const int Columns = 4;

    /// <summary>How many cards down the sheet.</summary>
    public const int Rows = 2;

    /// <summary>How many cards one sheet holds.</summary>
    public const int CardsPerSheet = Columns * Rows;

    /// <summary>The margin the card grid keeps from the paper's edge.</summary>
    private const double GridMarginMillimeters = 12.7;

    private const double CardWidthMillimeters =
        (PageWidthMillimeters - (GridMarginMillimeters * 2)) / Columns;

    private const double CardHeightMillimeters =
        (PageHeightMillimeters - (GridMarginMillimeters * 2)) / Rows;

    /// <summary>How far inside its cell a card's own content sits.</summary>
    private const double CardInsetMillimeters = 2.5;

    /// <summary>The thickness of a cut line, which is a cutter's guide rather than a rule.</summary>
    private const double CutLineThicknessMillimeters = 0.15;

    private const double PartCapHeightMillimeters = 6d;

    private const double LotCapHeightMillimeters = 7d;

    private const double MarkDiameterMillimeters = 30d;

    /// <summary>The card sheet, portrait.</summary>
    public static Model_LabelPage Page { get; } = new(PageWidthMillimeters, PageHeightMillimeters);

    /// <summary>
    /// Builds one printed sheet: the same lot's card eight times, with the cut lines around and between
    /// them.
    /// </summary>
    /// <param name="card">The lot the sheet is for.</param>
    /// <returns>The sheet, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The card is missing.</exception>
    public static Model_LabelLayout Create(Model_LotCodeCardContent card)
    {
        ArgumentNullException.ThrowIfNull(card);

        var elements = new List<Model_LabelElement>();

        AddCutLines(elements);

        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                AddCard(elements, card, row, column);
            }
        }

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    /// <summary>
    /// The grid's cut lines: the outer box, three uprights between the columns and one across the middle.
    /// </summary>
    private static void AddCutLines(List<Model_LabelElement> elements)
    {
        var left = GridMarginMillimeters;
        var top = GridMarginMillimeters;
        var right = PageWidthMillimeters - GridMarginMillimeters;
        var bottom = PageHeightMillimeters - GridMarginMillimeters;

        elements.Add(
            Rule("CutTop", left, top, right - left, CutLineThicknessMillimeters)
        );
        elements.Add(
            Rule("CutBottom", left, bottom - CutLineThicknessMillimeters, right - left, CutLineThicknessMillimeters)
        );
        elements.Add(Upright("CutLeft", left, top, bottom - top));
        elements.Add(Upright("CutRight", right - CutLineThicknessMillimeters, top, bottom - top));

        for (var column = 1; column < Columns; column++)
        {
            elements.Add(
                Upright($"CutColumn{column}", left + (CardWidthMillimeters * column), top, bottom - top)
            );
        }

        elements.Add(
            Rule(
                "CutRow",
                left,
                top + CardHeightMillimeters,
                right - left,
                CutLineThicknessMillimeters
            )
        );
    }

    /// <summary>One card's part number, marking and lot, inside its own cell of the grid.</summary>
    /// <remarks>
    /// The first card's two text elements carry the names the pre-print rules look for ("Part ID", which a
    /// label of this print type must carry a value for); the other seven are numbered so a print can still be
    /// traced to the card it came from. Every card prints the same values, so checking the first checks them
    /// all.
    /// </remarks>
    private static void AddCard(
        List<Model_LabelElement> elements,
        Model_LotCodeCardContent card,
        int row,
        int column
    )
    {
        var cellLeft = GridMarginMillimeters + (CardWidthMillimeters * column);
        var cellTop = GridMarginMillimeters + (CardHeightMillimeters * row);
        var contentLeft = cellLeft + CardInsetMillimeters;
        var contentRight = cellLeft + CardWidthMillimeters - CardInsetMillimeters;
        var centreX = cellLeft + (CardWidthMillimeters / 2d);
        var position = (row * Columns) + column + 1;
        var suffix = position == 1 ? string.Empty : $" {position}";

        elements.Add(
            Text(
                $"Part ID{suffix}",
                contentLeft,
                cellTop + CardInsetMillimeters,
                contentRight,
                cellTop + CardInsetMillimeters + (PartCapHeightMillimeters * 2.4),
                PartCapHeightMillimeters,
                card.PartId ?? string.Empty
            )
        );

        if (card.HasLotMark)
        {
            var centreY = cellTop + (CardHeightMillimeters * 0.45);
            var radius = MarkDiameterMillimeters / 2d;

            elements.Add(
                new Model_LabelLotMarkElement
                {
                    Name = $"Lot Mark{suffix}",
                    LeftMillimeters = centreX - radius,
                    TopMillimeters = centreY - radius,
                    RightMillimeters = centreX + radius,
                    BottomMillimeters = centreY + radius,
                    CentreXMillimeters = centreX,
                    CentreYMillimeters = centreY,
                    DiameterMillimeters = MarkDiameterMillimeters,
                    Glyph = card.LotMarkGlyph,
                    FillColor = card.LotMarkFillColor,
                    Caption = card.LotMarkCaption,
                    Heading = string.Empty,
                }
            );
        }

        elements.Add(
            Text(
                $"Lot Number{suffix}",
                contentLeft,
                cellTop + CardHeightMillimeters - CardInsetMillimeters - (LotCapHeightMillimeters * 2.4),
                contentRight,
                cellTop + CardHeightMillimeters - CardInsetMillimeters,
                LotCapHeightMillimeters,
                card.LotNumber ?? string.Empty
            )
        );
    }

    private static Model_LabelTextElement Text(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        double capHeightMillimeters,
        string text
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
                Alignment = Enum_LabelAlignment.Center,
                Bold = true,
            },
        };

    private static Model_LabelLineElement Upright(
        string name,
        double x,
        double top,
        double height
    ) => Rule(name, x, top, CutLineThicknessMillimeters, height);

    private static Model_LabelLineElement Rule(
        string name,
        double left,
        double top,
        double width,
        double height
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = left + width,
            BottomMillimeters = top + height,
            IsDashed = true,
        };
}
