using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.ViewModels;

/// <summary>
/// The Printing page lists every print type once, opens on the setup it is saved with, and keeps what the
/// administrator chose for the same operator (FR-041, FR-043, SC-006).
/// </summary>
public sealed class ViewModel_Settings_PrintingTests
{
    [Fact]
    public async Task LoadAsync_ShouldListEveryPrintTypeExactlyOnce_WhenThePageOpens()
    {
        var page = Create();

        await page.LoadAsync();

        page.Rows.Select(row => row.PrintType.Key)
            .Should()
            .Equal(PrintTypeCatalog.All.Select(printType => printType.Key));

        page.Rows.Select(row => row.PrintType.Key).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task LoadAsync_ShouldOpenEachRowOnItsSavedSetup_WhenOneIsSaved()
    {
        var setups = new Dictionary<string, Model_PrintSetup>
        {
            [PrintTypeCatalog.NormalPrintPaperKey] = new()
            {
                PrinterName = "Office Laser",
                PaperName = "A4",
                Landscape = true,
            },
        };

        var page = Create(setups);

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalPrintPaperKey
        );

        row.SelectedPrinter.Should().Be("Office Laser");
        row.Landscape.Should().BeTrue();
        row.DefaultsText.Should().Be("A4 · landscape");
    }

    [Fact]
    public async Task LoadAsync_ShouldOfferThePrintersTrays_WhenTheRowHasAPrinterThatReportsThem()
    {
        var page = Create(capabilities: PrinterWithTrays());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.TrayNames.Should().Equal(ViewModel_SettingsPrintingRow.DefaultTrayOption, "Tray1", "Tray2");
        row.SelectedTray.Should().Be(ViewModel_SettingsPrintingRow.DefaultTrayOption);
        row.IsTrayEnabled.Should().BeTrue();
        row.TrayHint.Should().BeEmpty();
    }

    [Fact]
    public async Task LoadAsync_ShouldDisableTheTray_WhenThePrinterReportsNoTrays()
    {
        var page = Create();

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.TrayNames.Should().BeEmpty();
        row.IsTrayEnabled.Should().BeFalse();
        row.TrayHint.Should().Contain("does not offer");
    }

    [Fact]
    public async Task LoadAsync_ShouldDisableTheTray_WhenThePrintTypeUsesNoTray()
    {
        var page = Create(capabilities: PrinterWithTrays());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.MiniLabelsKey
        );

        row.IsTrayEnabled.Should().BeFalse();
        row.TrayHint.Should().Contain("printer's own stock");
    }

    [Fact]
    public async Task SelectedTray_ShouldBeSavedOnTheSetup_WhenTheAdministratorPicksOne()
    {
        var page = Create(capabilities: PrinterWithTrays());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.SelectedTray = "Tray2";

        row.Setup.PaperSourceName.Should().Be("Tray2");
        row.DefaultsText.Should().Contain("Tray2");
    }

    [Fact]
    public async Task LoadAsync_ShouldOfferThePrintersPaperTypes_WhenThePrinterReportsThem()
    {
        var page = Create(capabilities: PrinterWithTraysAndPaperTypes());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.PaperTypeNames.Should()
            .Equal(ViewModel_SettingsPrintingRow.DefaultPaperTypeOption, "Thick 3", "Thick 4");
        row.SelectedPaperType.Should().Be(ViewModel_SettingsPrintingRow.DefaultPaperTypeOption);
        row.IsPaperTypeEnabled.Should().BeTrue();
        row.PaperTypeHint.Should().BeEmpty();
    }

    [Fact]
    public async Task LoadAsync_ShouldDisableThePaperType_WhenThePrinterReportsNone()
    {
        var page = Create(capabilities: PrinterWithTrays());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.PaperTypeNames.Should().BeEmpty();
        row.IsPaperTypeEnabled.Should().BeFalse();
        row.PaperTypeHint.Should().Contain("does not offer");
    }

    [Fact]
    public async Task LoadAsync_ShouldDisableThePaperType_WhenThePrintTypeUsesNoTray()
    {
        var page = Create(capabilities: PrinterWithTraysAndPaperTypes());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.MiniLabelsKey
        );

        row.IsPaperTypeEnabled.Should().BeFalse();
        row.PaperTypeHint.Should().Contain("printer's own stock");
    }

    [Fact]
    public async Task SelectedPaperType_ShouldBeSavedOnTheSetup_WhenTheAdministratorPicksOne()
    {
        var page = Create(capabilities: PrinterWithTraysAndPaperTypes());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.SelectedPaperType = "Thick 3";

        row.Setup.PaperTypeName.Should().Be("Thick 3");
        row.Setup.PaperTypeRawKind.Should().Be(260);
        row.DefaultsText.Should().Contain("Thick 3");
    }

    [Fact]
    public async Task LoadAsync_ShouldDropASavedPaperTypeThePrinterNoLongerOffers_WhenThePageOpens()
    {
        var setups = new Dictionary<string, Model_PrintSetup>
        {
            [PrintTypeCatalog.NormalLabelsKey] = new()
            {
                PrinterName = "Label A",
                PaperName = "Letter",
                PaperTypeName = "Thick 99",
                PaperTypeRawKind = 999,
            },
        };

        var page = Create(setups, capabilities: PrinterWithTraysAndPaperTypes());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.Setup.PaperTypeName.Should().BeEmpty();
        row.Setup.PaperTypeRawKind.Should().Be(0);
        row.SelectedPaperType.Should().Be(ViewModel_SettingsPrintingRow.DefaultPaperTypeOption);
    }

    [Fact]
    public async Task SaveUnsavedAsync_ShouldSaveOnlyTheChangedRow_WhenThePageIsLeft()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(
                (string _) => new Model_PrintSetup { PrinterName = "Label A", PaperName = "Letter" }
            );
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var page = Create(
            settings: settings,
            capabilities: PrinterWithTraysAndPaperTypes()
        );

        await page.LoadAsync();
        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.SelectedPaperType = "Thick 3";
        await page.SaveUnsavedAsync();

        settings.Verify(
            store =>
                store.SaveAsync(
                    PrintTypeCatalog.NormalLabelsKey,
                    It.Is<Model_PrintSetup>(setup =>
                        setup.PaperTypeName == "Thick 3" && setup.PaperTypeRawKind == 260
                    )
                ),
            Times.Once
        );
        settings.Verify(
            store =>
                store.SaveAsync(
                    It.Is<string>(key => key != PrintTypeCatalog.NormalLabelsKey),
                    It.IsAny<Model_PrintSetup>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task SaveUnsavedAsync_ShouldWriteNothing_WhenNoRowChanged()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(
                (string _) => new Model_PrintSetup { PrinterName = "Label A", PaperName = "Letter" }
            );
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var page = Create(
            settings: settings,
            capabilities: PrinterWithTraysAndPaperTypes()
        );

        await page.LoadAsync();
        await page.SaveUnsavedAsync();

        settings.Verify(
            store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()),
            Times.Never
        );
    }

    [Fact]
    public async Task LoadAsync_ShouldDropASavedTrayThePrinterNoLongerOffers_WhenThePageOpens()
    {
        var caps = PrinterWithTrays();
        var setups = new Dictionary<string, Model_PrintSetup>
        {
            [PrintTypeCatalog.NormalLabelsKey] = new()
            {
                PrinterName = "Label A",
                PaperName = "Letter",
                PaperSourceName = "MTM No Such Tray",
            },
        };

        var page = Create(setups, capabilities: caps);

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.Setup.PaperSourceName.Should().BeEmpty();
        row.SelectedTray.Should().Be(ViewModel_SettingsPrintingRow.DefaultTrayOption);
    }

    [Fact]
    public async Task SaveAsync_ShouldKeepTheChosenPrinter_WhenTheAdministratorChangesIt()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(new Model_PrintSetup { PrinterName = "Label A", PaperName = "Letter" });
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var page = Create(settings: settings);

        await page.LoadAsync();

        var row = page.Rows.First();
        row.SelectedPrinter = "Label B";

        await row.SaveAsync();

        settings.Verify(
            store =>
                store.SaveAsync(
                    row.PrintType.Key,
                    It.Is<Model_PrintSetup>(setup => setup.PrinterName == "Label B")
                ),
            Times.Once
        );

        page.ResultText.Should().Contain("Label B").And.Contain("kept");
    }

    [Fact]
    public async Task SaveAsync_ShouldReportTheFailure_WhenTheStoreWouldNotKeepIt()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(new Model_PrintSetup { PrinterName = "Label A", PaperName = "Letter" });
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(
                new Model_Dao_Result { Success = false, ErrorMessage = "the row is locked" }
            );

        var page = Create(settings: settings);

        await page.LoadAsync();
        await page.Rows.First().SaveAsync();

        page.ResultText.Should().Contain("not kept").And.Contain("the row is locked");
    }

    internal static ViewModel_Settings_Printing Create(
        Dictionary<string, Model_PrintSetup>? setups = null,
        Mock<IService_SharedPrintSettings>? settings = null,
        Mock<IService_SharedPrintTestPage>? testPage = null,
        Mock<IService_SharedPrinterCapabilities>? capabilities = null
    )
    {
        settings ??= new Mock<IService_SharedPrintSettings>();

        if (!settings.Setups.Any())
        {
            settings
                .Setup(store => store.GetAsync(It.IsAny<string>()))
                .ReturnsAsync(
                    (string key) =>
                        setups is not null && setups.TryGetValue(key, out var setup)
                            ? setup
                            : new Model_PrintSetup { PrinterName = "Label A", PaperName = "Letter" }
                );
            settings
                .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
                .ReturnsAsync(Model_Dao_Result_Factory.Success());
        }

        capabilities ??= new Mock<IService_SharedPrinterCapabilities>();
        capabilities
            .Setup(service => service.GetInstalledPrinters())
            .Returns(new List<string> { "Label A", "Label B", "Office Laser" });

        var session = new Mock<IService_UserSessionManager>();
        session
            .SetupGet(manager => manager.CurrentSession)
            .Returns(new Model_UserSession { User = new Model_User { EmployeeNumber = 6229 } });

        return new ViewModel_Settings_Printing(
            settings.Object,
            capabilities.Object,
            (testPage ?? new Mock<IService_SharedPrintTestPage>()).Object,
            session.Object
        );
    }

    /// <summary>A printer that reports the two trays the tray tests expect, and nothing else.</summary>
    internal static Mock<IService_SharedPrinterCapabilities> PrinterWithTrays()
    {
        var capabilities = new Mock<IService_SharedPrinterCapabilities>();

        capabilities
            .Setup(service => service.GetCapabilities("Label A"))
            .Returns(
                new Model_PrinterCapabilities(
                    "Label A",
                    true,
                    (string[])["Letter"],
                    (string[])["Tray1", "Tray2"],
                    false
                )
            );

        return capabilities;
    }

    /// <summary>A printer that also reports the two paper types the paper type tests expect.</summary>
    internal static Mock<IService_SharedPrinterCapabilities> PrinterWithTraysAndPaperTypes()
    {
        var capabilities = new Mock<IService_SharedPrinterCapabilities>();

        capabilities
            .Setup(service => service.GetCapabilities("Label A"))
            .Returns(
                new Model_PrinterCapabilities(
                    "Label A",
                    true,
                    (string[])["Letter"],
                    (string[])["Tray1", "Tray2"],
                    false,
                    0f,
                    0f,
                    (Model_PrinterPaperType[])[
                        new Model_PrinterPaperType("Thick 3", 260),
                        new Model_PrinterPaperType("Thick 4", 262),
                    ]
                )
            );

        return capabilities;
    }
}
