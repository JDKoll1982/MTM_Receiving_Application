using System;
using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Dunnage;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.DunnageMini;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Volvo;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels.Fixtures;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The stored reference band for each of the four remaining labels, cropped out of the designer's own
/// rendering rather than out of ours, and compared as ink geometry so the two images' resolutions never
/// enter the answer (FR-074).
/// </summary>
/// <remarks>
/// <para>
/// Why a band and not a whole page. Each label already pins its frames, its colours, its bar codes and its
/// absences in its own fixture. What a stored picture adds is the one thing those cannot state: that the
/// designer's own rendering puts the same line in the same place at the same size. The band chosen is the
/// line whose text is a fixed literal, so the two renderings print the same kind of line and comparing ink
/// cannot certify a guessed value — which is why no whole-page reference was taken for these four. Their
/// data-bearing regions print the designer's sample values, and a picture comparison across them would
/// either prove nothing or enshrine our own guess.
/// </para>
/// <para>
/// The tolerances are measured, not guessed. The designer's raster and our rendering set the same words in
/// different faces, so the ink's height and its vertical position differ by a few pixels: across these four
/// bands the height moved by at most 0.13 of the frame and the middle by at most 0.07. A wrong cap-height
/// constant, a band drawn at another height, or a line moved to another part of its frame would move these
/// numbers by a third or more, which is what these assertions are for.
/// </para>
/// </remarks>
public sealed class LabelReferenceBandTests
{
    private const double HeightTolerance = 0.13;

    private const double MiddleTolerance = 0.10;

    private const double CentreTolerance = 0.05;

    /// <summary>
    /// The decoded frame of the band each reference was cropped at, in millimetres from the sheet's corner.
    /// These are the label file's own numbers, written here rather than read from the template: a crop that
    /// followed the template would move with it and prove nothing (FR-074).
    /// </summary>
    private static readonly RectangleF s_masterTitleBand = new(50.01f, 8.53f, 177.67f, 33.55f);

    private static readonly RectangleF s_dunnageHeaderBand = new(50.8f, 11.76f, 177.67f, 13.56f);

    private static readonly RectangleF s_dunnageMiniContentsCaption = new(0f, 23.37f, 152.4f, 7.11f);

    private static readonly RectangleF s_volvoCaptionBand = new(50.01f, 25.4f, 177.67f, 13.56f);

    [Fact]
    public void MasterTitleBand_ShouldSitWhereTheDesignersRenderingPutsIt_WhenTheSampleIsRendered()
    {
        AssertBandMatches(
            MasterLayout(),
            s_masterTitleBand,
            "LabelMaster.TitleBand.Reference.png"
        );
    }

    [Fact]
    public void DunnageHeaderBand_ShouldSitWhereTheDesignersRenderingPutsIt_WhenTheSampleIsRendered()
    {
        AssertBandMatches(
            Label_DunnageTemplate.Create(DunnageTag(), ReceivingSample.MissingLogoPath),
            s_dunnageHeaderBand,
            "LabelDunnage.HeaderBand.Reference.png"
        );
    }

    [Fact]
    public void DunnageMiniContentsCaption_ShouldSitWhereTheDesignersRenderingPutsIt_WhenTheSampleIsRendered()
    {
        // The designer's rendering prints a different dunnage type's caption than this sample, so only
        // the ink's size and placement are compared, never the words.
        AssertBandMatches(
            Label_DunnageMiniTemplate.Create(DunnageTag(), ReceivingSample.MissingLogoPath),
            s_dunnageMiniContentsCaption,
            "LabelDunnageMini.ContentsCaption.Reference.png"
        );
    }

    [Fact]
    public void VolvoCaptionBand_ShouldSitWhereTheDesignersRenderingPutsIt_WhenTheSampleIsRendered()
    {
        AssertBandMatches(
            VolvoLayout(),
            s_volvoCaptionBand,
            "LabelVolvo.CaptionBand.Reference.png"
        );
    }

    /// <summary>
    /// Compares the band's ink against the designer's crop at the same decoded rectangle: how tall the line
    /// is, where its middle sits down the frame, and where its centre sits across it.
    /// </summary>
    private static void AssertBandMatches(
        Model_LabelLayout layout,
        RectangleF region,
        string referenceFileName
    )
    {
        var reference = LabelReferenceBand.InkProfile(
            LabelReferenceBand.Reference(referenceFileName)
        );

        using var crop = LabelReferenceBand.CropRenderedAt(layout, region);
        var rendered = LabelReferenceBand.InkProfile(crop);

        (rendered.Bottom - rendered.Top)
            .Should()
            .BeApproximately(reference.Bottom - reference.Top, HeightTolerance, "the line is the size the design sets it");

        ((rendered.Top + rendered.Bottom) / 2)
            .Should()
            .BeApproximately(((reference.Top + reference.Bottom) / 2), MiddleTolerance, "the line sits at the height the design puts it");

        rendered
            .Centre.Should()
            .BeApproximately(reference.Centre, CentreTolerance, "the line is centred in its frame");
    }

    private static Model_LabelLayout MasterLayout() =>
        Label_MasterTemplate.Create(
            new Model_MasterLabelContent
            {
                Lines =
                (Model_MasterLabelLine[])[
                    new()
                    {
                        PartId = "TEST-961614",
                        PoNumber = "TEST-066868",
                        PieceQuantity = 1250m,
                    },
                ],
                WorkDate = new DateOnly(2026, 12, 8),
                OperatorEmployeeNumber = 6229,
                VendorName = "TEST-Facil North America Inc",
            },
            ReceivingSample.MissingLogoPath
        );

    private static Model_LabelLayout VolvoLayout() =>
        Label_VolvoTemplate.Create(
            new Model_VolvoLabelContent
            {
                PartNumber = "TEST-23-12729-008",
                Quantity = 1250,
                SkidNumber = 1,
                TotalSkids = 2,
                PartDescription = "TEST-Coil, 18Ga X 18.600 X 60.000",
                EmployeeNumber = 6229,
                CreatedAt = new DateTime(2026, 12, 8, 8, 15, 0),
            },
            ReceivingSample.MissingLogoPath
        );

    private static Model_DunnageLabelContent DunnageTag() =>
        new()
        {
            PartId = "TEST-961614",
            DunnageTypeName = "Tote",
            Quantity = 12,
            QuantityTypeName = "Crates",
            PoNumber = "TEST-066868",
            CreatedAt = new DateTime(2026, 12, 8, 8, 15, 0),
            EmployeeNumber = 6229,
            Location = "TEST-RECV DESK",
            LabelSequence = 1,
            LabelTotal = 1,
            PartInventoryStatus = "Not Inventoried",
            Udcs =
            (Model_DunnageUdc[])[
                new Model_DunnageUdc(1, "TEST-Quantity Type", "Crates"),
                new Model_DunnageUdc(2, "TEST-Size", "48 x 40"),
                new Model_DunnageUdc(3, "TEST-Weight", "650"),
                new Model_DunnageUdc(4, "TEST-Wall", "Double Walled"),
            ],
        };
}
