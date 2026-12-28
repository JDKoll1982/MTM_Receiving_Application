using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Lays out the opt-in reference-book profile into measured pages. All wrapping, page breaks, physical
/// contents ranges and Page X of Y values are decided here once, from the actual printable area.
/// </summary>
internal static class Helper_ReferenceBookPagePlanner
{
    private const float MinContentWidthMm = 80f;
    private const float MinContentHeightMm = 80f;
    private const float SideBySideMinContentWidthMm = 148f;
    private const float HeaderTitleLineHeightMm = 4.8f;
    private const float HeaderRightLineHeightMm = 4.4f;
    private const float FooterTitleLineHeightMm = 4.3f;
    private const float FooterSecondaryLineHeightMm = 4.1f;
    private const float FooterRuleGapMm = 3.5f;
    private const float FooterBodyGapMm = 2.0f;
    private const float RowPaddingMm = 0.9f;
    private const float RowLabelValueGutterMm = 4.7f;
    private const float TwoColumnRowLabelValueGutterMm = 2.8f;
    private const float TwoColumnGapMm = 5.0f;
    private const float TwoColumnDetailMinWidthMm = 150f;
    private const float CompactTwoColumnDetailMinWidthMm = 110f;
    private const float ThreeColumnDetailMinWidthMm = 170f;
    private const float SideBySideDetailLeftFromCardMm = 49.8f;
    private const float CardBodyTopGapMm = 2.0f;
    private const float CardBottomGapMm = 1.8f;
    private const float CardMinContentHeightMm = 24f;
    private const float CardRowsExtraMm = 1.0f;
    private const float CardHeaderTextLeftMm = 4.94f;
    private const float CardHeaderLabelTopMm = 1.1f;
    private const float CardHeaderPartTopMm = 5.4f;
    private const float CardHeaderPartLineHeightMm = 7.41f;
    private const float CardHeaderLabelLineHeightMm = 4.2f;
    private const int MaxCardsPerSectionPage = 4;
    private const float StandardCaptionGapMm = 1.76f;
    private const float CompactPhotoHeightMm = 17.5f;
    private const float CompactCardMinContentHeightMm = 22f;
    private const float TightPhotoHeightMm = 15f;
    private const float TightCardMinContentHeightMm = 19f;
    private const float TightRowMinimumHeightMm = 5f;
    private const float TightRowPaddingMm = 0.2f;
    private const float TightCardRowsExtraMm = 0.5f;
    private const float TightCardBodyTopGapMm = 1.5f;
    private const float TightCardBottomGapMm = 1.2f;

    private const float SectionBadgeSizeMm = 15.17f;
    private const float SectionTitleIndentMm = 19.4f;
    private const float SectionTitleTopMm = 0.35f;
    private const float SectionSelectedTopMm = 11.64f;
    private const float SectionRightMetaTopMm = 2.47f;
    private const float SectionRightMetaGapMm = 3.8f;
    private const float SectionHeaderGapBelowRunningRuleMm = 6.35f;
    private const float SectionRuleGapMm = 4.4f;
    private const float SectionBodyGapMm = 5.64f;
    private const float ContentsOuterPadMm = 4.94f;
    private const float ContentsRowMinHeightMm = 21.17f;
    private const float ContentsRowVerticalPaddingMm = 10.8f;
    private const float ContentsHeaderHeightMm = 12.0f;
    private const float ContentsTotalHeightMm = 13.4f;

    private static readonly CardLayoutProfile s_standardCardLayout = new(
        FieldColumns: 0,
        PhotoHeightMm: Helper_ReferenceBookStyle.PhotoHeightMm,
        CaptionGapMm: StandardCaptionGapMm,
        CardMinContentHeightMm: CardMinContentHeightMm,
        CardBodyTopGapMm: CardBodyTopGapMm,
        CardBottomGapMm: CardBottomGapMm,
        RowPaddingMm: RowPaddingMm,
        RowMinimumHeightMm: Helper_ReferenceBookStyle.RowMinimumHeightMm,
        CardRowsExtraMm: CardRowsExtraMm
    );

    private static readonly CardLayoutProfile s_compactCardLayout = new(
        FieldColumns: 0,
        PhotoHeightMm: CompactPhotoHeightMm,
        CaptionGapMm: 1f,
        CardMinContentHeightMm: CompactCardMinContentHeightMm,
        CardBodyTopGapMm: 1.8f,
        CardBottomGapMm: 1.5f,
        RowPaddingMm: RowPaddingMm,
        RowMinimumHeightMm: Helper_ReferenceBookStyle.RowMinimumHeightMm,
        CardRowsExtraMm: CardRowsExtraMm
    );

    private static readonly CardLayoutProfile s_compactTwoColumnCardLayout =
        s_compactCardLayout with { FieldColumns = 2 };

    private static readonly CardLayoutProfile s_compactThreeColumnCardLayout =
        s_compactCardLayout with { FieldColumns = 3 };

    private static readonly CardLayoutProfile s_tightThreeColumnCardLayout = new(
        FieldColumns: 3,
        PhotoHeightMm: TightPhotoHeightMm,
        CaptionGapMm: 0.8f,
        CardMinContentHeightMm: TightCardMinContentHeightMm,
        CardBodyTopGapMm: TightCardBodyTopGapMm,
        CardBottomGapMm: TightCardBottomGapMm,
        RowPaddingMm: TightRowPaddingMm,
        RowMinimumHeightMm: TightRowMinimumHeightMm,
        CardRowsExtraMm: TightCardRowsExtraMm
    );

    internal static Model_PrintTablePlan Build(
        Model_PrintDocument document,
        RectangleF area,
        SizeF? requestedPageSize
    )
    {
        ArgumentNullException.ThrowIfNull(document);

        var blocks = document.Blocks ?? (Model_PrintBlock[])[];

        if (blocks.Count != 1 || blocks[0].Kind != Enum_PrintBlockKind.ReferenceBook)
        {
            throw new InvalidOperationException(
                "A reference book document must contain exactly one reference-book block."
            );
        }

        var book =
            blocks[0].ReferenceBook
            ?? throw new InvalidOperationException("The reference-book block has no content.");

        var planner = new ReferenceBookLayout(book, area, requestedPageSize);
        return planner.BuildPlan();
    }

    private sealed class ReferenceBookLayout
    {
        private readonly Model_PrintReferenceBook _book;
        private readonly RectangleF _area;
        private readonly float _pageWidth;
        private readonly float _pageHeight;
        private readonly float _safeLeft;
        private readonly float _safeTop;
        private readonly float _safeRight;
        private readonly float _safeBottom;
        private readonly float _contentWidth;
        private readonly float _headerTop;
        private readonly float _headerRuleY;
        private readonly float _headerRightWidth;
        private readonly float _headerLeftWidth;
        private readonly float _footerRightWidth;
        private readonly float _footerLeftWidth;
        private readonly float _footerReservedHeight;
        private readonly float _bodyBottom;
        private readonly TextMeasurer _metrics;
        private readonly TextBlock _runningTitle;
        private readonly float _runningTitleLineHeight;

        internal ReferenceBookLayout(
            Model_PrintReferenceBook book,
            RectangleF area,
            SizeF? requestedPageSize
        )
        {
            _book = book;
            _area = area;
            _metrics = new TextMeasurer();

            var pageSize =
                requestedPageSize is { Width: > 0f, Height: > 0f } requested
                    ? requested
                    : new SizeF(area.Right, area.Bottom);

            _pageWidth = pageSize.Width;
            _pageHeight = pageSize.Height;

            _safeLeft = Math.Max(area.Left, Helper_ReferenceBookStyle.SideInsetMm);
            _safeTop = Math.Max(area.Top, Helper_ReferenceBookStyle.TopInsetMm);
            _safeRight = Math.Min(
                area.Right,
                _pageWidth - Helper_ReferenceBookStyle.SideInsetMm
            );
            _safeBottom = Math.Min(
                area.Bottom,
                _pageHeight - Helper_ReferenceBookStyle.BottomClearanceMm
            );

            _contentWidth = _safeRight - _safeLeft;

            var headerLabels = new List<string> { "CONTENTS" };
            for (var index = 0; index < _book.Sections.Count; index++)
            {
                headerLabels.Add($"SECTION {index + 1:D2}");
            }

            var maxHeaderLabel = headerLabels
                .Select(label =>
                    _metrics.MeasureWidth(label, Helper_ReferenceBookStyle.FooterPt, bold: false)
                )
                .DefaultIfEmpty(0f)
                .Max();

            _headerRightWidth = Math.Min(
                _contentWidth * 0.4f,
                Math.Max(20f, maxHeaderLabel + 1.0f)
            );
            _headerLeftWidth = Math.Max(20f, _contentWidth - _headerRightWidth - 4f);

            _runningTitleLineHeight = LineHeight(
                Helper_ReferenceBookStyle.SupportingPt,
                bold: true,
                HeaderTitleLineHeightMm
            );
            _runningTitle = Measure(
                _book.Title,
                Helper_ReferenceBookStyle.SupportingPt,
                bold: true,
                _headerLeftWidth,
                _runningTitleLineHeight
            );

            _headerTop = _safeTop + 1.0f;
            _headerRuleY = _headerTop + _runningTitle.Height + 1.5f;

            var pageLabel = "Page 9999 of 9999";
            var pageLabelWidth = _metrics.MeasureWidth(
                pageLabel,
                Helper_ReferenceBookStyle.FooterPt,
                bold: true
            );
            _footerRightWidth = Math.Min(
                _contentWidth * 0.48f,
                Math.Max(38f, pageLabelWidth + 1.0f)
            );
            _footerLeftWidth = Math.Max(20f, _contentWidth - _footerRightWidth - 4f);

            var footerTitle = Measure(
                _book.Title,
                Helper_ReferenceBookStyle.FooterPt,
                bold: true,
                _footerLeftWidth,
                FooterTitleLineHeightMm
            );
            var footerDate = Measure(
                $"Generated {_book.GeneratedOn}",
                Helper_ReferenceBookStyle.CaptionPt,
                bold: false,
                _footerLeftWidth,
                FooterSecondaryLineHeightMm
            );
            var leftFooterHeight = footerTitle.Height + 0.4f + footerDate.Height;

            var worstFooterContexts = new List<string> { "Cover", "Contents" };
            foreach (var section in _book.Sections)
            {
                worstFooterContexts.Add($"{section.TypeName} / 9999 of 9999");
            }

            var worstContextHeight = worstFooterContexts
                .Select(context =>
                    Measure(
                        context,
                        Helper_ReferenceBookStyle.CaptionPt,
                        bold: false,
                        _footerRightWidth,
                        FooterSecondaryLineHeightMm
                    ).Height
                )
                .DefaultIfEmpty(0f)
                .Max();

            var rightFooterHeight =
                LineHeight(
                    Helper_ReferenceBookStyle.FooterPt,
                    bold: true,
                    FooterTitleLineHeightMm
                ) + 0.4f + worstContextHeight;

            _footerReservedHeight = Math.Max(leftFooterHeight, rightFooterHeight);
            _bodyBottom =
                _safeBottom
                - _footerReservedHeight
                - FooterRuleGapMm
                - FooterBodyGapMm;

            if (
                _contentWidth < MinContentWidthMm
                || _safeBottom - _safeTop < MinContentHeightMm
                || _bodyBottom <= _headerRuleY
            )
            {
                throw new InvalidOperationException(
                    "The printable area is too small to lay out the reference book without clipping. Choose a larger paper size or a printer with smaller margins."
                );
            }
        }

        internal Model_PrintTablePlan BuildPlan()
        {
            try
            {
                var sections = BuildSectionPages();
                var coverDraft = _book.IncludeCover ? BuildCoverDraft() : null;
                var contentsDrafts = BuildContentsDrafts(sections);
                var drafts = new List<PageDraft>();

                if (coverDraft is not null)
                {
                    drafts.Add(coverDraft);
                }

                drafts.AddRange(contentsDrafts);

                foreach (var section in sections)
                {
                    drafts.AddRange(section.Pages);
                }

                if (drafts.Count == 0)
                {
                    return new Model_PrintTablePlan((Model_PrintTablePage[])[]);
                }

                var pages = new List<Model_PrintTablePage>(drafts.Count);

                for (var index = 0; index < drafts.Count; index++)
                {
                    var draft = drafts[index];
                    AddFooter(draft.Elements, draft.FooterContext, index + 1, drafts.Count);

                    var referencePage = new Model_PrintReferencePage(
                        draft.Kind,
                        index + 1,
                        drafts.Count,
                        draft.Elements
                    );

                    pages.Add(
                        new Model_PrintTablePage(
                            (Model_PrintTableItem[])[],
                            Reference: referencePage
                        )
                    );
                }

                return new Model_PrintTablePlan(pages);
            }
            finally
            {
                _metrics.Dispose();
            }
        }

        private List<SectionLayout> BuildSectionPages()
        {
            var results = new List<SectionLayout>(_book.Sections.Count);

            for (var sectionIndex = 0; sectionIndex < _book.Sections.Count; sectionIndex++)
            {
                results.Add(BuildSection(sectionIndex, _book.Sections[sectionIndex]));
            }

            return results;
        }

        private SectionLayout BuildSection(int sectionIndex, Model_PrintReferenceSection section)
        {
            var ordinal = sectionIndex + 1;
            var badgeText = ordinal.ToString("D2");
            var selectedText = $"{section.Cards.Count} selected part{(section.Cards.Count == 1 ? string.Empty : "s")}";
            var titleLineHeight = LineHeight(
                Helper_ReferenceBookStyle.SectionTitlePt,
                bold: true,
                11.4f
            );
            var selectedLineHeight = LineHeight(11f, bold: false, 4.8f);
            var badgeLineHeight = LineHeight(
                Helper_ReferenceBookStyle.PartIdentifierPt,
                bold: true,
                CardHeaderPartLineHeightMm
            );
            var rangeLineHeight = LineHeight(10f, bold: false, 4.8f);

            var maxRangeText = section.Cards.Count <= 1
                ? $"Part 1 of {section.Cards.Count}"
                : $"Parts {section.Cards.Count}-{section.Cards.Count} of {section.Cards.Count}";
            var directoryWidth = _metrics.MeasureWidth(
                "PART DIRECTORY",
                Helper_ReferenceBookStyle.FooterPt,
                bold: true
            );
            var rangeWidth = _metrics.MeasureWidth(maxRangeText, 10f, bold: false);
            var rightMetaWidth = Math.Min(
                _contentWidth * 0.34f,
                Math.Max(24f, Math.Max(directoryWidth, rangeWidth) + 1.5f)
            );
            var titleWidth = Math.Max(
                25f,
                _contentWidth - SectionTitleIndentMm - rightMetaWidth - 4f
            );

            var titleBlock = Measure(
                section.TypeName,
                Helper_ReferenceBookStyle.SectionTitlePt,
                bold: true,
                titleWidth,
                titleLineHeight
            );
            var selectedBlock = Measure(
                selectedText,
                11f,
                bold: false,
                Math.Max(25f, _contentWidth - SectionTitleIndentMm),
                selectedLineHeight
            );
            var rangeReserveBlock = Measure(
                section.Cards.Count <= 1
                    ? $"Part 1 of {section.Cards.Count}"
                    : $"Parts {section.Cards.Count}-{section.Cards.Count} of {section.Cards.Count}",
                10f,
                bold: false,
                rightMetaWidth,
                rangeLineHeight
            );
            var directoryLineHeight = LineHeight(
                Helper_ReferenceBookStyle.FooterPt,
                bold: true,
                HeaderRightLineHeightMm
            );

            var sectionTop = _headerRuleY + SectionHeaderGapBelowRunningRuleMm;
            var titleTop = sectionTop + SectionTitleTopMm;
            var selectedTop = Math.Max(
                sectionTop + SectionSelectedTopMm,
                titleTop + titleBlock.Height + 1.0f
            );
            var rightSecondTop =
                sectionTop + SectionRightMetaTopMm + directoryLineHeight + SectionRightMetaGapMm;

            var headerContentBottom = new[]
            {
                sectionTop + SectionBadgeSizeMm,
                titleTop + titleBlock.Height,
                selectedTop + selectedBlock.Height,
                rightSecondTop + rangeReserveBlock.Height,
            }.Max();

            var sectionRuleY = headerContentBottom + SectionRuleGapMm;
            var bodyTop = sectionRuleY + SectionBodyGapMm;
            var fullBodyHeight = _bodyBottom - bodyTop;

            if (fullBodyHeight < RowMinimumHeightWithPadding())
            {
                throw new InvalidOperationException(
                    $"The printable area is too short to print section '{section.TypeName}'."
                );
            }

            var measurements = MeasureSectionCards(section, fullBodyHeight);

            var pages = new List<SectionPageBuilder>();
            var page = NewSectionPage(continuation: false);
            pages.Add(page);

            for (var cardIndex = 0; cardIndex < measurements.Count; cardIndex++)
            {
                var card = measurements[cardIndex];

                if (card.FullHeight <= fullBodyHeight)
                {
                    if (
                        page.PartIndexes.Count > 0
                        && (
                            page.PartIndexes.Count >= MaxCardsPerSectionPage
                            || page.CurrentY + card.FullHeight > _bodyBottom
                        )
                    )
                    {
                        page = NewSectionPage(continuation: true);
                        pages.Add(page);
                    }

                    page.Cards.Add(card);
                    page.PartIndexes.Add(cardIndex);
                    page.CurrentY += card.FullHeight + Helper_ReferenceBookStyle.CardGapMm;
                    continue;
                }

                if (page.PartIndexes.Count > 0)
                {
                    page = NewSectionPage(continuation: true);
                    pages.Add(page);
                }

                page = PlaceOversizedCard(
                    card,
                    page,
                    pages,
                    continuation => NewSectionPage(continuation)
                );
            }

            foreach (var builder in pages)
            {
                if (builder.Cards.Count == 0)
                {
                    continue;
                }

                var cardHeights = ResolvePageCardHeights(builder.Cards, fullBodyHeight);
                var cardTop = bodyTop;

                for (var cardIndex = 0; cardIndex < builder.Cards.Count; cardIndex++)
                {
                    var card = builder.Cards[cardIndex];
                    var placements = card
                        .Rows.Select(
                            (row, rowIndex) =>
                                new RowPlacement(row, row.ValueLines, rowIndex)
                        )
                        .ToList();

                    builder.Draft.Elements.AddRange(
                        RenderCardSegment(
                            card,
                            cardTop,
                            card.HeaderNormalLines,
                            placements,
                            includePhoto: true,
                            fixedFrameHeight: cardHeights[cardIndex]
                        )
                    );
                    cardTop += cardHeights[cardIndex] + Helper_ReferenceBookStyle.CardGapMm;
                }
            }

            for (var pageIndex = 0; pageIndex < pages.Count; pageIndex++)
            {
                var builder = pages[pageIndex];
                var firstPart = builder.PartIndexes.Min() + 1;
                var lastPart = builder.PartIndexes.Max() + 1;
                var rangeText =
                    firstPart == lastPart
                        ? $"Part {firstPart} of {section.Cards.Count}"
                        : $"Parts {firstPart}-{lastPart} of {section.Cards.Count}";

                builder.Draft.Elements.Add(
                    TextElement(
                        _safeRight - rightMetaWidth,
                        rightSecondTop,
                        rightMetaWidth,
                        Measure(
                            rangeText,
                            10f,
                            bold: false,
                            rightMetaWidth,
                            rangeLineHeight
                        ),
                        Helper_ReferenceBookStyle.Muted,
                        10f,
                        bold: false,
                        Enum_PrintReferenceTextAlign.Right
                    )
                );

                builder.Draft.FooterContext =
                    $"{section.TypeName} / {pageIndex + 1} of {pages.Count}";
            }

            SectionPageBuilder NewSectionPage(bool continuation)
            {
                var draft = new PageDraft(Enum_PrintReferencePageKind.Section);
                AddRunningHeader(draft.Elements, $"SECTION {ordinal:D2}");

                var badgeTextBlock = Measure(
                    badgeText,
                    Helper_ReferenceBookStyle.PartIdentifierPt,
                    bold: true,
                    SectionBadgeSizeMm,
                    badgeLineHeight
                );

                draft.Elements.Add(
                    RectangleElement(
                        new RectangleF(_safeLeft, sectionTop, SectionBadgeSizeMm, SectionBadgeSizeMm),
                        Helper_ReferenceBookStyle.Accent,
                        null,
                        0f
                    )
                );
                draft.Elements.Add(
                    TextElement(
                        _safeLeft,
                        sectionTop + ((SectionBadgeSizeMm - badgeTextBlock.Height) / 2f),
                        SectionBadgeSizeMm,
                        badgeTextBlock,
                        Helper_ReferenceBookStyle.White,
                        Helper_ReferenceBookStyle.PartIdentifierPt,
                        bold: true,
                        Enum_PrintReferenceTextAlign.Center
                    )
                );
                draft.Elements.Add(
                    TextElement(
                        _safeLeft + SectionTitleIndentMm,
                        titleTop,
                        titleWidth,
                        titleBlock,
                        Helper_ReferenceBookStyle.Ink,
                        Helper_ReferenceBookStyle.SectionTitlePt,
                        bold: true
                    )
                );
                draft.Elements.Add(
                    TextElement(
                        _safeLeft + SectionTitleIndentMm,
                        selectedTop,
                        Math.Max(25f, _contentWidth - SectionTitleIndentMm),
                        selectedBlock,
                        Helper_ReferenceBookStyle.Muted,
                        11f,
                        bold: false
                    )
                );
                draft.Elements.Add(
                    TextElement(
                        _safeRight - rightMetaWidth,
                        sectionTop + SectionRightMetaTopMm,
                        rightMetaWidth,
                        Measure(
                            continuation ? "CONTINUED" : "PART DIRECTORY",
                            Helper_ReferenceBookStyle.FooterPt,
                            bold: true,
                            rightMetaWidth,
                            directoryLineHeight
                        ),
                        Helper_ReferenceBookStyle.Accent,
                        Helper_ReferenceBookStyle.FooterPt,
                        bold: true,
                        Enum_PrintReferenceTextAlign.Right
                    )
                );
                draft.Elements.Add(
                    LineElement(
                        _safeLeft,
                        sectionRuleY,
                        _safeRight,
                        sectionRuleY,
                        Helper_ReferenceBookStyle.Accent,
                        0.39f
                    )
                );

                return new SectionPageBuilder(draft, bodyTop);
            }

            return new SectionLayout(sectionIndex, section.TypeName, section.Cards.Count, pages);
        }

        private SectionPageBuilder PlaceOversizedCard(
            CardMeasurement card,
            SectionPageBuilder page,
            List<SectionPageBuilder> pages,
            Func<bool, SectionPageBuilder> newSectionPage
        )
        {
            var pending = new Queue<RowCursor>();
            for (var index = 0; index < card.Rows.Count; index++)
            {
                pending.Enqueue(new RowCursor(index, 0));
            }

            var firstPage = true;
            var current = page;

            while (pending.Count > 0)
            {
                if (!firstPage)
                {
                    current = newSectionPage(true);
                    pages.Add(current);
                }

                var headerLines = firstPage ? card.HeaderNormalLines : card.HeaderContinuationLines;
                var headerHeight = firstPage
                    ? card.HeaderNormalHeight
                    : card.HeaderContinuationHeight;
                var includePhoto = card.SideBySide || firstPage;
                var rowsStartY = RowStartFor(
                    card,
                    current.CurrentY,
                    headerHeight,
                    includePhoto
                );
                var contentLimit = _bodyBottom - card.CardBottomGapMm;
                var available = contentLimit - rowsStartY;

                if (available < RowMinimumHeightWithPadding())
                {
                    if (firstPage && !card.SideBySide)
                    {
                        throw new InvalidOperationException(
                            $"The printable area is too short to keep part '{card.Card.PartId}' with its photo and first field."
                        );
                    }

                    throw new InvalidOperationException(
                        $"The printable area is too short to continue part '{card.Card.PartId}'."
                    );
                }

                var placements = new List<RowPlacement>();
                var remaining = available;

                while (pending.Count > 0)
                {
                    var cursor = pending.Peek();
                    var row = card.Rows[cursor.Index];
                    var remainingValues = row.ValueLines.Count - cursor.ValueOffset;
                    var fullLines = Math.Max(row.LabelLines.Count, remainingValues);
                    var fullHeight = RowHeightForLines(
                        fullLines,
                        card.RowLineHeight,
                        card.RowPaddingMm,
                        card.RowMinimumHeightMm
                    );

                    if (fullHeight <= remaining)
                    {
                        var slice = row
                            .ValueLines.Skip(cursor.ValueOffset)
                            .ToArray();
                        placements.Add(
                            new RowPlacement(row, slice, cursor.Index)
                        );
                        remaining -= fullHeight;
                        pending.Dequeue();
                        continue;
                    }

                    var slots = (int)Math.Floor(
                        (remaining - card.RowPaddingMm) / card.RowLineHeight + 0.0001f
                    );
                    var canSplit =
                        slots >= 1
                        && slots >= row.LabelLines.Count
                        && remainingValues > 0;

                    if (canSplit)
                    {
                        var take = Math.Min(remainingValues, slots);
                        var partLines = Math.Max(row.LabelLines.Count, take);
                        var partHeight = RowHeightForLines(
                            partLines,
                            card.RowLineHeight,
                            card.RowPaddingMm,
                            card.RowMinimumHeightMm
                        );

                        if (take > 0 && partHeight <= remaining + 0.001f)
                        {
                            var slice = row
                                .ValueLines.Skip(cursor.ValueOffset)
                                .Take(take)
                                .ToArray();
                            placements.Add(
                                new RowPlacement(row, slice, cursor.Index)
                            );
                            remaining -= partHeight;
                            cursor = cursor with { ValueOffset = cursor.ValueOffset + take };

                            if (cursor.ValueOffset >= row.ValueLines.Count)
                            {
                                pending.Dequeue();
                            }
                            else
                            {
                                pending.Dequeue();
                                pending = new Queue<RowCursor>(
                                    new[] { cursor }.Concat(pending)
                                );
                            }

                            continue;
                        }
                    }

                    break;
                }

                if (placements.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"Part '{card.Card.PartId}' has a field that cannot fit on the printable page without clipping."
                    );
                }

                var segmentHeight = SegmentFrameHeight(
                    card,
                    current.CurrentY,
                    headerHeight,
                    includePhoto,
                    placements
                );
                var elements = RenderCardSegment(
                    card,
                    current.CurrentY,
                    headerLines,
                    placements,
                    includePhoto,
                    fixedFrameHeight: segmentHeight
                );

                current.Draft.Elements.AddRange(elements);
                current.PartIndexes.Add(card.Index);
                current.CurrentY += segmentHeight + Helper_ReferenceBookStyle.CardGapMm;
                firstPage = false;
            }

            return current;
        }

        private List<PageDraft> BuildContentsDrafts(List<SectionLayout> sections)
        {
            if (!_book.IncludeContents)
            {
                return [];
            }

            var coverCount = _book.IncludeCover ? 1 : 0;
            var guess = 1;
            List<PageDraft> result = [];

            for (var attempt = 0; attempt < 24; attempt++)
            {
                var ranges = ComputeSectionRanges(sections, coverCount + guess);
                result = LayoutContentsPages(sections, ranges);

                if (result.Count == guess)
                {
                    return result;
                }

                guess = result.Count;
            }

            throw new InvalidOperationException(
                "The table of contents page ranges did not stabilize against the contents page count."
            );
        }

        private static List<(int Start, int End)> ComputeSectionRanges(
            List<SectionLayout> sections,
            int frontMatterPages
        )
        {
            var ranges = new List<(int Start, int End)>(sections.Count);
            var nextPage = frontMatterPages + 1;

            foreach (var section in sections)
            {
                var start = nextPage;
                var end = start + section.Pages.Count - 1;
                ranges.Add((start, end));
                nextPage = end + 1;
            }

            return ranges;
        }

        private List<PageDraft> LayoutContentsPages(
            List<SectionLayout> sections,
            List<(int Start, int End)> ranges
        )
        {
            var pages = new List<ContentsPageBuilder>();
            var maxRangeText = ranges
                .Select(range => range.Start == range.End ? $"{range.Start}" : $"{range.Start}-{range.End}")
                .DefaultIfEmpty("1")
                .OrderByDescending(text => _metrics.MeasureWidth(text, 13f, bold: true))
                .First();
            var maxRangeWidth = _metrics.MeasureWidth(maxRangeText, 13f, bold: true);

            var sectionColumnWidth = Math.Clamp(_contentWidth * 0.20f, 20f, 35.98f);
            var pagesColumnWidth = Math.Min(
                _contentWidth * 0.30f,
                Math.Max(28f, maxRangeWidth + 8f)
            );
            var partsColumnWidth = 20f;
            var pagesRight = _safeRight - ContentsOuterPadMm;
            var partsRight = pagesRight - pagesColumnWidth;
            var nameLeft = _safeLeft + sectionColumnWidth;
            var nameRight = partsRight - partsColumnWidth;
            var nameWidth = Math.Max(25f, nameRight - nameLeft);
            var sectionX = _safeLeft + ContentsOuterPadMm;

            var titleLineHeight = LineHeight(
                Helper_ReferenceBookStyle.ContentsTitlePt,
                bold: true,
                13.0f
            );
            var subtitleLineHeight = LineHeight(11f, bold: false, 5.0f);
            var headerTextLineHeight = LineHeight(10f, bold: true, 4.6f);
            var nameLineHeight = LineHeight(14f, bold: true, 6.2f);

            ContentsPageBuilder current = NewContentsPage(first: true);
            pages.Add(current);

            foreach (var section in sections)
            {
                var range = ranges[section.SectionIndex];
                var rangeText = range.Start == range.End ? $"{range.Start}" : $"{range.Start}-{range.End}";
                var nameBlock = Measure(
                    section.TypeName,
                    14f,
                    bold: true,
                    nameWidth,
                    nameLineHeight
                );
                var rowHeight = Math.Max(
                    ContentsRowMinHeightMm,
                    nameBlock.Height + ContentsRowVerticalPaddingMm
                );
                var fullFreshHeight = _bodyBottom - (current.TableTop + ContentsHeaderHeightMm);

                if (rowHeight > fullFreshHeight)
                {
                    var lineCapacity = Math.Max(
                        1,
                        (int)Math.Floor(
                            (fullFreshHeight - ContentsRowVerticalPaddingMm) / nameLineHeight
                        )
                    );
                    var lineOffset = 0;

                    while (lineOffset < nameBlock.Lines.Count)
                    {
                        if (lineOffset > 0)
                        {
                            current = NewContentsPage(first: false);
                            pages.Add(current);
                        }

                        var remainingHeight = _bodyBottom - current.CurrentY;

                        if (remainingHeight < ContentsRowMinHeightMm && lineOffset > 0)
                        {
                            current = NewContentsPage(first: false);
                            pages.Add(current);
                        }

                        var capacity = Math.Max(
                            1,
                            (int)Math.Floor(
                                (_bodyBottom - current.CurrentY - ContentsRowVerticalPaddingMm)
                                    / nameLineHeight
                            )
                        );
                        var take = Math.Min(capacity, lineCapacity == 0 ? 1 : lineCapacity);
                        take = Math.Min(take, nameBlock.Lines.Count - lineOffset);
                        take = Math.Max(take, 1);

                        var segmentLines = nameBlock.Lines.Skip(lineOffset).Take(take).ToArray();
                        AddContentsRow(
                            current,
                            section,
                            segmentLines,
                            rangeText,
                            nameWidth,
                            sectionX,
                            nameLeft,
                            partsRight,
                            pagesRight,
                            nameLineHeight,
                            isContinuation: lineOffset > 0
                        );

                        lineOffset += take;
                    }

                    continue;
                }

                if (current.CurrentY + rowHeight > _bodyBottom)
                {
                    current = NewContentsPage(first: false);
                    pages.Add(current);
                }

                AddContentsRow(
                    current,
                    section,
                    nameBlock.Lines,
                    rangeText,
                    nameWidth,
                    sectionX,
                    nameLeft,
                    partsRight,
                    pagesRight,
                    nameLineHeight,
                    isContinuation: false
                );
            }

            if (current.CurrentY + ContentsTotalHeightMm > _bodyBottom)
            {
                current = NewContentsPage(first: false);
                pages.Add(current);
            }

            AddContentsTotals(current, sectionX, partsRight);

            return pages.Select(builder => builder.Draft).ToList();

            ContentsPageBuilder NewContentsPage(bool first)
            {
                var draft = new PageDraft(Enum_PrintReferencePageKind.Contents);
                var ruleY = AddRunningHeader(draft.Elements, "CONTENTS");
                var titleTop = ruleY + (first ? 9.5f : 8.0f);
                var titleBlock = Measure(
                    "Table of contents",
                    Helper_ReferenceBookStyle.ContentsTitlePt,
                    bold: true,
                    _contentWidth,
                    titleLineHeight
                );
                draft.Elements.Add(
                    TextElement(
                        _safeLeft,
                        titleTop,
                        _contentWidth,
                        titleBlock,
                        Helper_ReferenceBookStyle.Ink,
                        Helper_ReferenceBookStyle.ContentsTitlePt,
                        bold: true
                    )
                );

                var tableTop = titleTop + titleBlock.Height + 8f;

                if (first)
                {
                    var subtitleTop = titleTop + titleBlock.Height + 3.5f;
                    var subtitleBlock = Measure(
                        "Find a dunnage type, then use the part cards for identification.",
                        11f,
                        bold: false,
                        _contentWidth,
                        subtitleLineHeight
                    );
                    draft.Elements.Add(
                        TextElement(
                            _safeLeft,
                            subtitleTop,
                            _contentWidth,
                            subtitleBlock,
                            Helper_ReferenceBookStyle.Muted,
                            11f,
                            bold: false
                        )
                    );
                    tableTop = subtitleTop + subtitleBlock.Height + 8f;
                }

                draft.Elements.Add(
                    RectangleElement(
                        new RectangleF(_safeLeft, tableTop, _contentWidth, ContentsHeaderHeightMm),
                        Helper_ReferenceBookStyle.Accent,
                        null,
                        0f
                    )
                );

                AddContentsHeaderText(
                    draft.Elements,
                    "SECTION",
                    sectionX,
                    sectionX,
                    tableTop,
                    headerTextLineHeight,
                    Enum_PrintReferenceTextAlign.Left
                );
                AddContentsHeaderText(
                    draft.Elements,
                    "DUNNAGE TYPE",
                    nameLeft,
                    nameWidth,
                    tableTop,
                    headerTextLineHeight,
                    Enum_PrintReferenceTextAlign.Left
                );
                AddContentsHeaderText(
                    draft.Elements,
                    "PARTS",
                    partsRight - 18f,
                    18f,
                    tableTop,
                    headerTextLineHeight,
                    Enum_PrintReferenceTextAlign.Right
                );
                AddContentsHeaderText(
                    draft.Elements,
                    "PAGES",
                    pagesRight - 18f,
                    18f,
                    tableTop,
                    headerTextLineHeight,
                    Enum_PrintReferenceTextAlign.Right
                );

                return new ContentsPageBuilder(
                    draft,
                    tableTop + ContentsHeaderHeightMm,
                    tableTop
                );
            }

            void AddContentsHeaderText(
                List<Model_PrintReferenceElement> elements,
                string text,
                float x,
                float width,
                float top,
                float lineHeight,
                Enum_PrintReferenceTextAlign align
            )
            {
                elements.Add(
                    TextElement(
                        x,
                        top,
                        width,
                        Measure(
                            text,
                            10f,
                            bold: true,
                            width,
                            lineHeight
                        ),
                        Helper_ReferenceBookStyle.White,
                        10f,
                        bold: true,
                        align
                    )
                );
            }
        }

        private void AddContentsRow(
            ContentsPageBuilder current,
            SectionLayout section,
            IReadOnlyList<string> nameLines,
            string rangeText,
            float nameWidth,
            float sectionX,
            float nameLeft,
            float partsRight,
            float pagesRight,
            float nameLineHeight,
            bool isContinuation
        )
        {
            var nameBlock = new TextBlock(nameLines, nameLineHeight);
            var rowHeight = Math.Max(
                ContentsRowMinHeightMm,
                nameBlock.Height + ContentsRowVerticalPaddingMm
            );

            current.Draft.Elements.Add(
                RectangleElement(
                    new RectangleF(_safeLeft, current.CurrentY, _contentWidth, rowHeight),
                    current.Rows % 2 == 0
                        ? Helper_ReferenceBookStyle.Light
                        : Helper_ReferenceBookStyle.White,
                    Helper_ReferenceBookStyle.Rule,
                    0.25f
                )
            );

            var top = current.CurrentY + Math.Max(0f, (rowHeight - nameBlock.Height) / 2f);

            if (!isContinuation)
            {
                var numberBlock = Measure(
                    (section.SectionIndex + 1).ToString("D2"),
                    17f,
                    bold: true,
                    sectionX + 18f - sectionX,
                    7.0f
                );
                current.Draft.Elements.Add(
                    TextElement(
                        sectionX,
                        current.CurrentY + (rowHeight - numberBlock.Height) / 2f,
                        nameLeft - sectionX - 2f,
                        numberBlock,
                        Helper_ReferenceBookStyle.Accent,
                        17f,
                        bold: true
                    )
                );
                var partsBlock = Measure(
                    section.CardCount.ToString(),
                    13f,
                    bold: true,
                    18f,
                    5.6f
                );
                current.Draft.Elements.Add(
                    TextElement(
                        partsRight - 18f,
                        current.CurrentY + (rowHeight - partsBlock.Height) / 2f,
                        18f,
                        partsBlock,
                        Helper_ReferenceBookStyle.Ink,
                        13f,
                        bold: true,
                        Enum_PrintReferenceTextAlign.Right
                    )
                );
                var rangeBlock = Measure(
                    rangeText,
                    13f,
                    bold: true,
                    22f,
                    5.6f
                );
                current.Draft.Elements.Add(
                    TextElement(
                        pagesRight - 22f,
                        current.CurrentY + (rowHeight - rangeBlock.Height) / 2f,
                        22f,
                        rangeBlock,
                        Helper_ReferenceBookStyle.Ink,
                        13f,
                        bold: true,
                        Enum_PrintReferenceTextAlign.Right
                    )
                );
            }

            current.Draft.Elements.Add(
                TextElement(
                    nameLeft,
                    top,
                    nameWidth,
                    nameBlock,
                    Helper_ReferenceBookStyle.Ink,
                    14f,
                    bold: true
                )
            );

            current.Rows++;
            current.CurrentY += rowHeight;
        }

        private void AddContentsTotals(
            ContentsPageBuilder current,
            float sectionX,
            float partsRight
        )
        {
            var total = _book.Sections.Sum(section => section.Cards.Count);

            current.Draft.Elements.Add(
                RectangleElement(
                    new RectangleF(
                        _safeLeft,
                        current.CurrentY,
                        _contentWidth,
                        ContentsTotalHeightMm
                    ),
                    Helper_ReferenceBookStyle.Pale,
                    Helper_ReferenceBookStyle.Rule,
                    0.25f
                )
            );

            var labelBlock = Measure(
                "Total selected parts",
                11f,
                bold: true,
                _contentWidth - (sectionX - _safeLeft) - 60f,
                4.9f
            );
            current.Draft.Elements.Add(
                TextElement(
                    sectionX,
                    current.CurrentY + (ContentsTotalHeightMm - labelBlock.Height) / 2f,
                    _contentWidth - (sectionX - _safeLeft) - 60f,
                    labelBlock,
                    Helper_ReferenceBookStyle.Ink,
                    11f,
                    bold: true
                )
            );
            var totalBlock = Measure(total.ToString(), 12f, bold: true, 18f, 5.2f);
            current.Draft.Elements.Add(
                TextElement(
                    partsRight - 18f,
                    current.CurrentY + (ContentsTotalHeightMm - totalBlock.Height) / 2f,
                    18f,
                    totalBlock,
                    Helper_ReferenceBookStyle.Ink,
                    12f,
                    bold: true,
                    Enum_PrintReferenceTextAlign.Right
                )
            );
            current.CurrentY += ContentsTotalHeightMm;
        }

        private PageDraft BuildCoverDraft()
        {
            var typeCount = _book.Sections.Count;
            var partCount = _book.Sections.Sum(section => section.Cards.Count);
            var titleSizes = new[] { 42f, 38f, 34f, 30f, 26f, 24f, 22f, 20f, 18f, 16f };
            var verticalScales = new[] { 1f, 0.85f, 0.7f, 0.55f, 0.4f, 0.25f, 0.15f };

            foreach (var titleSize in titleSizes)
            {
                foreach (var verticalScale in verticalScales)
                {
                    var elements = TryBuildCover(
                        titleSize,
                        verticalScale,
                        typeCount,
                        partCount,
                        out var bottom
                    );

                    if (bottom <= _bodyBottom)
                    {
                        var draft = new PageDraft(Enum_PrintReferencePageKind.Cover)
                        {
                            FooterContext = "Cover",
                        };
                        draft.Elements.AddRange(elements);
                        return draft;
                    }
                }
            }

            throw new InvalidOperationException(
                "The cover title and generation details do not fit on one page. Shorten the cover title or choose a larger paper size."
            );
        }

        private List<Model_PrintReferenceElement> TryBuildCover(
            float titleSizePt,
            float verticalScale,
            int typeCount,
            int partCount,
            out float bottom
        )
        {
            var elements = new List<Model_PrintReferenceElement>();

            var logoWidth = Math.Min(
                Helper_ReferenceBookStyle.CoverLogoMaxWidthMm,
                _contentWidth * 0.48f
            );
            var logoHeight =
                logoWidth
                * (Helper_ReferenceBookStyle.CoverLogoMaxHeightMm / Helper_ReferenceBookStyle.CoverLogoMaxWidthMm);
            var logoRect = new RectangleF(
                _safeLeft,
                _safeTop + (7.05f * verticalScale),
                logoWidth,
                logoHeight
            );

            if (Helper_ReferenceBookPageRenderer.TryGetImageSize(_book.Logo, out _))
            {
                elements.Add(ImageElement(logoRect, _book.Logo!));
            }
            else
            {
                var fallbackName = Measure(
                    "MTM Tool & Manufacturing",
                    14f,
                    bold: true,
                    logoWidth,
                    6.2f
                );
                elements.Add(
                    TextElement(
                        logoRect.Left,
                        logoRect.Top,
                        logoRect.Width,
                        fallbackName,
                        Helper_ReferenceBookStyle.Ink,
                        14f,
                        bold: true
                    )
                );
            }

            var rightWidth = _contentWidth * 0.48f;
            var shippingBlock = Measure(
                "SHIPPING / RECEIVING",
                10f,
                bold: true,
                rightWidth,
                4.4f
            );
            var referenceBlock = Measure(
                "Reference documentation",
                10f,
                bold: false,
                rightWidth,
                4.4f
            );
            var shippingTop = _safeTop + 13.4f;
            elements.Add(
                TextElement(
                    _safeRight - rightWidth,
                    shippingTop,
                    rightWidth,
                    shippingBlock,
                    Helper_ReferenceBookStyle.Muted,
                    10f,
                    bold: true,
                    Enum_PrintReferenceTextAlign.Right
                )
            );
            elements.Add(
                TextElement(
                    _safeRight - rightWidth,
                    shippingTop + shippingBlock.Height + 1.2f,
                    rightWidth,
                    referenceBlock,
                    Helper_ReferenceBookStyle.Muted,
                    10f,
                    bold: false,
                    Enum_PrintReferenceTextAlign.Right
                )
            );

            var firstRuleY = logoRect.Bottom + (8.8f * verticalScale);
            elements.Add(
                LineElement(
                    _safeLeft,
                    firstRuleY,
                    _safeRight,
                    firstRuleY,
                    Helper_ReferenceBookStyle.Accent,
                    0.7f
                )
            );

            var eyebrowTop = firstRuleY + (9.9f * verticalScale);
            var eyebrowBlock = Measure(
                "DUNNAGE BOOK",
                12f,
                bold: true,
                _contentWidth,
                5.0f
            );
            elements.Add(
                TextElement(
                    _safeLeft,
                    eyebrowTop,
                    _contentWidth,
                    eyebrowBlock,
                    Helper_ReferenceBookStyle.Accent,
                    12f,
                    bold: true
                )
            );

            var titleTop = eyebrowTop + eyebrowBlock.Height + (5.6f * verticalScale);
            var titleLineHeight = LineHeight(titleSizePt, bold: true, titleSizePt * 0.386f);
            var titleBlock = Measure(
                _book.Title,
                titleSizePt,
                bold: true,
                _contentWidth,
                titleLineHeight
            );
            elements.Add(
                TextElement(
                    _safeLeft,
                    titleTop,
                    _contentWidth,
                    titleBlock,
                    Helper_ReferenceBookStyle.Ink,
                    titleSizePt,
                    bold: true
                )
            );

            var titleBottom = titleTop + titleBlock.Height;
            var subtitleTop = titleBottom + (7.05f * verticalScale);
            var subtitleBlock = Measure(
                "Part identification and storage reference",
                15f,
                bold: false,
                _contentWidth,
                5.8f
            );
            elements.Add(
                TextElement(
                    _safeLeft,
                    subtitleTop,
                    _contentWidth,
                    subtitleBlock,
                    Helper_ReferenceBookStyle.Muted,
                    15f,
                    bold: false
                )
            );

            var secondRuleY = subtitleTop + subtitleBlock.Height + (5.5f * verticalScale);
            elements.Add(
                LineElement(
                    _safeLeft,
                    secondRuleY,
                    _safeRight,
                    secondRuleY,
                    Helper_ReferenceBookStyle.Accent,
                    0.42f
                )
            );

            var countsTop = secondRuleY + (9.2f * verticalScale);
            var valueLineHeight = LineHeight(34f, bold: true, 14f);
            var countLabelLineHeight = LineHeight(12f, bold: false, 5f);
            var valueBlock = Measure(
                typeCount.ToString(),
                34f,
                bold: true,
                _contentWidth / 2f - 2f,
                valueLineHeight
            );
            var secondValueBlock = Measure(
                partCount.ToString(),
                34f,
                bold: true,
                _contentWidth / 2f - 2f,
                valueLineHeight
            );
            var countLabelTop =
                countsTop
                + Math.Max(valueBlock.Height, secondValueBlock.Height)
                + (1.2f * verticalScale);
            var firstLabel = Measure(
                typeCount == 1 ? "Dunnage type" : "Dunnage types",
                12f,
                bold: false,
                _contentWidth / 2f - 2f,
                countLabelLineHeight
            );
            var secondLabel = Measure(
                partCount == 1 ? "Selected part" : "Selected parts",
                12f,
                bold: false,
                _contentWidth / 2f - 2f,
                countLabelLineHeight
            );

            elements.Add(
                TextElement(
                    _safeLeft,
                    countsTop,
                    _contentWidth / 2f - 2f,
                    valueBlock,
                    Helper_ReferenceBookStyle.Ink,
                    34f,
                    bold: true
                )
            );
            elements.Add(
                TextElement(
                    _safeLeft + (_contentWidth / 2f),
                    countsTop,
                    _contentWidth / 2f - 2f,
                    secondValueBlock,
                    Helper_ReferenceBookStyle.Ink,
                    34f,
                    bold: true
                )
            );
            elements.Add(
                TextElement(
                    _safeLeft,
                    countLabelTop,
                    _contentWidth / 2f - 2f,
                    firstLabel,
                    Helper_ReferenceBookStyle.Muted,
                    12f,
                    bold: false
                )
            );
            elements.Add(
                TextElement(
                    _safeLeft + (_contentWidth / 2f),
                    countLabelTop,
                    _contentWidth / 2f - 2f,
                    secondLabel,
                    Helper_ReferenceBookStyle.Muted,
                    12f,
                    bold: false
                )
            );

            var dividerX = _safeLeft + (_contentWidth / 2f) - 4.94f;
            var dividerBottom =
                countLabelTop
                + Math.Max(firstLabel.Height, secondLabel.Height)
                + (0.6f * verticalScale);
            elements.Add(
                LineElement(
                    dividerX,
                    countsTop + 0.7f,
                    dividerX,
                    dividerBottom,
                    Helper_ReferenceBookStyle.Rule,
                    0.25f
                )
            );

            var metaTop = Math.Max(
                countsTop + (37.04f * verticalScale),
                dividerBottom + (8f * verticalScale)
            );
            var metaLabelLineHeight = LineHeight(9f, bold: true, 4.2f);
            var metaValueLineHeight = LineHeight(14f, bold: true, 6.2f);
            var leftMetaX = _safeLeft + 5.29f;
            var rightMetaX = _safeLeft + (_contentWidth / 2f);
            var leftMetaWidth = Math.Max(20f, (_contentWidth / 2f) - 5.29f - 3f);
            var rightMetaWidth = Math.Max(20f, (_contentWidth / 2f) - 3f);
            var generatedLabel = Measure(
                "GENERATED",
                9f,
                bold: true,
                leftMetaWidth,
                metaLabelLineHeight
            );
            var generatedByLabel = Measure(
                "GENERATED BY",
                9f,
                bold: true,
                rightMetaWidth,
                metaLabelLineHeight
            );
            var generatedValue = Measure(
                _book.GeneratedOn,
                14f,
                bold: true,
                leftMetaWidth,
                metaValueLineHeight
            );
            var generatedByValue = Measure(
                _book.GeneratedBy,
                14f,
                bold: true,
                rightMetaWidth,
                metaValueLineHeight
            );
            var metaLabelTopOffset = 4.59f * verticalScale;
            var metaValueTop =
                metaTop
                + Math.Max(
                    11.64f * verticalScale,
                    Math.Max(generatedLabel.Height, generatedByLabel.Height)
                        + (2.0f * verticalScale)
                );
            var metaHeight = Math.Max(
                27.52f * verticalScale,
                (metaValueTop - metaTop)
                    + Math.Max(generatedValue.Height, generatedByValue.Height)
                    + (4.5f * verticalScale)
            );

            elements.Add(
                RectangleElement(
                    new RectangleF(_safeLeft, metaTop, _contentWidth, metaHeight),
                    Helper_ReferenceBookStyle.Pale,
                    Helper_ReferenceBookStyle.Rule,
                    0.25f
                )
            );
            elements.Add(
                TextElement(
                    leftMetaX,
                    metaTop + metaLabelTopOffset,
                    leftMetaWidth,
                    generatedLabel,
                    Helper_ReferenceBookStyle.Accent,
                    9f,
                    bold: true
                )
            );
            elements.Add(
                TextElement(
                    rightMetaX,
                    metaTop + metaLabelTopOffset,
                    rightMetaWidth,
                    generatedByLabel,
                    Helper_ReferenceBookStyle.Accent,
                    9f,
                    bold: true
                )
            );
            elements.Add(
                TextElement(
                    leftMetaX,
                    metaValueTop,
                    leftMetaWidth,
                    generatedValue,
                    Helper_ReferenceBookStyle.Ink,
                    14f,
                    bold: true
                )
            );
            elements.Add(
                TextElement(
                    rightMetaX,
                    metaValueTop,
                    rightMetaWidth,
                    generatedByValue,
                    Helper_ReferenceBookStyle.Ink,
                    14f,
                    bold: true
                )
            );

            bottom = metaTop + metaHeight;
            return elements;
        }

        private List<CardMeasurement> MeasureSectionCards(
            Model_PrintReferenceSection section,
            float fullBodyHeight
        )
        {
            var standard = MeasureSectionCards(section, s_standardCardLayout, fullBodyHeight);
            var maxTarget = Math.Min(section.Cards.Count, MaxCardsPerSectionPage);

            if (maxTarget <= 1)
            {
                return standard;
            }

            var sideBySide = _contentWidth >= SideBySideMinContentWidthMm;
            var detailWidth =
                _contentWidth
                - Helper_ReferenceBookStyle.CardPaddingMm
                - (
                    sideBySide
                        ? SideBySideDetailLeftFromCardMm
                        : Helper_ReferenceBookStyle.CardPaddingMm
                );
            var profiles = new List<CardLayoutProfile> { s_compactCardLayout };

            if (sideBySide && detailWidth >= CompactTwoColumnDetailMinWidthMm)
            {
                profiles.Add(s_compactTwoColumnCardLayout);
            }

            if (sideBySide && detailWidth >= ThreeColumnDetailMinWidthMm)
            {
                profiles.Add(s_compactThreeColumnCardLayout);
                profiles.Add(s_tightThreeColumnCardLayout);
            }

            var measuredProfiles = profiles
                .Select(profile => MeasureSectionCards(section, profile, fullBodyHeight))
                .ToList();

            for (var target = maxTarget; target >= 2; target--)
            {
                if (TryFitTarget(standard, fullBodyHeight, target))
                {
                    return standard;
                }

                foreach (var measurements in measuredProfiles)
                {
                    if (TryFitTarget(measurements, fullBodyHeight, target))
                    {
                        return measurements;
                    }
                }
            }

            return standard;
        }

        private static bool TryFitTarget(
            IReadOnlyList<CardMeasurement> cards,
            float fullBodyHeight,
            int targetCardCount
        )
        {
            var slotHeight =
                (
                    fullBodyHeight
                    - ((targetCardCount - 1) * Helper_ReferenceBookStyle.CardGapMm)
                ) / targetCardCount;

            return slotHeight > 0f && cards.All(card => card.FullHeight <= slotHeight);
        }

        private static float[] ResolvePageCardHeights(
            IReadOnlyList<CardMeasurement> cards,
            float fullBodyHeight
        )
        {
            var heights = cards.Select(card => card.FullHeight).ToArray();

            if (cards.Count < 2)
            {
                return heights;
            }

            var requiredHeight =
                heights.Sum() + ((cards.Count - 1) * Helper_ReferenceBookStyle.CardGapMm);

            if (fullBodyHeight <= requiredHeight + 0.001f)
            {
                return heights;
            }

            var extraPerCard = (fullBodyHeight - requiredHeight) / cards.Count;

            for (var index = 0; index < heights.Length; index++)
            {
                heights[index] += extraPerCard;
            }

            return heights;
        }

        private List<CardMeasurement> MeasureSectionCards(
            Model_PrintReferenceSection section,
            CardLayoutProfile profile,
            float fullBodyHeight
        )
        {
            var measurements = new List<CardMeasurement>(section.Cards.Count);

            for (var cardIndex = 0; cardIndex < section.Cards.Count; cardIndex++)
            {
                measurements.Add(
                    MeasureCard(section.Cards[cardIndex], cardIndex, profile, fullBodyHeight)
                );
            }

            return measurements;
        }

        private CardMeasurement MeasureCard(
            Model_PrintReferenceCard card,
            int index,
            CardLayoutProfile profile,
            float fullBodyHeight
        )
        {
            var sideBySide = _contentWidth >= SideBySideMinContentWidthMm;
            var headerTextWidth = Math.Max(20f, _contentWidth - CardHeaderTextLeftMm - 4.2f);
            var headerLineHeight = LineHeight(
                Helper_ReferenceBookStyle.PartIdentifierPt,
                bold: true,
                CardHeaderPartLineHeightMm
            );
            var headerNormalLines = Lines(
                card.PartId,
                Helper_ReferenceBookStyle.PartIdentifierPt,
                bold: true,
                headerTextWidth
            );
            var headerContinuationLines = Lines(
                $"{card.PartId} (continued)",
                Helper_ReferenceBookStyle.PartIdentifierPt,
                bold: true,
                headerTextWidth
            );
            var headerNormalHeight =
                CardHeaderPartTopMm + headerNormalLines.Count * headerLineHeight;
            var headerContinuationHeight =
                CardHeaderPartTopMm + headerContinuationLines.Count * headerLineHeight;

            var innerLeft = Helper_ReferenceBookStyle.CardPaddingMm;
            var innerRight = _contentWidth - Helper_ReferenceBookStyle.CardPaddingMm;
            var photoLeft = sideBySide
                ? innerLeft
                : innerLeft
                    + Math.Max(
                        0f,
                        (innerRight - innerLeft - Helper_ReferenceBookStyle.PhotoWidthMm) / 2f
                    );
            var detailLeft = sideBySide ? SideBySideDetailLeftFromCardMm : innerLeft;
            var detailWidth = innerRight - detailLeft;

            var rowLineHeight = LineHeight(
                Helper_ReferenceBookStyle.BodyPt,
                bold: false,
                Helper_ReferenceBookStyle.RowLineLeadingMm
            );
            var rowBoldLineHeight = LineHeight(
                Helper_ReferenceBookStyle.BodyPt,
                bold: true,
                Helper_ReferenceBookStyle.RowLineLeadingMm
            );
            rowLineHeight = Math.Max(rowLineHeight, rowBoldLineHeight);

            var rowDefinitions = new List<(string Label, string? Value, bool Shaded)>
            {
                ("Home location", card.HomeLocation, true),
                ("Quantity type", card.QuantityType, true),
            };

            foreach (var field in card.Fields ?? (Model_PrintReferenceField[])[])
            {
                rowDefinitions.Add((field.Label ?? string.Empty, field.Value, false));
            }

            var noImageCaption = card.PhotoAttached ? "No image available" : "No image attached";
            byte[]? displayPhoto = null;
            string? captionOutside = null;
            string? placeholder = null;
            var fallbackUsed = false;

            if (Helper_ReferenceBookPageRenderer.TryGetImageSize(card.Photo, out _))
            {
                displayPhoto = card.Photo;
            }
            else if (Helper_ReferenceBookPageRenderer.TryGetImageSize(_book.FallbackPhoto, out _))
            {
                displayPhoto = _book.FallbackPhoto;
                captionOutside = noImageCaption;
                fallbackUsed = true;
            }
            else
            {
                placeholder = noImageCaption;
            }

            var captionLineHeight = LineHeight(
                Helper_ReferenceBookStyle.CaptionPt,
                bold: false,
                4.2f
            );
            var captionHeight = captionOutside is null
                ? 0f
                : Measure(
                    captionOutside,
                    Helper_ReferenceBookStyle.CaptionPt,
                    bold: false,
                    Helper_ReferenceBookStyle.PhotoWidthMm,
                    captionLineHeight
                ).Height;
            var photoBlockHeight =
                profile.PhotoHeightMm
                + (captionOutside is null ? 0f : profile.CaptionGapMm + captionHeight);

            (
                List<CardRow> Rows,
                int Columns,
                float ColumnWidth,
                float LabelTextX,
                float LabelWrapWidth,
                float ValueTextX,
                float ValueWidth,
                float FullHeight
            ) BuildLayout(int columns)
            {
                float labelWidth;
                float gutter;
                float columnGap;
                float columnWidth;

                if (columns == 3)
                {
                    columnGap = TwoColumnGapMm;
                    columnWidth = (detailWidth - (columnGap * 2f)) / 3f;
                    labelWidth = Math.Min(
                        Helper_ReferenceBookStyle.LabelWidthMm,
                        Math.Max(28f, columnWidth * 0.42f)
                    );
                    gutter = TwoColumnRowLabelValueGutterMm;
                }
                else if (columns == 2)
                {
                    columnGap = TwoColumnGapMm;
                    columnWidth = (detailWidth - columnGap) / 2f;
                    labelWidth = Math.Min(
                        Helper_ReferenceBookStyle.LabelWidthMm,
                        Math.Max(27f, columnWidth * 0.36f)
                    );
                    gutter = TwoColumnRowLabelValueGutterMm;
                }
                else
                {
                    columnGap = 0f;
                    columnWidth = detailWidth;

                    if (sideBySide)
                    {
                        labelWidth = Helper_ReferenceBookStyle.LabelWidthMm;
                        gutter = RowLabelValueGutterMm;
                    }
                    else
                    {
                        labelWidth = Math.Min(
                            Helper_ReferenceBookStyle.LabelWidthMm,
                            Math.Max(22f, detailWidth * 0.34f)
                        );
                        gutter = RowLabelValueGutterMm;
                    }
                }

                var labelTextX = detailLeft + 1.0f;
                var labelWrapWidth = Math.Max(12f, labelWidth - 1f);
                var valueTextX = detailLeft + labelWidth + gutter;
                var valueWidth = Math.Max(15f, detailLeft + columnWidth - valueTextX);

                var rows = new List<CardRow>(rowDefinitions.Count);
                foreach (var (label, value, shaded) in rowDefinitions)
                {
                    var labelLines = Lines(
                        string.IsNullOrEmpty(label) ? " " : label,
                        Helper_ReferenceBookStyle.BodyPt,
                        bold: true,
                        labelWrapWidth
                    );
                    var valueLines = Lines(
                        string.IsNullOrWhiteSpace(value) ? "Not specified" : value,
                        Helper_ReferenceBookStyle.BodyPt,
                        bold: false,
                        valueWidth
                    );
                    rows.Add(new CardRow(labelLines, valueLines, shaded));
                }

                var rowsTotal = 0f;
                for (var rowIndex = 0; rowIndex < rows.Count; rowIndex += columns)
                {
                    var rowHeight = 0f;

                    for (
                        var columnOffset = 0;
                        columnOffset < columns && rowIndex + columnOffset < rows.Count;
                        columnOffset++
                    )
                    {
                        var row = rows[rowIndex + columnOffset];
                        rowHeight = Math.Max(
                            rowHeight,
                            RowHeightForLines(
                                Math.Max(row.LabelLines.Count, row.ValueLines.Count),
                                rowLineHeight,
                                profile.RowPaddingMm,
                                profile.RowMinimumHeightMm
                            )
                        );
                    }

                    rowsTotal += rowHeight;
                }

                var normalContentHeight = sideBySide
                    ? Math.Max(
                        Math.Max(profile.CardMinContentHeightMm, photoBlockHeight),
                        rowsTotal + profile.CardRowsExtraMm
                    )
                    : photoBlockHeight + 4f + rowsTotal;
                var fullHeight =
                    headerNormalHeight
                    + profile.CardBodyTopGapMm
                    + normalContentHeight
                    + profile.CardBottomGapMm;

                return (
                    rows,
                    columns,
                    columnWidth,
                    labelTextX,
                    labelWrapWidth,
                    valueTextX,
                    valueWidth,
                    fullHeight
                );
            }

            var autoColumns = sideBySide && detailWidth >= TwoColumnDetailMinWidthMm ? 2 : 1;
            var requestedColumns = profile.FieldColumns == 0 ? autoColumns : profile.FieldColumns;
            var layout = BuildLayout(requestedColumns);

            if (
                profile.FieldColumns == 0
                && autoColumns == 2
                && layout.FullHeight > fullBodyHeight
            )
            {
                layout = BuildLayout(1);
            }

            return new CardMeasurement(
                card,
                index,
                layout.Rows,
                sideBySide,
                layout.Columns,
                layout.ColumnWidth,
                layout.Columns > 1 ? TwoColumnGapMm : 0f,
                headerNormalLines,
                headerContinuationLines,
                headerNormalHeight,
                headerContinuationHeight,
                headerLineHeight,
                layout.LabelTextX,
                layout.LabelWrapWidth,
                layout.ValueTextX,
                layout.ValueWidth,
                rowLineHeight,
                innerRight,
                photoLeft,
                detailLeft,
                displayPhoto,
                fallbackUsed,
                captionOutside,
                placeholder,
                captionLineHeight,
                photoBlockHeight,
                profile.PhotoHeightMm,
                profile.CaptionGapMm,
                profile.CardBodyTopGapMm,
                profile.CardBottomGapMm,
                profile.RowPaddingMm,
                profile.RowMinimumHeightMm,
                layout.FullHeight
            );
        }

        private float RowStartFor(
            CardMeasurement card,
            float cardTop,
            float headerHeight,
            bool includePhoto
        )
        {
            var bodyTop = cardTop + headerHeight + card.CardBodyTopGapMm;

            if (card.SideBySide || !includePhoto)
            {
                return bodyTop;
            }

            return bodyTop + card.PhotoBlockHeight + 4f;
        }

        private List<Model_PrintReferenceElement> RenderCardSegment(
            CardMeasurement card,
            float cardTop,
            IReadOnlyList<string> headerLines,
            List<RowPlacement> placements,
            bool includePhoto,
            float? fixedFrameHeight
        )
        {
            var elements = new List<Model_PrintReferenceElement>();
            var headerHeight = CardHeaderPartTopMm + headerLines.Count * card.HeaderLineHeight;
            var naturalFrameHeight = SegmentFrameHeightFor(
                card,
                cardTop,
                headerHeight,
                includePhoto,
                placements
            );
            var frameHeight = fixedFrameHeight ?? naturalFrameHeight;
            var contentOffset = Math.Max(0f, (frameHeight - naturalFrameHeight) / 2f);
            var bodyTop = cardTop + headerHeight + card.CardBodyTopGapMm + contentOffset;
            var rowStart = RowStartFor(card, cardTop, headerHeight, includePhoto) + contentOffset;
            var currentY = rowStart;

            var cardRect = new RectangleF(_safeLeft, cardTop, _contentWidth, frameHeight);

            elements.Add(
                RectangleElement(
                    cardRect,
                    Helper_ReferenceBookStyle.White,
                    null,
                    0f
                )
            );

            elements.Add(
                RectangleElement(
                    new RectangleF(
                        _safeLeft,
                        cardTop,
                        Helper_ReferenceBookStyle.CardAccentStripMm,
                        headerHeight
                    ),
                    Helper_ReferenceBookStyle.Accent,
                    null,
                    0f
                )
            );

            elements.Add(
                RectangleElement(
                    new RectangleF(
                        _safeLeft + Helper_ReferenceBookStyle.CardAccentStripMm,
                        cardTop,
                        _contentWidth - Helper_ReferenceBookStyle.CardAccentStripMm,
                        headerHeight
                    ),
                    Helper_ReferenceBookStyle.Pale,
                    null,
                    0f
                )
            );

            elements.Add(
                TextElement(
                    _safeLeft + CardHeaderTextLeftMm,
                    cardTop + CardHeaderLabelTopMm,
                    Math.Max(20f, _contentWidth - CardHeaderTextLeftMm - 4.2f),
                    Measure(
                        "PART ID",
                        Helper_ReferenceBookStyle.CaptionPt,
                        bold: true,
                        Math.Max(20f, _contentWidth - CardHeaderTextLeftMm - 4.2f),
                        CardHeaderLabelLineHeightMm
                    ),
                    Helper_ReferenceBookStyle.Accent,
                    Helper_ReferenceBookStyle.CaptionPt,
                    bold: true
                )
            );

            elements.Add(
                TextElement(
                    _safeLeft + CardHeaderTextLeftMm,
                    cardTop + CardHeaderPartTopMm,
                    Math.Max(20f, _contentWidth - CardHeaderTextLeftMm - 4.2f),
                    new TextBlock(headerLines, card.HeaderLineHeight),
                    Helper_ReferenceBookStyle.Ink,
                    Helper_ReferenceBookStyle.PartIdentifierPt,
                    bold: true
                )
            );

            if (includePhoto)
            {
                AddPhotoElements(elements, card, bodyTop);
            }

            var gridRows = placements
                .Select(placement =>
                {
                    var lines = Math.Max(
                        placement.Row.LabelLines.Count,
                        placement.ValueLines.Count
                    );

                    return new
                    {
                        Placement = placement,
                        Column =
                            card.FieldColumns > 1
                                ? placement.RowIndex % card.FieldColumns
                                : 0,
                        GridRow =
                            card.FieldColumns > 1
                                ? placement.RowIndex / card.FieldColumns
                                : placement.RowIndex,
                        Lines = lines,
                        Height = RowHeightForLines(
                            lines,
                            card.RowLineHeight,
                            card.RowPaddingMm,
                            card.RowMinimumHeightMm
                        ),
                    };
                })
                .GroupBy(cell => cell.GridRow)
                .OrderBy(group => group.Key)
                .ToList();

            foreach (var gridRow in gridRows)
            {
                var rowHeight = gridRow.Max(cell => cell.Height);

                foreach (var cell in gridRow.OrderBy(cell => cell.Column))
                {
                    var row = cell.Placement.Row;
                    var columnX =
                        cell.Column
                        * (card.FieldColumnWidth + card.FieldColumnGap);
                    var cellLeft = card.DetailLeft + columnX;

                    if (row.Shaded)
                    {
                        elements.Add(
                            RectangleElement(
                                new RectangleF(
                                    _safeLeft + cellLeft,
                                    currentY,
                                    card.FieldColumnWidth,
                                    rowHeight
                                ),
                                Helper_ReferenceBookStyle.Pale,
                                null,
                                0f
                            )
                        );
                    }

                    var textHeight = cell.Lines * card.RowLineHeight;
                    var textTop =
                        currentY + Math.Max(0f, (rowHeight - textHeight) / 2f);

                    elements.Add(
                        TextElement(
                            _safeLeft + card.LabelTextX + columnX,
                            textTop,
                            card.LabelWrapWidth,
                            new TextBlock(row.LabelLines, card.RowLineHeight),
                            Helper_ReferenceBookStyle.Ink,
                            Helper_ReferenceBookStyle.BodyPt,
                            bold: true
                        )
                    );

                    elements.Add(
                        TextElement(
                            _safeLeft + card.ValueTextX + columnX,
                            textTop,
                            card.ValueWidth,
                            new TextBlock(
                                cell.Placement.ValueLines,
                                card.RowLineHeight
                            ),
                            Helper_ReferenceBookStyle.Text,
                            Helper_ReferenceBookStyle.BodyPt,
                            bold: false
                        )
                    );
                }

                elements.Add(
                    LineElement(
                        _safeLeft + card.DetailLeft,
                        currentY + rowHeight,
                        _safeLeft + card.InnerRight,
                        currentY + rowHeight,
                        Helper_ReferenceBookStyle.Rule,
                        0.2f
                    )
                );

                currentY += rowHeight;
            }

            elements.Add(
                RectangleElement(
                    cardRect,
                    null,
                    Helper_ReferenceBookStyle.Rule,
                    Helper_ReferenceBookStyle.CardBorderMm
                )
            );

            return elements;
        }

        private void AddPhotoElements(
            List<Model_PrintReferenceElement> elements,
            CardMeasurement card,
            float bodyTop
        )
        {
            var photoRect = new RectangleF(
                _safeLeft + card.PhotoLeft,
                bodyTop,
                Helper_ReferenceBookStyle.PhotoWidthMm,
                card.PhotoHeightMm
            );

            elements.Add(
                RectangleElement(
                    photoRect,
                    Helper_ReferenceBookStyle.Light,
                    Helper_ReferenceBookStyle.Rule,
                    0.23f
                )
            );

            if (card.DisplayPhoto is not null)
            {
                var insetX = card.FallbackUsed ? 2.4f : 1.2f;
                var insetY = card.FallbackUsed ? 1.1f : 1.2f;
                elements.Add(
                    ImageElement(
                        new RectangleF(
                            photoRect.X + insetX,
                            photoRect.Y + insetY,
                            photoRect.Width - (insetX * 2f),
                            photoRect.Height - (insetY * 2f)
                        ),
                        card.DisplayPhoto
                    )
                );
            }
            else if (card.Placeholder is not null)
            {
                var placeholderBlock = Measure(
                    card.Placeholder,
                    Helper_ReferenceBookStyle.CaptionPt,
                    bold: true,
                    photoRect.Width - 6f,
                    card.CaptionLineHeight
                );
                elements.Add(
                    TextElement(
                        photoRect.X + 3f,
                        photoRect.Y + Math.Max(2f, (photoRect.Height - placeholderBlock.Height) / 2f),
                        photoRect.Width - 6f,
                        placeholderBlock,
                        Helper_ReferenceBookStyle.Muted,
                        Helper_ReferenceBookStyle.CaptionPt,
                        bold: true,
                        Enum_PrintReferenceTextAlign.Center
                    )
                );
            }

            if (card.CaptionOutside is not null)
            {
                var captionBlock = Measure(
                    card.CaptionOutside,
                    Helper_ReferenceBookStyle.CaptionPt,
                    bold: false,
                    photoRect.Width,
                    card.CaptionLineHeight
                );
                elements.Add(
                    TextElement(
                        photoRect.X,
                        photoRect.Bottom + card.CaptionGapMm,
                        photoRect.Width,
                        captionBlock,
                        Helper_ReferenceBookStyle.Muted,
                        Helper_ReferenceBookStyle.CaptionPt,
                        bold: false,
                        Enum_PrintReferenceTextAlign.Center
                    )
                );
            }
        }

        private float SegmentFrameHeight(
            CardMeasurement card,
            float cardTop,
            float headerHeight,
            bool includePhoto,
            List<RowPlacement> placements
        )
        {
            var bodyTop = cardTop + headerHeight + card.CardBodyTopGapMm;
            var rowStart = RowStartFor(card, cardTop, headerHeight, includePhoto);
            var currentY = rowStart;

            foreach (var placement in placements)
            {
                currentY += RowHeightForLines(
                    Math.Max(placement.Row.LabelLines.Count, placement.ValueLines.Count),
                    card.RowLineHeight,
                    card.RowPaddingMm,
                    card.RowMinimumHeightMm
                );
            }

            var contentBottom = currentY;

            if (includePhoto)
            {
                contentBottom = Math.Max(contentBottom, bodyTop + card.PhotoBlockHeight);
            }

            return Math.Max(1f, contentBottom - cardTop + card.CardBottomGapMm);
        }

        private float SegmentFrameHeightFor(
            CardMeasurement card,
            float cardTop,
            float headerHeight,
            bool includePhoto,
            List<RowPlacement> placements
        ) => SegmentFrameHeight(card, cardTop, headerHeight, includePhoto, placements);

        private static float RowHeightForLines(
            int lineCount,
            float lineHeight,
            float padding,
            float minimumHeight
        ) =>
            Math.Max(
                minimumHeight,
                (Math.Max(1, lineCount) * lineHeight) + padding
            );

        private static float RowMinimumHeightWithPadding() => Helper_ReferenceBookStyle.RowMinimumHeightMm;

        private float AddRunningHeader(
            List<Model_PrintReferenceElement> elements,
            string rightLabel
        )
        {
            elements.Add(
                TextElement(
                    _safeLeft,
                    _headerTop,
                    _headerLeftWidth,
                    _runningTitle,
                    Helper_ReferenceBookStyle.Ink,
                    Helper_ReferenceBookStyle.SupportingPt,
                    bold: true
                )
            );

            var rightLineHeight = LineHeight(
                Helper_ReferenceBookStyle.FooterPt,
                bold: false,
                HeaderRightLineHeightMm
            );
            var rightBlock = Measure(
                rightLabel,
                Helper_ReferenceBookStyle.FooterPt,
                bold: false,
                _headerRightWidth,
                rightLineHeight
            );
            elements.Add(
                TextElement(
                    _safeRight - _headerRightWidth,
                    _headerTop,
                    _headerRightWidth,
                    rightBlock,
                    Helper_ReferenceBookStyle.Muted,
                    Helper_ReferenceBookStyle.FooterPt,
                    bold: false,
                    Enum_PrintReferenceTextAlign.Right
                )
            );

            elements.Add(
                LineElement(
                    _safeLeft,
                    _headerRuleY,
                    _safeRight,
                    _headerRuleY,
                    Helper_ReferenceBookStyle.Accent,
                    0.42f
                )
            );

            return _headerRuleY;
        }

        private void AddFooter(
            List<Model_PrintReferenceElement> elements,
            string context,
            int pageNumber,
            int pageCount
        )
        {
            var leftTitle = Measure(
                _book.Title,
                Helper_ReferenceBookStyle.FooterPt,
                bold: true,
                _footerLeftWidth,
                FooterTitleLineHeightMm
            );
            var leftDate = Measure(
                $"Generated {_book.GeneratedOn}",
                Helper_ReferenceBookStyle.CaptionPt,
                bold: false,
                _footerLeftWidth,
                FooterSecondaryLineHeightMm
            );
            var rightPage = Measure(
                $"Page {pageNumber} of {pageCount}",
                Helper_ReferenceBookStyle.FooterPt,
                bold: true,
                _footerRightWidth,
                FooterTitleLineHeightMm
            );
            var rightContext = Measure(
                context,
                Helper_ReferenceBookStyle.CaptionPt,
                bold: false,
                _footerRightWidth,
                FooterSecondaryLineHeightMm
            );

            var leftHeight = leftTitle.Height + 0.4f + leftDate.Height;
            var rightHeight = rightPage.Height + 0.4f + rightContext.Height;
            var footerHeight = Math.Max(leftHeight, rightHeight);
            var textTop = _safeBottom - footerHeight;
            var ruleY = textTop - FooterRuleGapMm;

            elements.Add(
                LineElement(
                    _safeLeft,
                    ruleY,
                    _safeRight,
                    ruleY,
                    Helper_ReferenceBookStyle.Accent,
                    0.35f
                )
            );
            elements.Add(
                TextElement(
                    _safeLeft,
                    textTop,
                    _footerLeftWidth,
                    leftTitle,
                    Helper_ReferenceBookStyle.Ink,
                    Helper_ReferenceBookStyle.FooterPt,
                    bold: true
                )
            );
            elements.Add(
                TextElement(
                    _safeLeft,
                    textTop + leftTitle.Height + 0.4f,
                    _footerLeftWidth,
                    leftDate,
                    Helper_ReferenceBookStyle.Muted,
                    Helper_ReferenceBookStyle.CaptionPt,
                    bold: false
                )
            );
            elements.Add(
                TextElement(
                    _safeRight - _footerRightWidth,
                    textTop,
                    _footerRightWidth,
                    rightPage,
                    Helper_ReferenceBookStyle.Ink,
                    Helper_ReferenceBookStyle.FooterPt,
                    bold: true,
                    Enum_PrintReferenceTextAlign.Right
                )
            );
            elements.Add(
                TextElement(
                    _safeRight - _footerRightWidth,
                    textTop + rightPage.Height + 0.4f,
                    _footerRightWidth,
                    rightContext,
                    Helper_ReferenceBookStyle.Muted,
                    Helper_ReferenceBookStyle.CaptionPt,
                    bold: false,
                    Enum_PrintReferenceTextAlign.Right
                )
            );
        }

        private float LineHeight(float fontSizePt, bool bold, float preferredMm) =>
            Math.Max(preferredMm, _metrics.FontHeight(fontSizePt, bold));

        private IReadOnlyList<string> Lines(
            string? text,
            float fontSizePt,
            bool bold,
            float maxWidthMm
        ) => _metrics.Wrap(text, fontSizePt, bold, maxWidthMm);

        private TextBlock Measure(
            string? text,
            float fontSizePt,
            bool bold,
            float maxWidthMm,
            float preferredLineHeightMm
        ) =>
            new(
                Lines(text, fontSizePt, bold, maxWidthMm),
                LineHeight(fontSizePt, bold, preferredLineHeightMm)
            );

        private Model_PrintReferenceElement TextElement(
            float x,
            float y,
            float width,
            TextBlock block,
            string colorHex,
            float fontSizePt,
            bool bold,
            Enum_PrintReferenceTextAlign align = Enum_PrintReferenceTextAlign.Left
        ) =>
            new(
                Enum_PrintReferenceElementKind.Text,
                new RectangleF(x, y, width, block.Height),
                block.Lines,
                fontSizePt,
                bold,
                colorHex,
                Align: align,
                LineHeightMm: block.LineHeight
            );

        private static Model_PrintReferenceElement LineElement(
            float x1,
            float y1,
            float x2,
            float y2,
            string strokeHex,
            float strokeWidthMm
        ) =>
            new(
                Enum_PrintReferenceElementKind.Line,
                new RectangleF(
                    Math.Min(x1, x2),
                    Math.Min(y1, y2),
                    Math.Abs(x2 - x1),
                    Math.Abs(y2 - y1)
                ),
                StrokeHex: strokeHex,
                StrokeWidthMm: strokeWidthMm
            );

        private static Model_PrintReferenceElement RectangleElement(
            RectangleF bounds,
            string? fillHex,
            string? strokeHex,
            float strokeWidthMm
        ) =>
            new(
                Enum_PrintReferenceElementKind.Rectangle,
                bounds,
                FillHex: fillHex,
                StrokeHex: strokeHex,
                StrokeWidthMm: strokeWidthMm
            );

        private static Model_PrintReferenceElement ImageElement(RectangleF bounds, byte[] bytes) =>
            new(
                Enum_PrintReferenceElementKind.Image,
                bounds,
                Image: bytes
            );
    }

    private sealed class TextMeasurer : IDisposable
    {
        private readonly Bitmap _bitmap;
        private readonly Graphics _graphics;
        private readonly Dictionary<(float Size, bool Bold), Font> _fonts = [];
        private readonly Dictionary<(float Size, bool Bold), float> _heights = [];
        private readonly StringFormat _format;

        internal TextMeasurer()
        {
            _bitmap = new Bitmap(1, 1);
            _graphics = Graphics.FromImage(_bitmap);
            _graphics.PageUnit = GraphicsUnit.Millimeter;
            _format = new StringFormat(StringFormat.GenericTypographic)
            {
                FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces,
                Trimming = StringTrimming.None,
            };
        }

        internal float FontHeight(float sizePt, bool bold)
        {
            var key = (sizePt, bold);

            if (_heights.TryGetValue(key, out var height))
            {
                return height;
            }

            var font = FontFor(key);
            height = Math.Max(1f, font.GetHeight(_graphics));
            _heights[key] = height;
            return height;
        }

        internal float MeasureWidth(string? text, float sizePt, bool bold)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            var font = FontFor((sizePt, bold));
            var size = _graphics.MeasureString(text, font, new PointF(0f, 0f), _format);
            return size.Width;
        }

        internal IReadOnlyList<string> Wrap(
            string? text,
            float sizePt,
            bool bold,
            float maxWidthMm
        )
        {
            var value = text ?? string.Empty;
            var paragraphs = value.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var lines = new List<string>();

            foreach (var paragraph in paragraphs)
            {
                if (paragraph.Length == 0)
                {
                    lines.Add(string.Empty);
                    continue;
                }

                var start = 0;
                while (start < paragraph.Length)
                {
                    var fitEnd = FindFurthestFit(paragraph, start, sizePt, bold, maxWidthMm);

                    if (fitEnd <= start)
                    {
                        fitEnd = start + 1;
                    }

                    var breakAt = fitEnd;

                    if (fitEnd < paragraph.Length)
                    {
                        var lastWhitespace = -1;
                        for (var index = fitEnd - 1; index >= start; index--)
                        {
                            if (char.IsWhiteSpace(paragraph[index]))
                            {
                                lastWhitespace = index;
                                break;
                            }
                        }

                        if (lastWhitespace >= start)
                        {
                            var end = lastWhitespace + 1;
                            while (
                                end < paragraph.Length
                                && char.IsWhiteSpace(paragraph[end])
                            )
                            {
                                end++;
                            }

                            if (end > start)
                            {
                                breakAt = end;
                            }
                        }
                    }

                    lines.Add(paragraph.Substring(start, breakAt - start));
                    start = breakAt;
                }
            }

            if (lines.Count == 0)
            {
                lines.Add(string.Empty);
            }

            return lines;
        }

        private int FindFurthestFit(
            string paragraph,
            int start,
            float sizePt,
            bool bold,
            float maxWidthMm
        )
        {
            var low = start;
            var high = paragraph.Length;

            while (low < high)
            {
                var mid = low + ((high - low + 1) / 2);
                var slice = paragraph.Substring(start, mid - start);

                if (MeasureWidth(slice, sizePt, bold) <= maxWidthMm + 0.001f)
                {
                    low = mid;
                }
                else
                {
                    high = mid - 1;
                }
            }

            return low;
        }

        private Font FontFor((float Size, bool Bold) key)
        {
            if (!_fonts.TryGetValue(key, out var font))
            {
                font = new Font(
                    "Segoe UI",
                    key.Size,
                    key.Bold ? FontStyle.Bold : FontStyle.Regular,
                    GraphicsUnit.Point
                );
                _fonts[key] = font;
            }

            return font;
        }

        public void Dispose()
        {
            foreach (var font in _fonts.Values)
            {
                font.Dispose();
            }

            _format.Dispose();
            _graphics.Dispose();
            _bitmap.Dispose();
        }
    }

    private sealed class PageDraft
    {
        internal PageDraft(Enum_PrintReferencePageKind kind)
        {
            Kind = kind;
        }

        internal Enum_PrintReferencePageKind Kind { get; }

        internal List<Model_PrintReferenceElement> Elements { get; } = [];

        internal string FooterContext { get; set; } = string.Empty;
    }

    private sealed class SectionPageBuilder
    {
        internal SectionPageBuilder(PageDraft draft, float currentY)
        {
            Draft = draft;
            CurrentY = currentY;
        }

        internal PageDraft Draft { get; }

        internal float CurrentY { get; set; }

        internal HashSet<int> PartIndexes { get; } = [];

        internal List<CardMeasurement> Cards { get; } = [];
    }

    private sealed class ContentsPageBuilder
    {
        internal ContentsPageBuilder(PageDraft draft, float currentY, float tableTop)
        {
            Draft = draft;
            CurrentY = currentY;
            TableTop = tableTop;
        }

        internal PageDraft Draft { get; }

        internal float CurrentY { get; set; }

        internal float TableTop { get; }

        internal int Rows { get; set; }
    }

    private sealed class SectionLayout
    {
        internal SectionLayout(
            int sectionIndex,
            string typeName,
            int cardCount,
            List<SectionPageBuilder> pages
        )
        {
            SectionIndex = sectionIndex;
            TypeName = typeName;
            CardCount = cardCount;
            Pages = pages.Select(page => page.Draft).ToList();
        }

        internal int SectionIndex { get; }

        internal string TypeName { get; }

        internal int CardCount { get; }

        internal List<PageDraft> Pages { get; }
    }

    private sealed record TextBlock(IReadOnlyList<string> Lines, float LineHeight)
    {
        internal float Height => Lines.Count * LineHeight;
    }

    private sealed record CardRow(
        IReadOnlyList<string> LabelLines,
        IReadOnlyList<string> ValueLines,
        bool Shaded
    );

    private sealed record RowPlacement(
        CardRow Row,
        IReadOnlyList<string> ValueLines,
        int RowIndex
    );

    private readonly record struct RowCursor(int Index, int ValueOffset);

    private sealed record CardLayoutProfile(
        int FieldColumns,
        float PhotoHeightMm,
        float CaptionGapMm,
        float CardMinContentHeightMm,
        float CardBodyTopGapMm,
        float CardBottomGapMm,
        float RowPaddingMm,
        float RowMinimumHeightMm,
        float CardRowsExtraMm
    );

    private sealed record CardMeasurement(
        Model_PrintReferenceCard Card,
        int Index,
        IReadOnlyList<CardRow> Rows,
        bool SideBySide,
        int FieldColumns,
        float FieldColumnWidth,
        float FieldColumnGap,
        IReadOnlyList<string> HeaderNormalLines,
        IReadOnlyList<string> HeaderContinuationLines,
        float HeaderNormalHeight,
        float HeaderContinuationHeight,
        float HeaderLineHeight,
        float LabelTextX,
        float LabelWrapWidth,
        float ValueTextX,
        float ValueWidth,
        float RowLineHeight,
        float InnerRight,
        float PhotoLeft,
        float DetailLeft,
        byte[]? DisplayPhoto,
        bool FallbackUsed,
        string? CaptionOutside,
        string? Placeholder,
        float CaptionLineHeight,
        float PhotoBlockHeight,
        float PhotoHeightMm,
        float CaptionGapMm,
        float CardBodyTopGapMm,
        float CardBottomGapMm,
        float RowPaddingMm,
        float RowMinimumHeightMm,
        float FullHeight
    );
}
