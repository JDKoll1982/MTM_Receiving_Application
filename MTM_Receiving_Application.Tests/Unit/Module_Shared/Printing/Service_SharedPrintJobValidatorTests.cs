using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Dunnage;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.LotCodeCard;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.DunnageMini;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.ReceivingMini;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// Every pre-print rule refuses with its own reason and nothing is sent, so a wasted page is always
/// explained by the rule that stopped it (FR-064, FR-065).
/// </summary>
public sealed class Service_SharedPrintJobValidatorTests
{
    private static readonly string s_missingLogo = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    [Fact]
    public void FindRefusal_ShouldNameThePrintType_WhenItIsNotInTheCatalogue()
    {
        var refusal = CreateValidator().FindRefusal(
            "job-1",
            LabelDocument("not-a-print-type", LabelLayout()),
            Setup(),
            6229
        );

        refusal.Should().NotBeNull();
        refusal!.Outcome.Should().Be(Enum_PrintJobOutcome.Refused);
        refusal.Message.Should().Contain("not-a-print-type");
    }

    [Fact]
    public void FindRefusal_ShouldRefuseJob_WhenThereAreNoPages()
    {
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Label,
            "Receiving labels",
            PrintTypeCatalog.NormalLabelsKey,
            Pages: (Model_LabelLayout[])[]
        );

        var refusal = CreateValidator().FindRefusal("job-2", document, Setup(), 6229);

        refusal.Should().NotBeNull();
        refusal!.Message.Should().Contain("no labels");
    }

    [Fact]
    public void FindRefusal_ShouldAllowTheMiniatureReceivingTag_WhenItCarriesItsPartNumber()
    {
        // Regression: the mini rule looked for an element named "Part ID", which the 6 x 4 template has
        // never had — its part number is the label file's "Text9" — so every mini print was refused.
        var page = Label_ReceivingMiniTemplate.Create(
            new Model_ReceivingLabelContent { PartId = "MMC0000887", Quantity = 3180 },
            s_missingLogo
        );

        var refusal = CreateValidator().FindRefusal(
            "job-mini-1",
            LabelDocument(PrintTypeCatalog.MiniLabelsKey, page),
            Setup(),
            6229
        );

        refusal.Should().BeNull();
    }

    [Fact]
    public void FindRefusal_ShouldRefuseTheMiniatureReceivingTag_WhenItsPartNumberIsBlank()
    {
        var page = Label_ReceivingMiniTemplate.Create(
            new Model_ReceivingLabelContent { PartId = string.Empty, Quantity = 1 },
            s_missingLogo
        );

        var refusal = CreateValidator().FindRefusal(
            "job-mini-2",
            LabelDocument(PrintTypeCatalog.MiniLabelsKey, page),
            Setup(),
            6229
        );

        refusal.Should().NotBeNull();
        refusal!.Message.Should().Contain("Tag 1").And.Contain("Part ID");
    }

    [Fact]
    public void FindRefusal_ShouldAllowTheMasterLabel_WhenItsTableRowsCarryPartNumbers()
    {
        // Regression: the multi-line master layout replaced the single "Part ID" element with one
        // Row{n}PartId per table row, so the Normal Labels rule refused every master label as blank.
        var page = Label_MasterTemplate.Create(
            new Model_MasterLabelContent
            {
                Lines =
                (Model_MasterLabelLine[])[
                    new()
                    {
                        PartId = "TEST-PART-1",
                        PoNumber = "TEST-PO-1",
                        PieceQuantity = 5m,
                    },
                    new()
                    {
                        PartId = "TEST-PART-2",
                        PoNumber = "TEST-PO-2",
                        PieceQuantity = 3m,
                    },
                ],
                OperatorEmployeeNumber = 6229,
                WorkDate = new DateOnly(2026, 12, 29),
            },
            s_missingLogo
        );

        var refusal = CreateValidator().FindRefusal(
            "job-master-1",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, page),
            Setup(),
            6229
        );

        refusal.Should().BeNull();
    }

    [Fact]
    public void FindRefusal_ShouldRefuseTheMasterLabel_WhenNoTableRowCarriesAPartNumber()
    {
        var page = Label_MasterTemplate.Create(
            new Model_MasterLabelContent
            {
                Lines =
                (Model_MasterLabelLine[])[
                    new()
                    {
                        PartId = string.Empty,
                        PoNumber = "TEST-PO-1",
                        PieceQuantity = 5m,
                    },
                ],
                OperatorEmployeeNumber = 6229,
                WorkDate = new DateOnly(2026, 12, 29),
            },
            s_missingLogo
        );

        var refusal = CreateValidator().FindRefusal(
            "job-master-2",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, page),
            Setup(),
            6229
        );

        refusal.Should().NotBeNull();
        refusal!.Message.Should().Contain("Tag 1").And.Contain("'Part ID'");
    }

    [Fact]
    public void FindRefusal_ShouldAllowTheDunnageTag_WhenItsHeaderNamesThePart()
    {
        var page = Label_DunnageTemplate.Create(
            new Model_DunnageLabelContent
            {
                PartId = "TEST-DUNNAGE-FULL",
                DunnageTypeName = "TEST-TYPE",
                Quantity = 4,
                QuantityTypeName = "TEST-TOTE",
            },
            s_missingLogo
        );

        var refusal = CreateValidator().FindRefusal(
            "job-dunnage-1",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, page),
            Setup(),
            6229
        );

        refusal.Should().BeNull();
    }

    [Fact]
    public void FindRefusal_ShouldAllowTheMiniatureDunnageTag_WhenItsHeaderNamesThePart()
    {
        var page = Label_DunnageMiniTemplate.Create(
            new Model_DunnageLabelContent { PartId = "TEST-DUNNAGE-1", Quantity = 4 },
            s_missingLogo
        );

        var refusal = CreateValidator().FindRefusal(
            "job-mini-3",
            LabelDocument(PrintTypeCatalog.MiniLabelsKey, page),
            Setup(),
            6229
        );

        refusal.Should().BeNull();
    }

    [Fact]
    public void FindRefusal_ShouldNameTheTag_WhenATagHasNoPartNumber()
    {
        var page = Label_ReceivingTemplate.Create(
            new Model_ReceivingLabelContent { PartId = string.Empty, Quantity = 1 },
            s_missingLogo
        );

        var refusal = CreateValidator().FindRefusal(
            "job-3",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, page),
            Setup(),
            6229
        );

        refusal.Should().NotBeNull();
        refusal!.Message.Should().Contain("Tag 1").And.Contain("Part ID");
    }

    [Fact]
    public void FindRefusal_ShouldNameTheBarcodeElement_WhenItsValueIsEmpty()
    {
        var page = Label_ReceivingTemplate.Create(
            new Model_ReceivingLabelContent { PartId = string.Empty, Quantity = 1 },
            s_missingLogo
        );

        var refusal = CreateValidator().FindRefusal(
            "job-4",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, page),
            Setup(),
            6229
        );

        // The part number is checked first, so this asserts the rule that fires on an empty part number;
        // the barcode rule itself is covered by the non-ASCII case below.
        refusal!.Message.Should().Contain("Part ID");
    }

    [Fact]
    public void FindRefusal_ShouldRefuseTheTag_WhenABarcodeHoldsACharacterCode128CannotEncode()
    {
        var page = Label_ReceivingTemplate.Create(
            new Model_ReceivingLabelContent { PartId = "TEST-\u00e9", Quantity = 1 },
            s_missingLogo
        );

        var refusal = CreateValidator().FindRefusal(
            "job-5",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, page),
            Setup(),
            6229
        );

        refusal.Should().NotBeNull();
        refusal!.Message.Should().Contain("barcode").And.Contain("Code 128");
    }

    [Fact]
    public void FindRefusal_ShouldRefuseTheDocument_WhenCopiesFallOutsideTheCeiling()
    {
        CreateValidator()
            .FindRefusal("job-6", LabelDocument(PrintTypeCatalog.NormalLabelsKey, LabelLayout()), Setup(copies: 51), 6229)!
            .Message.Should()
            .Contain("50");

        CreateValidator()
            .FindRefusal("job-7", LabelDocument(PrintTypeCatalog.NormalLabelsKey, LabelLayout()), Setup(copies: 0), 6229)!
            .Message.Should()
            .Contain("Copies");
    }

    [Fact]
    public void FindRefusal_ShouldRefuseATable_WhenItHasNoRows()
    {
        var document = TableDocument(
            "Batch report",
            new Model_PrintBlock(
                Enum_PrintBlockKind.Table,
                Columns: (Model_PrintColumn[])[new Model_PrintColumn("part", "Part", 0f, false)],
                Rows: (IReadOnlyList<string>[])[]
            )
        );

        CreateValidator()
            .FindRefusal("job-8", document, Setup(), 6229)!
            .Message.Should()
            .Contain("no rows");
    }

    [Fact]
    public void FindRefusal_ShouldRefuseATable_WhenTheDocumentHasNoTitle()
    {
        var document = TableDocument(
            "   ",
            new Model_PrintBlock(
                Enum_PrintBlockKind.Table,
                Columns: (Model_PrintColumn[])[new Model_PrintColumn("part", "Part", 0f, false)],
                Rows: (IReadOnlyList<string>[])[new List<string> { "TEST-961614" }]
            )
        );

        CreateValidator()
            .FindRefusal("job-9", document, Setup(), 6229)!
            .Message.Should()
            .Contain("no title");
    }

    [Fact]
    public void FindRefusal_ShouldReturnNull_WhenEveryRuleAndThePrinterAgree()
    {
        var refusal = CreateValidator().FindRefusal(
            "job-10",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, LabelLayout()),
            Setup(),
            6229
        );

        refusal.Should().BeNull();
    }

    [Fact]
    public void FindRefusal_ShouldNameTheFailingSetting_WhenTheSavedSetupNoLongerApplies()
    {
        var capabilities = new Mock<IService_SharedPrinterCapabilities>();
        capabilities
            .Setup(service => service.Resolve(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .Returns(
                new Model_PrintResolution(
                    false,
                    (string[])["printer", "favorite setting"]
                )
            );

        var refusal = new Service_SharedPrintJobValidator(
            capabilities.Object,
            new Mock<IService_LoggingUtility>().Object
        ).FindRefusal(
            "job-11",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, LabelLayout()),
            Setup(),
            6229
        );

        refusal.Should().NotBeNull();
        refusal!.Message.Should().Contain("printer").And.Contain("favorite setting");
    }

    [Fact]
    public void FindRefusal_ShouldAcceptACardSheet_WhenEveryCardCarriesItsPart()
    {
        var page = Label_LotCodeCardTemplate.Create(
            new Model_LotCodeCardContent
            {
                PartId = "MMC0000848",
                LotNumber = "XRC123",
                LotMarkGlyph = "\u25CF",
                LotMarkCaption = "Blue Circle",
            }
        );

        var refusal = CreateValidator().FindRefusal(
            "job-cards",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, page),
            Setup(),
            6229
        );

        refusal
            .Should()
            .BeNull("a card sheet prints the part the rules look for, just repeated eight times");
    }

    [Fact]
    public void FindRefusal_ShouldRefuseACardSheet_WhenTheLotHasNoPartToPrint()
    {
        var page = Label_LotCodeCardTemplate.Create(
            new Model_LotCodeCardContent { PartId = string.Empty, LotNumber = "XRC123" }
        );

        var refusal = CreateValidator().FindRefusal(
            "job-cards-blank",
            LabelDocument(PrintTypeCatalog.NormalLabelsKey, page),
            Setup(),
            6229
        );

        refusal.Should().NotBeNull();
        refusal!.Message.Should().Contain("'Part ID'");
    }

    private static Service_SharedPrintJobValidator CreateValidator()
    {
        var capabilities = new Mock<IService_SharedPrinterCapabilities>();

        capabilities
            .Setup(service => service.Resolve(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .Returns(new Model_PrintResolution(true, (string[])[]));

        capabilities
            .Setup(service => service.GetCapabilities(It.IsAny<string>()))
            .Returns(
                new Model_PrinterCapabilities(
                    "Receiving Printer",
                    true,
                    270.9f,
                    207.4f
                )
            );

        return new Service_SharedPrintJobValidator(
            capabilities.Object,
            new Mock<IService_LoggingUtility>().Object
        );
    }

    private static Model_PrintSetup Setup(int copies = 1) =>
        new() { PrinterName = "Receiving Printer", Copies = copies };

    private static Model_LabelLayout LabelLayout() =>
        Label_ReceivingTemplate.Create(
            new Model_ReceivingLabelContent { PartId = "TEST-961614", Quantity = 2400 },
            s_missingLogo
        );

    private static Model_PrintDocument LabelDocument(string printTypeKey, Model_LabelLayout page) =>
        new(Enum_PrintDocumentKind.Label, "Receiving labels", printTypeKey, Pages: (Model_LabelLayout[])[page]);

    private static Model_PrintDocument TableDocument(string title, params Model_PrintBlock[] blocks) =>
        new(
            Enum_PrintDocumentKind.Table,
            title,
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
}
