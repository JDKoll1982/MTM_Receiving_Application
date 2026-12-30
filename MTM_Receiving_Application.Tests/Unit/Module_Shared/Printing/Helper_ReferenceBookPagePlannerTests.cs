using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

public sealed class Helper_ReferenceBookPagePlannerTests
{
    private static readonly RectangleF s_letter = new(0f, 0f, 215.9f, 279.4f);
    private static readonly SizeF s_letterSize = new(215.9f, 279.4f);

    [Fact]
    public void BuildPlan_ShouldMatchMockupOrderAndPageRanges_WhenCoverAndContentsAreEnabled()
    {
        var plan = BuildSampleBook();

        plan.Count.Should().Be(6);
        plan.Pages.Select(page => page.Reference!.Kind).Should().Equal(
            Enum_PrintReferencePageKind.Cover,
            Enum_PrintReferencePageKind.Contents,
            Enum_PrintReferencePageKind.Section,
            Enum_PrintReferencePageKind.Section,
            Enum_PrintReferencePageKind.Section,
            Enum_PrintReferencePageKind.Section
        );

        var cover = PageText(plan.Pages[0].Reference!);
        cover.Should().Contain("Non-Inventoried Reference Book");
        cover.Should().Contain("Dunnage types");
        cover.Should().Contain("Selected parts");
        cover.Should().Contain("December 28, 2026");
        cover.Should().Contain("TEST-Operator");

        var contents = PageText(plan.Pages[1].Reference!);
        contents.Should().Contain("Table of contents");
        contents.Should().Contain("Foam inserts");
        contents.Should().Contain("Pallets");
        contents.Should().Contain("Totes");
        contents.Should().Contain("3-4");
        contents.Should().Contain("5");
        contents.Should().Contain("6");
        contents.Should().Contain("Total selected parts");

        var foamFirst = PageText(plan.Pages[2].Reference!);
        foamFirst.Should().Contain("Foam inserts");
        foamFirst.Should().Contain("3 selected parts");
        foamFirst.Should().Contain("Parts 1-2 of 3");
        foamFirst.Should().Contain("TEST-FM-001").And.Contain("TEST-FM-002");

        var foamContinuation = PageText(plan.Pages[3].Reference!);
        foamContinuation.Should().Contain("CONTINUED");
        foamContinuation.Should().Contain("Part 3 of 3");
        foamContinuation.Should().Contain("TEST-FM-003-LONG-IDENTIFIER");
        foamContinuation.Should().Contain("Not specified");
        foamContinuation.Should().Contain("No image available");

        for (var index = 0; index < plan.Count; index++)
        {
            PageText(plan.Pages[index].Reference!).Should().Contain($"Page {index + 1} of 6");
        }
    }

    [Theory]
    [InlineData(false, false, 4)]
    [InlineData(true, false, 5)]
    [InlineData(false, true, 5)]
    [InlineData(true, true, 6)]
    public void BuildPlan_ShouldExcludeDisabledFrontMatter_WhenOptionsToggle(
        bool cover,
        bool contents,
        int expectedPages
    )
    {
        var plan = BuildSampleBook(cover, contents);

        plan.Count.Should().Be(expectedPages);

        if (!cover)
        {
            plan.Pages.Should().NotContain(page => page.Reference!.Kind == Enum_PrintReferencePageKind.Cover);
        }

        if (!contents)
        {
            plan.Pages.Should().NotContain(page => page.Reference!.Kind == Enum_PrintReferencePageKind.Contents);
        }

        plan.Pages.Should().OnlyContain(page => page.Reference!.Elements.Count > 0);
        plan.Pages
            .Select((page, index) => PageText(page.Reference!).Contains($"Page {index + 1} of {expectedPages}"))
            .Should()
            .OnlyContain(found => found);
    }

    [Fact]
    public void BuildPlan_ShouldPaginateContentsWithExactRanges_WhenManySectionsAreSelected()
    {
        var sections = Enumerable
            .Range(1, 30)
            .Select(index => Section($"TEST Type {index:00}", Card($"TEST-PART-{index:000}")))
            .ToArray();
        var book = Book(sections, cover: true, contents: true);

        var plan = Plan(book);

        var contentsPages = plan.Pages
            .Where(page => page.Reference!.Kind == Enum_PrintReferencePageKind.Contents)
            .Select(page => page.Reference!)
            .ToList();
        contentsPages.Count.Should().BeGreaterThan(1, "thirty rows cannot fit on one contents page");
        contentsPages.Should().OnlyContain(page => PageText(page).Contains("Table of contents"));
        contentsPages.Should().OnlyContain(page => PageText(page).Contains("DUNNAGE TYPE"));
        contentsPages.Take(contentsPages.Count - 1).Should().OnlyContain(page => !PageText(page).Contains("Total selected parts"));
        PageText(contentsPages[^1]).Should().Contain("Total selected parts");

        var firstSectionPage = 1 + contentsPages.Count + 1;
        var expectedRanges = Enumerable
            .Range(0, 30)
            .Select(index => (firstSectionPage + index).ToString())
            .ToList();
        var printedRanges = contentsPages
            .SelectMany(page => page.Elements)
            .Where(element =>
                element.Kind == Enum_PrintReferenceElementKind.Text
                && element.FontSizePt == 13f
                && element.Bold
                && element.Align == Enum_PrintReferenceTextAlign.Right
                && element.Lines is { Count: 1 }
                && element.Bounds.Right > 190f
            )
            .Select(element => element.Lines![0])
            .ToList();
        printedRanges.Should().Equal(expectedRanges);
        plan.Count.Should().Be(1 + contentsPages.Count + 30);
    }

    [Fact]
    public void BuildPlan_ShouldUseSingularCountsAndSinglePartRange_WhenSectionHasOnePart()
    {
        var book = Book(Section("Pallets", Card("TEST-PLT-001")), cover: true, contents: true);

        var plan = Plan(book);

        plan.Count.Should().Be(3);
        var coverText = PageText(plan.Pages[0].Reference!);
        coverText.Should().Contain("Dunnage type").And.NotContain("Dunnage types");
        coverText.Should().Contain("Selected part").And.NotContain("Selected parts");
        var sectionText = PageText(plan.Pages[2].Reference!);
        sectionText.Should().Contain("1 selected part").And.NotContain("1 selected parts");
        sectionText.Should().Contain("Part 1 of 1").And.NotContain("Parts");
    }

    [Fact]
    public void BuildPlan_ShouldKeepCardTogether_WhenItFitsFreshPage()
    {
        var book = Book(
            Section("Pallets", Enumerable.Range(1, 5).Select(index => Card($"TEST-PLT-{index:000}", photo: Png(300, 220))).ToArray()),
            cover: false,
            contents: false
        );

        var plan = Plan(book);

        plan.Count.Should().Be(2);
        plan.Pages.Should().OnlyContain(page => page.Reference!.Kind == Enum_PrintReferencePageKind.Section);
        var allText = string.Join("\n", plan.Pages.Select(page => PageText(page.Reference!)));
        allText.Should().NotContain("(continued)");
        foreach (var id in new[] { "TEST-PLT-001", "TEST-PLT-002", "TEST-PLT-003", "TEST-PLT-004", "TEST-PLT-005" })
        {
            PageText(plan.Pages[0].Reference!).Contains(id)
                .Should()
                .NotBe(PageText(plan.Pages[1].Reference!).Contains(id), $"{id} belongs to one page only");
        }
        PageText(plan.Pages[0].Reference!).Should().Contain("TEST-PLT-004");
        PageText(plan.Pages[1].Reference!).Should().Contain("TEST-PLT-005");
    }

    [Fact]
    public void BuildPlan_ShouldFitThreeCardsOnOneLandscapePage_WhenEachCardHasSixFields()
    {
        var book = Book(
            Section(
                "Corrugated Boxes",
                Enumerable
                    .Range(1, 3)
                    .Select(index =>
                        Card(
                            $"TEST-BOX-{index:000}",
                            "D-04",
                            "Boxes",
                            Png(300, 220),
                            true,
                            ("Length", "32"),
                            ("Width", "32"),
                            ("Wall Thickness", "Double Walled"),
                            ("Height", "25")
                        )
                    )
                    .ToArray()
            ),
            cover: false,
            contents: false
        );
        var area = new RectangleF(4f, 4f, 271.4f, 207.9f);
        var pageSize = new SizeF(279.4f, 215.9f);

        var plan = Plan(book, area, pageSize);

        plan.Count.Should().Be(1);
        var pageText = PageText(plan.Pages[0].Reference!);
        pageText.Should().Contain("TEST-BOX-001").And.Contain("TEST-BOX-002").And.Contain("TEST-BOX-003");
        pageText.Should().NotContain("(continued)");
        AssertInsideSafeArea(plan, area, pageSize);

        var homeLocations = plan.Pages[0]
            .Reference!.Elements.Where(element => element.Lines?.SequenceEqual((string[])["Home location"]) == true)
            .ToList();
        var quantityTypes = plan.Pages[0]
            .Reference!.Elements.Where(element => element.Lines?.SequenceEqual((string[])["Quantity type"]) == true)
            .ToList();
        homeLocations.Should().HaveCount(3);
        quantityTypes.Should().HaveCount(3);
        quantityTypes[0].Bounds.Left.Should().BeGreaterThan(homeLocations[0].Bounds.Left);
        quantityTypes[0]
            .Bounds.Top.Should()
            .BeApproximately(homeLocations[0].Bounds.Top, 0.05f);
    }

    [Fact]
    public void BuildPlan_ShouldFitThreeCardsOnOneLandscapePage_WhenPhotosUseTheFallbackCaption()
    {
        var book = Book(
            (Model_PrintReferenceSection[])[
                Section(
                    "Bags",
                    Enumerable
                        .Range(1, 3)
                        .Select(index =>
                            Card(
                                $"TEST-BAG-{index:000}",
                                "D-04",
                                "Bags",
                                null,
                                false,
                                ("Length", "32"),
                                ("Width", "32"),
                                ("Height", "25"),
                                ("Style", "Lay Flat")
                            )
                        )
                        .ToArray()
                ),
            ],
            cover: false,
            contents: false,
            fallback: Png(200, 200)
        );
        var area = new RectangleF(4f, 4f, 271.4f, 207.9f);
        var pageSize = new SizeF(279.4f, 215.9f);

        var plan = Plan(book, area, pageSize);

        plan.Count.Should().Be(1);
        var pageText = PageText(plan.Pages[0].Reference!);
        pageText.Should().Contain("TEST-BAG-001").And.Contain("TEST-BAG-002").And.Contain("TEST-BAG-003");
        pageText.Should().NotContain("(continued)");
        AssertInsideSafeArea(plan, area, pageSize);
    }

    [Fact]
    public void BuildPlan_ShouldFitThreeDenseCardsOnOneLandscapePage_WhenEachCardHasTenRows()
    {
        var book = Book(
            Section(
                "Dense",
                Enumerable
                    .Range(1, 3)
                    .Select(index =>
                        Card(
                            $"TEST-DENSE-{index:000}",
                            "D-04",
                            "Boxes",
                            Png(300, 220),
                            true,
                            ("Length", "32"),
                            ("Width", "32"),
                            ("Wall Thickness", "Double Walled"),
                            ("Height", "25"),
                            ("Material", "Corrugated"),
                            ("Grade", "32 ECT"),
                            ("Color", "Kraft"),
                            ("Reusable", "Yes")
                        )
                    )
                    .ToArray()
            ),
            cover: false,
            contents: false
        );
        var area = new RectangleF(4f, 4f, 271.4f, 207.9f);
        var pageSize = new SizeF(279.4f, 215.9f);

        var plan = Plan(book, area, pageSize);

        plan.Count.Should().Be(1);
        var pageText = PageText(plan.Pages[0].Reference!);
        pageText.Should().Contain("TEST-DENSE-001").And.Contain("TEST-DENSE-002").And.Contain("TEST-DENSE-003");
        pageText.Should().NotContain("(continued)");
        AssertInsideSafeArea(plan, area, pageSize);
    }

    [Fact]
    public void BuildPlan_ShouldFitThreeDenseCardsOnOnePortraitPage_WhenEachCardHasTenRows()
    {
        var book = Book(
            (Model_PrintReferenceSection[])[
                Section(
                    "Dense",
                    Enumerable
                        .Range(1, 3)
                        .Select(index =>
                            Card(
                                $"TEST-DENSE-{index:000}",
                                "D-04",
                                "Boxes",
                                Png(300, 220),
                                true,
                                ("Length", "32"),
                                ("Width", "32"),
                                ("Wall Thickness", "Double Walled"),
                                ("Height", "25"),
                                ("Material", "Corrugated"),
                                ("Grade", "32 ECT"),
                                ("Color", "Kraft"),
                                ("Reusable", "Yes")
                            )
                        )
                        .ToArray()
                ),
            ],
            cover: false,
            contents: false
        );

        var plan = Plan(book);

        plan.Count.Should().Be(1);
        var pageText = PageText(plan.Pages[0].Reference!);
        pageText.Should().Contain("TEST-DENSE-001").And.Contain("TEST-DENSE-002").And.Contain("TEST-DENSE-003");
        pageText.Should().NotContain("(continued)");
        AssertInsideSafeArea(plan, s_letter, s_letterSize);
    }

    [Fact]
    public void BuildPlan_ShouldPackThreeCardsPerPage_WhenFourFallbackCardsDoNotFitLandscapePage()
    {
        var book = Book(
            (Model_PrintReferenceSection[])[
                Section(
                    "Corrugated Boxes",
                    Enumerable
                        .Range(1, 7)
                        .Select(index =>
                            Card(
                                $"TEST-BOX-{index:000}",
                                "D-04",
                                "Boxes",
                                null,
                                false,
                                ("Length", "32"),
                                ("Width", "32"),
                                ("Wall Thickness", "Double Walled"),
                                ("Height", "25")
                            )
                        )
                        .ToArray()
                ),
            ],
            cover: false,
            contents: false,
            fallback: Png(200, 200)
        );
        var area = new RectangleF(4f, 4f, 271.4f, 207.9f);
        var pageSize = new SizeF(279.4f, 215.9f);

        var plan = Plan(book, area, pageSize);

        plan.Count.Should().Be(3);
        var firstPage = PageText(plan.Pages[0].Reference!);
        var secondPage = PageText(plan.Pages[1].Reference!);
        var thirdPage = PageText(plan.Pages[2].Reference!);
        firstPage.Should().Contain("TEST-BOX-001").And.Contain("TEST-BOX-002").And.Contain("TEST-BOX-003");
        secondPage.Should().Contain("TEST-BOX-004").And.Contain("TEST-BOX-005").And.Contain("TEST-BOX-006");
        thirdPage.Should().Contain("TEST-BOX-007");
        thirdPage.Should().NotContain("TEST-BOX-001");
        AssertInsideSafeArea(plan, area, pageSize);
    }

    [Fact]
    public void BuildPlan_ShouldFillFullPagesWithFourCards_WhenTypeHasSevenParts()
    {
        var book = Book(
            Section(
                "Corrugated Boxes",
                Enumerable
                    .Range(1, 7)
                    .Select(index => Card($"TEST-BOX-{index:000}", photo: Png(300, 220)))
                    .ToArray()
            ),
            cover: false,
            contents: false
        );

        var plan = Plan(book);

        plan.Count.Should().Be(2);
        var firstPage = plan.Pages[0].Reference!;
        var secondPage = plan.Pages[1].Reference!;
        PageText(firstPage)
            .Should()
            .Contain("TEST-BOX-001")
            .And.Contain("TEST-BOX-002")
            .And.Contain("TEST-BOX-003")
            .And.Contain("TEST-BOX-004");
        PageText(firstPage).Should().NotContain("TEST-BOX-005");
        PageText(secondPage)
            .Should()
            .Contain("TEST-BOX-005")
            .And.Contain("TEST-BOX-006")
            .And.Contain("TEST-BOX-007");
        AssertCardsFillBody(firstPage, 4);
        AssertCardsFillBody(secondPage, 3);
        AssertInsideSafeArea(plan, s_letter, s_letterSize);
    }

    [Fact]
    public void BuildPlan_ShouldEvenlyFillBodyHeightWithFourCards_WhenFourPartsFit()
    {
        var book = Book(
            Section(
                "Corrugated Boxes",
                Enumerable
                    .Range(1, 4)
                    .Select(index => Card($"TEST-BOX-{index:000}", photo: Png(300, 220)))
                    .ToArray()
            ),
            cover: false,
            contents: false
        );

        var plan = Plan(book);

        plan.Count.Should().Be(1);
        var page = plan.Pages[0].Reference!;
        PageText(page)
            .Should()
            .Contain("TEST-BOX-001")
            .And.Contain("TEST-BOX-002")
            .And.Contain("TEST-BOX-003")
            .And.Contain("TEST-BOX-004");
        AssertCardsFillBody(page, 4);
        AssertInsideSafeArea(plan, s_letter, s_letterSize);
    }

    [Fact]
    public void BuildPlan_ShouldCenterSectionNumberInBadge_WhenSectionPageIsPlanned()
    {
        var book = Book(
            Section("Pallets", Card("TEST-PLT-001")),
            cover: false,
            contents: false
        );

        var plan = Plan(book);
        var elements = plan.Pages[0].Reference!.Elements;
        var badge = elements.Single(element =>
            element.Kind == Enum_PrintReferenceElementKind.Rectangle
            && element.FillHex == Helper_ReferenceBookStyle.Accent
            && Math.Abs(element.Bounds.Width - element.Bounds.Height) < 0.01f
        );
        var number = elements.Single(element =>
            element.Kind == Enum_PrintReferenceElementKind.Text
            && element.Lines?.SequenceEqual((string[])["01"]) == true
            && element.Align == Enum_PrintReferenceTextAlign.Center
        );

        var badgeCenterY = badge.Bounds.Top + (badge.Bounds.Height / 2f);
        var numberCenterY = number.Bounds.Top + (number.Bounds.Height / 2f);
        numberCenterY.Should().BeApproximately(badgeCenterY, 0.05f);
    }

    [Fact]
    public void BuildPlan_ShouldRepeatPartIdentityAndFieldLabel_WhenCardExceedsPage()
    {
        var veryLongValue = new string('X', 4_000);
        var card = new Model_PrintReferenceCard(
            "TEST-OVERSIZE",
            "TEST-LOC",
            "Pieces",
            (Model_PrintReferenceField[])[new("Handling notes", veryLongValue)],
            Photo: null,
            PhotoAttached: false
        );
        var book = Book(Section("Oversize", card), cover: false, contents: false);

        var plan = Plan(book);

        plan.Count.Should().BeGreaterThan(1);
        plan.Pages.Should().OnlyContain(page => page.Reference!.Kind == Enum_PrintReferencePageKind.Section);
        PageText(plan.Pages[0].Reference!).Should().Contain("TEST-OVERSIZE").And.Contain("PART DIRECTORY");
        for (var index = 1; index < plan.Count; index++)
        {
            var text = PageText(plan.Pages[index].Reference!);
            text.Should().Contain("CONTINUED");
            text.Should().Contain("TEST-OVERSIZE (continued)");
            text.Should().Contain("Handling notes");
        }

        var valueCharacters = plan.Pages
            .SelectMany(page => page.Reference!.Elements)
            .Where(element => element.Lines is not null)
            .SelectMany(element => element.Lines!)
            .Where(line => line.Length > 0 && line.All(character => character == 'X'))
            .Sum(line => line.Length);
        valueCharacters.Should().Be(veryLongValue.Length, "no field characters are dropped across pages");
        AssertInsideSafeArea(plan, s_letter, s_letterSize);
    }

    [Fact]
    public void BuildPlan_ShouldPreserveFullText_WhenIdentifierAndValuesAreLong()
    {
        var longId = "TEST-" + new string('A', 110) + "-END";
        var unicodeValue = "00123  αβγ  --  trailing text";
        var card = new Model_PrintReferenceCard(
            longId,
            "RECV-A12 / Overflow storage",
            "Pieces",
            (Model_PrintReferenceField[])[
                new("Duplicate", "first"),
                new("Duplicate", "second"),
                new("Customer reference", unicodeValue),
                new("Blank field", null),
            ],
            Photo: null,
            PhotoAttached: false
        );
        var book = Book(Section("Long text", card), cover: false, contents: false);

        var plan = Plan(book);

        var allTextElements = plan.Pages
            .SelectMany(page => page.Reference!.Elements)
            .Where(element => element.Lines is not null)
            .ToList();
        var idElement = allTextElements.Single(element =>
            string.Concat(element.Lines!).Contains(longId, StringComparison.Ordinal)
        );
        idElement.Lines.Should().NotContain(line => line.Contains('…') || line.EndsWith("...", StringComparison.Ordinal));
        string.Concat(idElement.Lines!).Should().Be(longId);

        var allLines = allTextElements.SelectMany(element => element.Lines!).ToList();
        allLines.Should().Contain(unicodeValue);
        allLines.Should().Contain("Not specified");
        allLines.Count(line => line == "Duplicate").Should().Be(2, "duplicate labels are printed in service order");
    }

    [Fact]
    public void BuildPlan_ShouldFitInsideSafeArea_WhenGeometryIsNarrow()
    {
        var book = Book(
            Section(
                "Narrow",
                Card(
                    "TEST-NARROW-001",
                    "TEST-LOC",
                    "Pieces",
                    Png(300, 220),
                    true,
                    ("Material", "Closed-cell foam"),
                    ("Handling notes", "Keep flat and separate from smaller inserts to prevent misidentification.")
                ),
                Card("TEST-NARROW-002", photo: Png(120, 600))
            ),
            cover: true,
            contents: true
        );
        var area = new RectangleF(8f, 8f, 120f, 220f);
        var pageSize = new SizeF(160f, 240f);

        var plan = Plan(book, area, pageSize);

        plan.Count.Should().BeGreaterThan(0);
        AssertInsideSafeArea(plan, area, pageSize);
    }

    [Fact]
    public void BuildPlan_ShouldFitInsideSafeArea_WhenGeometryIsLandscape()
    {
        var book = Book(Section("Landscape", Card("TEST-LAND-001", photo: Png(600, 120))), cover: true, contents: true);
        var area = new RectangleF(4f, 4f, 271.4f, 207.9f);
        var pageSize = new SizeF(279.4f, 215.9f);

        var plan = Plan(book, area, pageSize);

        plan.Count.Should().BeGreaterThan(0);
        AssertInsideSafeArea(plan, area, pageSize);
    }

    [Theory]
    [InlineData("Non-Inventoried Reference Book", 279.4f, 215.9f, 4f, 4f, 271.4f, 207.9f)]
    [InlineData("Corrugated Boxes, Pallets, Totes and Foam Inserts Non-Inventoried Shop Floor Reference Book", 215.9f, 279.4f, 0f, 0f, 215.9f, 279.4f)]
    public void BuildPlan_ShouldFitTheCoverOnOnePage_WhenTitleIsLongOrGeometryIsLandscape(
        string title,
        float pageWidth,
        float pageHeight,
        float areaLeft,
        float areaTop,
        float areaWidth,
        float areaHeight
    )
    {
        var book = Book(Section("Pallets", Card("TEST-PLT-001")), cover: true, contents: true) with
        {
            Title = title,
        };
        var area = new RectangleF(areaLeft, areaTop, areaWidth, areaHeight);
        var pageSize = new SizeF(pageWidth, pageHeight);

        var plan = Plan(book, area, pageSize);

        plan.Pages[0].Reference!.Kind.Should().Be(Enum_PrintReferencePageKind.Cover);
        var coverText = string.Join(
            " ",
            PageText(plan.Pages[0].Reference!)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );
        coverText.Should().Contain(title);
        AssertInsideSafeArea(plan, area, pageSize);
    }

    [Fact]
    public void BuildPlan_ShouldFitTheCover_WhenOperatorNameIsLong()
    {
        var book = Book(Section("Pallets", Card("TEST-PLT-001")), cover: true, contents: true) with
        {
            GeneratedBy = "TEST-" + new string('W', 120),
        };

        var plan = Plan(book);

        plan.Pages[0].Reference!.Kind.Should().Be(Enum_PrintReferencePageKind.Cover);
        PageText(plan.Pages[0].Reference!).Replace("\n", string.Empty).Should().Contain(new string('W', 120));
        AssertInsideSafeArea(plan, s_letter, s_letterSize);
    }

    [Fact]
    public void BuildPlan_ShouldRejectUnusableGeometry_WhenAreaIsTooSmall()
    {
        var book = Book(Section("Small", Card("TEST-SMALL-001")), cover: true, contents: true);

        var act = () => Plan(book, new RectangleF(0f, 0f, 40f, 40f), new SizeF(40f, 40f));

        act.Should().Throw<InvalidOperationException>().WithMessage("*too small*");
        Plan(book, new RectangleF(0f, 0f, 0f, 0f), new SizeF(0f, 0f)).Count.Should().Be(0);
    }

    [Fact]
    public void BuildPlan_ShouldUseFallbackAndPlaceholder_WhenPhotosAreMissingCorruptOrUnsupported()
    {
        var fallback = Png(200, 200);
        var validPhoto = Png(600, 120);
        var book = new Model_PrintReferenceBook(
            "Images",
            "December 28, 2026",
            "TEST-Operator",
            false,
            false,
            Logo: null,
            FallbackPhoto: fallback,
            (Model_PrintReferenceSection[])[
                new(
                    "Images",
                    (Model_PrintReferenceCard[])[
                        new("TEST-IMG-VALID", "LOC", "Pieces", [], validPhoto, true),
                        new("TEST-IMG-CORRUPT", "LOC", "Pieces", [], new byte[] { 9, 8, 7, 6 }, true),
                        new("TEST-IMG-MISSING", "LOC", "Pieces", [], null, false),
                    ]
                ),
            ]
        );

        var plan = Plan(book);
        var allText = string.Join("\n", plan.Pages.Select(page => PageText(page.Reference!)));
        var images = plan.Pages
            .SelectMany(page => page.Reference!.Elements)
            .Where(element => element.Kind == Enum_PrintReferenceElementKind.Image)
            .ToList();

        images.Should().Contain(element => element.Image!.SequenceEqual(validPhoto));
        images.Count(element => element.Image!.SequenceEqual(fallback)).Should().Be(2);
        allText.Should().Contain("No image available");
        allText.Should().Contain("No image attached");

        var unsupportedFallbackBook = book with { FallbackPhoto = new byte[] { 4, 3, 2, 1 } };
        var unsupportedPlan = Plan(unsupportedFallbackBook);
        var unsupportedImages = unsupportedPlan.Pages
            .SelectMany(page => page.Reference!.Elements)
            .Where(element => element.Kind == Enum_PrintReferenceElementKind.Image)
            .ToList();
        unsupportedImages.Should().ContainSingle("only the valid photo is drawable");
        unsupportedImages[0].Image.Should().Equal(validPhoto);
        string.Join("\n", unsupportedPlan.Pages.Select(page => PageText(page.Reference!)))
            .Should()
            .Contain("No image attached");
    }

    [Fact]
    public void Draw_ShouldRenderEveryReferencePageWithoutThrowing_WhenPhotosAreExtreme()
    {
        var book = Book(
            Section(
                "Extreme",
                Card("TEST-TALL", photo: Png(80, 800)),
                Card("TEST-WIDE", photo: Png(800, 60)),
                Card("TEST-CORRUPT", photo: new byte[] { 1, 2, 3 })
            ),
            cover: true,
            contents: true
        );

        var plan = Plan(book);

        foreach (var page in plan.Pages)
        {
            var act = () => Helper_ReferenceBookPageRenderer.RenderPageToPng(
                page.Reference!,
                215.9f,
                279.4f,
                96
            );
            act.Should().NotThrow();
        }
    }

    [Fact]
    public void Check_ShouldValidateReferenceContent_WhenBookIsChecked()
    {
        var valid = Document(Book(Section("Pallets", Card("TEST-PLT-001"))));
        PrintValidationRules.Check("normal-print-paper", valid, 1).Should().BeNull();

        var emptyBook = Book(Section("Pallets"), cover: true, contents: true);
        PrintValidationRules.Check("normal-print-paper", Document(emptyBook), 1)
            .Should()
            .Contain("no selected parts");

        var emptySectionsBook = Book(
            (Model_PrintReferenceSection[])[],
            cover: true,
            contents: true
        );
        PrintValidationRules.Check("normal-print-paper", Document(emptySectionsBook), 1)
            .Should()
            .Contain("no selected dunnage types");

        var mixed = new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Mixed",
            "normal-print-paper",
            Blocks: (Model_PrintBlock[])[
                new(Enum_PrintBlockKind.ReferenceBook, ReferenceBook: valid.Blocks![0].ReferenceBook),
                new(Enum_PrintBlockKind.Text, Text: "Other content"),
            ]
        );
        PrintValidationRules.Check("normal-print-paper", mixed, 1)
            .Should()
            .Contain("only content");
    }

    private static Model_PrintTablePlan BuildSampleBook(bool cover = true, bool contents = true) =>
        Plan(SampleBook(cover, contents));

    private static Model_PrintReferenceBook SampleBook(bool cover = true, bool contents = true)
    {
        var photo = Png(300, 220);
        var fallback = Png(200, 200);

        var book = Book(
            (Model_PrintReferenceSection[])[
                Section(
                    "Foam inserts",
                    Card("TEST-FM-001", "RECV-A01", "Pieces", photo, true, ("Material", "Closed-cell foam"), ("Length", "24 in"), ("Width", "16 in"), ("Thickness", "2 in")),
                    Card("TEST-FM-002", "RECV-A04", "Pieces", photo, true, ("Material", "Polyethylene foam"), ("Length", "18 in"), ("Width", "12 in"), ("Thickness", "1.5 in")),
                    Card(
                        "TEST-FM-003-LONG-IDENTIFIER",
                        "RECV-A12 / Overflow storage",
                        "Pieces",
                        new byte[] { 1, 2, 3 },
                        true,
                        ("Material", "High-density polyethylene"),
                        ("Length", "36 in"),
                        ("Width", "24 in"),
                        ("Thickness", "3 in"),
                        ("Color", "Black"),
                        ("Supplier reference", "FM-INSERT-36X24-HD"),
                        ("Application / handling notes", "Keep the molded cavities facing upward when staged. Store flat and separate from smaller inserts to prevent misidentification."),
                        ("Customer reference", null)
                    )
                ),
                Section(
                    "Pallets",
                    Card("TEST-PLT-001", "DOCK-B02", "Pieces", photo, true, ("Material", "Wood"), ("Length", "48 in"), ("Width", "40 in"), ("Style", "Four-way entry")),
                    Card("TEST-PLT-002", "DOCK-B05", "Pieces", photo, true, ("Material", "Plastic"), ("Length", "48 in"), ("Width", "45 in"), ("Style", "Nestable"))
                ),
                Section(
                    "Totes",
                    Card("TEST-TOTE-001", "RECV-C03", "Pieces", photo, true, ("Material", "Plastic"), ("Color", "Gray"), ("Size", "24 x 16 x 12 in"), ("Lid", "Attached")),
                    Card("TEST-TOTE-002", "RECV-C06", "Pieces", photo, true, ("Material", "Plastic"), ("Color", "Blue"), ("Size", "16 x 12 x 8 in"), ("Lid", "Removable"))
                ),
            ],
            cover,
            contents,
            fallback: fallback
        );

        return book with { Title = "Non-Inventoried Reference Book" };
    }

    private static Model_PrintReferenceBook Book(
        params Model_PrintReferenceSection[] sections
    ) => Book(sections, cover: true, contents: true);

    private static Model_PrintReferenceBook Book(
        Model_PrintReferenceSection section,
        bool cover,
        bool contents
    ) => Book((Model_PrintReferenceSection[])[section], cover, contents);

    private static Model_PrintReferenceBook Book(
        Model_PrintReferenceSection[] sections,
        bool cover,
        bool contents,
        byte[]? fallback = null
    ) =>
        new(
            "TEST Reference Book",
            "December 28, 2026",
            "TEST-Operator",
            cover,
            contents,
            Logo: null,
            FallbackPhoto: fallback,
            sections
        );

    private static Model_PrintReferenceSection Section(
        string typeName,
        params Model_PrintReferenceCard[] cards
    ) => new(typeName, cards);

    private static Model_PrintReferenceCard Card(
        string partId,
        string homeLocation = "TEST-LOC",
        string quantityType = "Pieces",
        byte[]? photo = null,
        bool photoAttached = false,
        params (string Label, string? Value)[] fields
    ) =>
        new(
            partId,
            homeLocation,
            quantityType,
            fields.Select(field => new Model_PrintReferenceField(field.Label, field.Value)).ToList(),
            photo,
            photoAttached
        );

    private static Model_PrintDocument Document(Model_PrintReferenceBook book) =>
        new(
            Enum_PrintDocumentKind.Table,
            book.Title,
            "normal-print-paper",
            Blocks: (Model_PrintBlock[])[new Model_PrintBlock(Enum_PrintBlockKind.ReferenceBook, ReferenceBook: book)]
        );

    private static Model_PrintTablePlan Plan(
        Model_PrintReferenceBook book,
        RectangleF? area = null,
        SizeF? pageSize = null
    ) =>
        Helper_SharedPrintTablePageRenderer.BuildPlan(
            Document(book),
            new Model_PrintOptions(),
            area ?? s_letter,
            pageSize ?? s_letterSize
        );

    private static string PageText(Model_PrintReferencePage page) =>
        string.Join(
            "\n",
            page.Elements.Where(element => element.Lines is not null).SelectMany(element => element.Lines!)
        );

    private static void AssertCardsFillBody(Model_PrintReferencePage page, int expectedCardCount)
    {
        var cardFrames = page
            .Elements.Where(element =>
                element.Kind == Enum_PrintReferenceElementKind.Rectangle
                && element.FillHex is null
                && element.StrokeHex == Helper_ReferenceBookStyle.Rule
                && Math.Abs(element.StrokeWidthMm - Helper_ReferenceBookStyle.CardBorderMm) < 0.001f
            )
            .OrderBy(element => element.Bounds.Top)
            .ToList();

        cardFrames.Should().HaveCount(expectedCardCount);

        var firstHeight = cardFrames[0].Bounds.Height;
        cardFrames
            .Select(frame => frame.Bounds.Height)
            .Should()
            .OnlyContain(height => Math.Abs(height - firstHeight) < 0.05f);

        for (var index = 1; index < cardFrames.Count; index++)
        {
            (cardFrames[index].Bounds.Top - cardFrames[index - 1].Bounds.Bottom)
                .Should()
                .BeApproximately(Helper_ReferenceBookStyle.CardGapMm, 0.05f);
        }

        var footerRuleY = page
            .Elements.Where(element =>
                element.Kind == Enum_PrintReferenceElementKind.Line
                && element.StrokeHex == Helper_ReferenceBookStyle.Accent
            )
            .Max(element => element.Bounds.Top);

        var bottomGap = footerRuleY - cardFrames[^1].Bounds.Bottom;
        bottomGap.Should().BeInRange(0f, 8f, "the cards should reach the body bottom, leaving only footer spacing");
    }

    private static void AssertInsideSafeArea(
        Model_PrintTablePlan plan,
        RectangleF area,
        SizeF pageSize
    )
    {
        var left = Math.Max(area.Left, 14.8f);
        var top = Math.Max(area.Top, 12f);
        var right = Math.Min(area.Right, pageSize.Width - 14.8f);
        var bottom = Math.Min(area.Bottom, pageSize.Height - 9.5f);

        foreach (var page in plan.Pages)
        {
            foreach (var element in page.Reference!.Elements)
            {
                element.Bounds.Left.Should().BeGreaterThanOrEqualTo(left - 0.05f);
                element.Bounds.Top.Should().BeGreaterThanOrEqualTo(top - 0.05f);
                element.Bounds.Right.Should().BeLessThanOrEqualTo(right + 0.05f);
                element.Bounds.Bottom.Should().BeLessThanOrEqualTo(bottom + 0.05f);
            }
        }
    }

    private static byte[] Png(int width, int height)
    {
        using var bitmap = new Bitmap(width, height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.SteelBlue);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}
