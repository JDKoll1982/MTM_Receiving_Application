using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;
using ModuleCoreServices = MTM_Receiving_Application.Module_Core.Contracts.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.ViewModels;

/// <summary>
/// The Printing page lists every print type once, opens on the printer and Favorite Setting it is saved
/// with, and keeps the choice for the same operator.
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
    public async Task LoadAsync_ShouldOpenEachRowOnItsSavedPrinterAndFavorite_WhenOneIsSaved()
    {
        var setups = new Dictionary<string, Model_PrintSetup>
        {
            [PrintTypeCatalog.NormalPrintPaperKey] = new()
            {
                PrinterName = "Label A",
                FavoriteSettingName = "Tray2 Thick3",
            },
        };

        var page = Create(setups, capabilities: PrinterWithFavorites());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalPrintPaperKey
        );

        row.SelectedPrinter.Should().Be("Label A");
        row.SelectedFavoriteSetting.Should().Be("Tray2 Thick3");
        row.DefaultsText.Should().Contain("Tray2 Thick3").And.Contain("Tray 2 · Thick 3");
    }

    [Fact]
    public async Task LoadAsync_ShouldOfferThePrintersFavoriteSettings_WhenTheRowHasAPrinter()
    {
        var page = Create(capabilities: PrinterWithFavorites());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.FavoriteSettingNames.Should().Equal("Default Setting", "Label Paper", "Tray2 Thick3");
        row.SelectedFavoriteSetting.Should().Be("Default Setting");
        row.IsFavoriteEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task SelectedFavoriteSetting_ShouldBeSavedOnTheSetup_WhenTheAdministratorPicksOne()
    {
        var page = Create(capabilities: PrinterWithFavorites());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.SelectedFavoriteSetting = "Tray2 Thick3";

        row.Setup.FavoriteSettingName.Should().Be("Tray2 Thick3");
        row.DefaultsText.Should().Contain("Tray 2 · Thick 3");
    }

    [Fact]
    public async Task LoadAsync_ShouldFallBackToDefaultSetting_WhenTheSavedFavoriteIsGone()
    {
        var setups = new Dictionary<string, Model_PrintSetup>
        {
            [PrintTypeCatalog.NormalLabelsKey] = new()
            {
                PrinterName = "Label A",
                FavoriteSettingName = "Removed Favorite",
            },
        };

        var page = Create(setups, capabilities: PrinterWithFavorites());

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.Setup.FavoriteSettingName.Should().Be("Default Setting");
        row.SelectedFavoriteSetting.Should().Be("Default Setting");
    }

    [Fact]
    public async Task SelectedPrinter_ShouldReloadTheFavoriteSettings_WhenTheAdministratorChangesIt()
    {
        var page = Create(capabilities: PrinterWithFavorites());

        await page.LoadAsync();

        var row = page.Rows.First();
        row.SelectedPrinter = "Label B";

        row.FavoriteSettingNames.Should().Equal("Default Setting", "Label B Only");
        row.SelectedFavoriteSetting.Should().Be("Default Setting");
        row.Setup.PrinterName.Should().Be("Label B");
    }

    [Fact]
    public async Task SaveUnsavedAsync_ShouldSaveOnlyTheChangedRow_WhenThePageIsLeft()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(
                (string _) => new Model_PrintSetup
                {
                    PrinterName = "Label A",
                    FavoriteSettingName = "Default Setting",
                }
            );
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var page = Create(settings: settings, capabilities: PrinterWithFavorites());

        await page.LoadAsync();
        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        row.SelectedFavoriteSetting = "Tray2 Thick3";
        await page.SaveUnsavedAsync();

        settings.Verify(
            store =>
                store.SaveAsync(
                    PrintTypeCatalog.NormalLabelsKey,
                    It.Is<Model_PrintSetup>(setup =>
                        setup.FavoriteSettingName == "Tray2 Thick3"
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
                (string _) => new Model_PrintSetup
                {
                    PrinterName = "Label A",
                    FavoriteSettingName = "Default Setting",
                }
            );
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var page = Create(settings: settings, capabilities: PrinterWithFavorites());

        await page.LoadAsync();
        await page.SaveUnsavedAsync();

        settings.Verify(
            store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()),
            Times.Never
        );
    }

    [Fact]
    public async Task SaveAsync_ShouldKeepTheChosenPrinterAndFavorite_WhenTheAdministratorChangesIt()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(
                new Model_PrintSetup
                {
                    PrinterName = "Label A",
                    FavoriteSettingName = "Default Setting",
                }
            );
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var page = Create(settings: settings, capabilities: PrinterWithFavorites());

        await page.LoadAsync();

        var row = page.Rows.First();
        row.SelectedPrinter = "Label B";
        row.SelectedFavoriteSetting = "Label B Only";

        await row.SaveAsync();

        settings.Verify(
            store =>
                store.SaveAsync(
                    row.PrintType.Key,
                    It.Is<Model_PrintSetup>(setup =>
                        setup.PrinterName == "Label B"
                        && setup.FavoriteSettingName == "Label B Only"
                    )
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
            .ReturnsAsync(
                new Model_PrintSetup
                {
                    PrinterName = "Label A",
                    FavoriteSettingName = "Default Setting",
                }
            );
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(
                new Model_Dao_Result { Success = false, ErrorMessage = "the row is locked" }
            );

        var page = Create(settings: settings, capabilities: PrinterWithFavorites());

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
                            : new Model_PrintSetup
                            {
                                PrinterName = "Label A",
                                FavoriteSettingName = "Default Setting",
                            }
                );
            settings
                .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
                .ReturnsAsync(Model_Dao_Result_Factory.Success());
        }

        capabilities ??= PrinterWithFavorites();

        var session = new Mock<ModuleCoreServices.IService_UserSessionManager>();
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

    internal static Mock<IService_SharedPrinterCapabilities> PrinterWithFavorites()
    {
        var capabilities = new Mock<IService_SharedPrinterCapabilities>();

        capabilities
            .Setup(service => service.GetInstalledPrinters())
            .Returns((string[])["Label A", "Label B", "Office Laser"]);
        capabilities
            .Setup(service => service.GetFavoriteSettings(It.IsAny<string>()))
            .Returns(
                new Model_PrinterFavoriteSetting[]
                {
                    Model_PrinterFavoriteSetting.Default,
                    new(
                        "Label Paper",
                        "Tray 2\r\nThick 3\r\nLandscape",
                        PaperSource: 258,
                        MediaType: 268
                    ),
                    new(
                        "Tray2 Thick3",
                        "Tray 2\r\nThick 3\r\nLandscape\r\n1 Sided",
                        PaperSource: 258,
                        MediaType: 268
                    ),
                }
            );
        capabilities
            .Setup(service => service.GetFavoriteSettings("Label B"))
            .Returns(
                new Model_PrinterFavoriteSetting[]
                {
                    Model_PrinterFavoriteSetting.Default,
                    new("Label B Only", "Tray 1\r\nPlain Paper\r\nPortrait"),
                }
            );

        return capabilities;
    }
}