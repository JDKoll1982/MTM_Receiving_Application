using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.LotCodeCard;

/// <summary>
/// The cut-out lot code card sheet: one 11 x 8.5 inch page holding eight cards, four across and two down,
/// with a cut line around every card.
/// </summary>
/// <remarks>
/// This is the sheet the overlay pass printed, kept in its own proportions: the page is landscape, the grid
/// takes the whole sheet inside a quarter-inch trim margin, and each card carries the part across the top,
/// the lot's marking in the middle and the lot number along the bottom. The circle is sized from the card
/// rather than fixed, so it keeps the card's proportions, and the part, lot and caption are sized as
/// fractions of the card's width, which is what made the printed card read at arm's length.
/// <para>
/// A sheet carries the same card eight times, which is why a run asks how many sheets a lot needs rather
/// than how many cards.
/// </para>
/// </remarks>
public static class Label_LotCodeCardTemplate
{
    /// <summary>The label this template prints, as it reads in the print setup.</summary>
    public const string LabelName = "Lot Code Cards";

    /// <summary>This label's stable key.</summary>
    public const string LabelKey = "LotCodeCards";

    /// <summary>The page: 11 x 8.5 inches, landscape, as the overlay card sheet printed.</summary>
    public const double PageWidthMillimeters = 279.4;

    /// <summary>The page height.</summary>
    public const double PageHeightMillimeters = 215.9;

    /// <summary>How many cards across the sheet.</summary>
    public const int Columns = 4;

    /// <summary>How many cards down the sheet.</summary>
    public const int Rows = 2;

    /// <summary>How many cards one sheet holds.</summary>
    public const int CardsPerSheet = Columns * Rows;

    /// <summary>The trimming margin the card grid keeps from the paper's edge, a quarter of an inch.</summary>
    private const double GridMarginMillimeters = 6.35;

    private const double CardWidthMillimeters =
        (PageWidthMillimeters - (GridMarginMillimeters * 2)) / Columns;

    private const double CardHeightMillimeters =
        (PageHeightMillimeters - (GridMarginMillimeters * 2)) / Rows;

    /// <summary>Room inside a card that no text or artwork may enter, so a cut cannot clip the part.</summary>
    private const double CardPaddingMillimeters = 3.556;

    /// <summary>The thickness of a cut line, which is a cutter's guide rather than a rule.</summary>
    private const double CutLineThicknessMillimeters = 0.15;

    /// <summary>The part number's em, as a fraction of the card's width.</summary>
    private const double PartEmFraction = 0.09;

    /// <summary>The lot number's em, as a fraction of the card's width.</summary>
    private const double LotEmFraction = 0.08;

    /// <summary>The caption under the circle's em, as a fraction of the card's width.</summary>
    private const double CaptionEmFraction = 0.055;

    /// <summary>
    /// How much of the card's height the circle may take. The width allows it more, so the height is what
    /// sets it: a circle grown to the card's width would leave the part and the lot nowhere to go.
    /// </summary>
    private const double MarkHeightFraction = 0.42;

    /// <summary>
    /// Arial's capital letters are 1467 of an em's 2048 units, so an em converts to the cap height a label's
    /// text style is measured in.
    /// </summary>
    private const double CapHeightRatio = 1467d / 2048d;

    private const double PartEmMillimeters = CardWidthMillimeters * PartEmFraction;

    private const double LotEmMillimeters = CardWidthMillimeters * LotEmFraction;

    private const double CaptionEmMillimeters = CardWidthMillimeters * CaptionEmFraction;

    /// <summary>
    /// The circle's diameter: the card's width less its padding and a tenth of an inch, or the card's height.
    /// </summary>
    private static double MarkDiameterMillimeters =>
        Math.Min(
            CardWidthMillimeters - (CardPaddingMillimeters * 2) - 2.54,
            CardHeightMillimeters * MarkHeightFraction
        );

    /// <summary>The card sheet, landscape.</summary>
    public static Model_LabelPage Page { get; } = new(PageWidthMillimeters, PageHeightMillimeters);

    /// <summary>
    /// Builds one printed sheet: the same lot's card eight times, with a cut line around each one.
    /// </summary>
    /// <param name="card">The lot the sheet is for.</param>
    /// <returns>The sheet, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The card is missing.</exception>
    public static Model_LabelLayout Create(Model_LotCodeCardContent card)
    {
        ArgumentNullException.ThrowIfNull(card);

        var elements = new List<Model_LabelElement>();

        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                var position = (row * Columns) + column + 1;

                AddCard(elements, card, row, column, position);
                AddCutBox(elements, row, column, position);
            }
        }

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    /// <summary>One card's part number, marking, caption and lot, inside its own cell of the grid.</summary>
    /// <remarks>
    /// The first card's two text elements carry the names the pre-print rules look for ("Part ID", which a
    /// label of this print type must carry a value for); the other seven are numbered so a print can still be
    /// traced to the card it came from. Every card prints the same values, so checking the first checks
    /// them all.
    /// </remarks>
    private static void AddCard(
        List<Model_LabelElement> elements,
        Model_LotCodeCardContent card,
        int row,
        int column,
        int position
    )
    {
        var cellLeft = GridMarginMillimeters + (CardWidthMillimeters * column);
        var cellTop = GridMarginMillimeters + (CardHeightMillimeters * row);
        var cellBottom = cellTop + CardHeightMillimeters;
        var centreX = cellLeft + (CardWidthMillimeters / 2d);
        var suffix = position == 1 ? string.Empty : $" {position}";

        elements.Add(
            Text(
                $"Part ID{suffix}",
                cellLeft + CardPaddingMillimeters,
                cellTop + CardPaddingMillimeters,
                cellLeft + CardWidthMillimeters - CardPaddingMillimeters,
                cellTop + CardPaddingMillimeters + (PartEmMillimeters * 1.6),
                PartEmMillimeters,
                card.PartId ?? string.Empty
            )
        );

        if (card.HasLotMark)
        {
            var centreY = cellTop + (CardHeightMillimeters / 2d);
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

                    // A card is smaller than a tag, so its caption is sized from the card rather than as a
                    // fraction of the circle, which would crowd the part number above it.
                    CaptionCapHeightMillimeters = CaptionEmMillimeters * CapHeightRatio,
                    Heading = string.Empty,
                }
            );
        }

        elements.Add(
            Text(
                $"Lot Number{suffix}",
                cellLeft + CardPaddingMillimeters,
                cellBottom - CardPaddingMillimeters - (LotEmMillimeters * 1.6),
                cellLeft + CardWidthMillimeters - CardPaddingMillimeters,
                cellBottom - CardPaddingMillimeters,
                LotEmMillimeters,
                card.LotNumber ?? string.Empty
            )
        );
    }

    /// <summary>
    /// The cut lines around one card: a dashed box, so each card can be cut out on all four sides.
    /// </summary>
    /// <remarks>
    /// Every card is boxed in its own right rather than the sheet being crossed by one grid, which is how the
    /// overlay sheet was drawn: neighbouring boxes share their edges, so the result still reads as a grid.
    /// The box is pulled in by half a line width so no part of the stroke falls outside the page and is
    /// clipped away.
    /// </remarks>
    private static void AddCutBox(
        List<Model_LabelElement> elements,
        int row,
        int column,
        int position
    )
    {
        var inset = CutLineThicknessMillimeters / 2d;
        var left = GridMarginMillimeters + (CardWidthMillimeters * column) + inset;
        var top = GridMarginMillimeters + (CardHeightMillimeters * row) + inset;
        var right = left + CardWidthMillimeters - CutLineThicknessMillimeters;
        var bottom = top + CardHeightMillimeters - CutLineThicknessMillimeters;

        elements.Add(Rule($"CutTop{position}", left, top, right - left, CutLineThicknessMillimeters));
        elements.Add(
            Rule(
                $"CutBottom{position}",
                left,
                bottom - CutLineThicknessMillimeters,
                right - left,
                CutLineThicknessMillimeters
            )
        );
        elements.Add(Rule($"CutLeft{position}", left, top, CutLineThicknessMillimeters, bottom - top));
        elements.Add(
            Rule(
                $"CutRight{position}",
                right - CutLineThicknessMillimeters,
                top,
                CutLineThicknessMillimeters,
                bottom - top
            )
        );
    }

    private static Model_LabelTextElement Text(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        double emMillimeters,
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
                CapHeightMillimeters = emMillimeters * CapHeightRatio,
                Alignment = Enum_LabelAlignment.Center,
                Bold = true,
            },
        };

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