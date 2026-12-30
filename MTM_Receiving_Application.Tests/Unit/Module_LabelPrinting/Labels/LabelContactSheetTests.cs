using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Dunnage;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.DunnageMini;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.ReceivingMini;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Volvo;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels.Fixtures;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// Renders all six labels into one image, each titled with its name and sheet size, so the owner can check
/// every layout against the designer's renderings in a single look instead of six separate files.
/// </summary>
/// <remarks>
/// The sheet is written beside the test output rather than into the source tree, so running the suite never
/// dirties the working copy. The checked-in copy the owner reads lives in the label printing documentation.
/// </remarks>
public sealed class LabelContactSheetTests
{
    private const float s_dotsPerInch = 60f;

    private const int s_cellWidth = 560;

    private const int s_cellImageHeight = 420;

    private const int s_titleHeight = 34;

    private const int s_margin = 16;

    [Fact]
    public void ContactSheet_ShouldRenderAllSixLabelsSideBySide_WhenEveryLayoutExists()
    {
        var layouts = new List<(string Name, Model_LabelLayout Layout)>
        {
            (
                "Receiving",
                Label_ReceivingTemplate.Create(ReceivingSample.Tag(), ReceivingSample.MissingLogoPath)
            ),
            (
                "Receiving mini",
                Label_ReceivingMiniTemplate.Create(ReceivingSample.Tag(), ReceivingSample.MissingLogoPath)
            ),
            (
                "Master",
                Label_MasterTemplate.Create(MasterTag(), ReceivingSample.MissingLogoPath)
            ),
            ("Dunnage", Label_DunnageTemplate.Create(DunnageTag(), ReceivingSample.MissingLogoPath)),
            (
                "Dunnage mini",
                Label_DunnageMiniTemplate.Create(DunnageTag(), ReceivingSample.MissingLogoPath)
            ),
            ("Volvo", Label_VolvoTemplate.Create(VolvoTag(), ReceivingSample.MissingLogoPath)),
        };

        var path = Path.Combine(
            AppContext.BaseDirectory,
            "label-contact-sheet",
            "LabelContactSheet.png"
        );

        using var sheet = Compose(layouts);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        sheet.Save(path, ImageFormat.Png);

        File.Exists(path).Should().BeTrue(path);
        layouts.Should().HaveCount(6);
    }

    /// <summary>
    /// The sheet size each label prints on, read from the layout itself rather than written here, so the
    /// contact sheet cannot state a size its label does not print.
    /// </summary>
    private static string TitleOf(string name, Model_LabelLayout layout) =>
        string.Format(
            CultureInfo.InvariantCulture,
            "{0} — {1:0.#} x {2:0.#} mm ({3:0.#} x {4:0.#} in)",
            name,
            layout.Page.WidthMillimeters,
            layout.Page.HeightMillimeters,
            layout.Page.WidthMillimeters / 25.4,
            layout.Page.HeightMillimeters / 25.4
        );

    /// <summary>
    /// Two columns of three cells, each holding its title and its label scaled to the same width, so the six
    /// can be compared at one scale.
    /// </summary>
    private static Bitmap Compose(IReadOnlyList<(string Name, Model_LabelLayout Layout)> layouts)
    {
        const int columns = 2;
        var rows = (layouts.Count + columns - 1) / columns;
        var width = (s_margin * (columns + 1)) + (s_cellWidth * columns);
        var height = (s_margin * (rows + 1)) + ((s_titleHeight + s_cellImageHeight) * rows);

        var sheet = new Bitmap(width, height);
        sheet.SetResolution(96f, 96f);

        using var graphics = Graphics.FromImage(sheet);
        graphics.Clear(Color.White);
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

        using var titleFont = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var titleBrush = new SolidBrush(Color.Black);
        using var framePen = new Pen(Color.FromArgb(180, 180, 180), 1f);

        for (var index = 0; index < layouts.Count; index++)
        {
            var column = index % columns;
            var row = index / columns;
            var cellLeft = s_margin + (column * (s_cellWidth + s_margin));
            var cellTop = s_margin + (row * (s_titleHeight + s_cellImageHeight + s_margin));

            graphics.DrawString(
                TitleOf(layouts[index].Name, layouts[index].Layout),
                titleFont,
                titleBrush,
                cellLeft,
                cellTop
            );

            using var label = Helper_LabelPageRenderer.Render(layouts[index].Layout, s_dotsPerInch);
            var scale = Math.Min(
                (double)s_cellWidth / label.Width,
                (double)s_cellImageHeight / label.Height
            );
            var targetWidth = (int)Math.Round(label.Width * scale);
            var targetHeight = (int)Math.Round(label.Height * scale);

            graphics.DrawImage(
                label,
                new Rectangle(
                    cellLeft,
                    cellTop + s_titleHeight,
                    targetWidth,
                    targetHeight
                )
            );
            graphics.DrawRectangle(
                framePen,
                cellLeft,
                cellTop + s_titleHeight,
                targetWidth,
                targetHeight
            );
        }

        return sheet;
    }

    private static Model_MasterLabelContent MasterTag() =>
        new()
        {
            Lines =
            (Model_MasterLabelLine[])[
                new()
                {
                    PartId = "TEST-961614",
                    PoNumber = "TEST-066868",
                    PieceQuantity = 1249.2m,
                },
            ],
            WorkDate = new DateOnly(2026, 12, 8),
            OperatorEmployeeNumber = 6229,
            VendorName = "TEST-Facil North America Inc",
        };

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

    private static Model_VolvoLabelContent VolvoTag() =>
        new()
        {
            PartNumber = "TEST-23-12729-008",
            Quantity = 1250,
            SkidNumber = 1,
            TotalSkids = 2,
            PartDescription = "TEST-Coil, 18Ga X 18.600 X 60.000",
            EmployeeNumber = 6229,
            CreatedAt = new DateTime(2026, 12, 8, 8, 15, 0),
        };
}
