using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The preview pages through the job it was given, zooms, opens on the saved printer and Favorite
/// Setting, keeps what the operator chose, and sends nothing when it is closed.
/// </summary>
public sealed class ViewModel_Shared_PrintPreviewTests
{
    [Fact]
    public void GoToCommands_ShouldMoveThroughThePagesAndStopAtTheEnds_WhenTheJobHasThreePages()
    {
        var preview = CreatePreview(pageCount: 3);

        preview.PageIndicator.Should().Be("Page 1 of 3");
        preview.CanGoPrevious.Should().BeFalse();

        preview.GoToNextCommand.Execute(null);
        preview.GoToNextCommand.Execute(null);

        preview.PageIndicator.Should().Be("Page 3 of 3");
        preview.CanGoNext.Should().BeFalse();

        preview.GoToPreviousCommand.Execute(null);
        preview.PageIndicator.Should().Be("Page 2 of 3");

        preview.GoToFirstCommand.Execute(null);
        preview.PageNumber.Should().Be(1);

        preview.GoToLastCommand.Execute(null);
        preview.PageNumber.Should().Be(3);
    }

    [Fact]
    public void ReplacePages_ShouldNotifyCurrentPageImageOnce_WhenPageCountShrinks()
    {
        var preview = CreatePreview(pageCount: 3);
        preview.GoToLastCommand.Execute(null);
        var currentPageImageNotifications = 0;
        preview.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ViewModel_Shared_PrintPreview.CurrentPageImage))
            {
                currentPageImageNotifications++;
            }
        };

        preview.ReplacePages((Image[])[new Bitmap(110, 85)]);

        currentPageImageNotifications.Should().Be(1);
        preview.PageCount.Should().Be(1);
        preview.CurrentPageIndex.Should().Be(0);
        preview.CurrentPageImage.Should().BeSameAs(preview.Pages[0]);
    }

    [Fact]
    public void BeginPageLoad_ShouldDisablePrintAndNavigation_WhenPageIsLoading()
    {
        var preview = CreatePreview(pageCount: 3);
        preview.GoToNextCommand.Execute(null);

        preview.BeginPageLoad();

        preview.IsLoading.Should().BeTrue();
        preview.CanInteract.Should().BeFalse();
        preview.CanPrint.Should().BeFalse();
        preview.CanGoPrevious.Should().BeFalse();
        preview.CanGoNext.Should().BeFalse();
    }

    [Fact]
    public void EndPageLoad_ShouldRestorePrintAndNavigation_WhenPageLoadFinishes()
    {
        var preview = CreatePreview(pageCount: 3);
        preview.BeginPageLoad();

        preview.EndPageLoad();

        preview.IsLoading.Should().BeFalse();
        preview.CanInteract.Should().BeTrue();
        preview.CanPrint.Should().BeTrue();
        preview.CanGoNext.Should().BeTrue();
    }

    [Fact]
    public async Task PrintAsync_ShouldNotSend_WhenPageIsStillLoading()
    {
        var preview = CreatePreview();
        var sent = false;
        preview.SendJob = _ =>
        {
            sent = true;
            return Task.FromResult(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });
        };
        preview.BeginPageLoad();

        await preview.PrintAsync();

        sent.Should().BeFalse();
        preview.WasPrinted.Should().BeFalse();
    }

    [Fact]
    public async Task PrintAsync_ShouldDisablePrintAndShowPrinting_WhenSendIsStillRunning()
    {
        var preview = CreatePreview();
        var completion = new TaskCompletionSource<Model_PrintJobResult>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        preview.SendJob = _ => completion.Task;

        var printTask = preview.PrintAsync();

        preview.IsSending.Should().BeTrue();
        preview.CanPrint.Should().BeFalse();
        preview.PrintButtonLabel.Should().Be("Printing…");

        completion.SetResult(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });
        await printTask;

        preview.IsSending.Should().BeFalse();
        preview.HasSent.Should().BeTrue();
        preview.PrintButtonLabel.Should().Be("Close");
    }

    [Fact]
    public void SelectedPrinter_ShouldUseAMachinePrinterAndDefaultTheFavorite_WhenSavedPrinterIsGone()
    {
        var setup = new Model_PrintSetup
        {
            PrinterName = "Saved Printer",
            FavoriteSettingName = "Old Favorite",
        };

        var preview = new ViewModel_Shared_PrintPreview(
            (Image[])[new Bitmap(110, 85)],
            new Model_PrintDocument(
                Enum_PrintDocumentKind.Label,
                "Receiving labels",
                PrintTypeCatalog.NormalLabelsKey,
                Pages: (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_LabelLayout[])[]
            ),
            setup,
            printers: (string[])["Usable Printer"]
        );

        preview.SelectedPrinter.Should().Be("Usable Printer");
        setup.PrinterName.Should().Be("Usable Printer");
        setup.FavoriteSettingName.Should().Be(Model_PrinterFavoriteSetting.DefaultSettingName);
    }

    [Fact]
    public void ToggleFitToWindow_ShouldSwitchBetweenFitAndActualSize_WhenItIsToggled()
    {
        var preview = CreatePreview();

        preview.IsFitToWindow.Should().BeTrue();
        preview.PageDisplayWidth.Should().Be(double.NaN);

        preview.ToggleFitToWindowCommand.Execute(null);

        preview.IsFitToWindow.Should().BeFalse();
        preview.PageDisplayWidth.Should().BeApproximately(110d, 0.01d);
        preview.PageDisplayHeight.Should().BeApproximately(85d, 0.01d);
    }

    [Fact]
    public void ZoomPercent_ShouldScaleThePageAndLeaveFitToWindow_WhenTheSliderMoves()
    {
        var preview = CreatePreview();

        preview.ZoomPercent = 200;

        preview.IsFitToWindow.Should().BeFalse();
        preview.PageDisplayWidth.Should().BeApproximately(220d, 0.01d);
        preview.PageDisplayHeight.Should().BeApproximately(170d, 0.01d);
        preview.ZoomPercentText.Should().Be("200%");
    }

    [Fact]
    public async Task Cancel_ShouldCompleteAsNotPrinted_WhenTheWindowIsClosed()
    {
        var preview = CreatePreview();

        preview.Cancel();

        (await preview.Completion).Should().BeFalse();
        preview.WasPrinted.Should().BeFalse();
    }

    [Fact]
    public async Task PrintAsync_ShouldCompleteAsPrintedAndSaveTheChosenFavorite_WhenTheOperatorPrints()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var preview = CreatePreview(settings: settings);
        preview.SelectedFavoriteSetting = "Tray2 Thick3";

        await preview.PrintAsync();

        (await preview.Completion).Should().BeTrue();
        preview.WasPrinted.Should().BeTrue();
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
    }

    [Fact]
    public void SummaryText_ShouldNameThePrinterFavoriteAndDescription_WhenThePreviewOpens()
    {
        CreatePreview()
            .SummaryText.Should()
            .Be("3 pages · Receiving Printer · Label Paper · Tray 2 · Thick 3 · Landscape");
    }

    [Fact]
    public void DestinationText_ShouldNameThePrinterFavoriteTrayAndPaperType_WhenThePreviewOpens()
    {
        var preview = CreatePreview();

        preview
            .DestinationText.Should()
            .Be("Receiving Printer · Label Paper · Tray 2 · Thick 3 · Landscape");
        preview.VersionText.Should().BeEmpty();
    }

    [Fact]
    public void VersionText_ShouldStateTheBuild_WhenTheCallerSuppliesTheVersion()
    {
        var preview = new ViewModel_Shared_PrintPreview(
            (Image[])[new Bitmap(110, 85)],
            new Model_PrintDocument(
                Enum_PrintDocumentKind.Label,
                "Receiving labels",
                PrintTypeCatalog.NormalLabelsKey,
                Pages: (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_LabelLayout[])[]
            ),
            new Model_PrintSetup
            {
                PrinterName = "Receiving Printer",
                FavoriteSettingName = "Label Paper",
            },
            applicationVersion: "6.0.0"
        );

        preview.VersionText.Should().Be("ver 6.0.0");
    }

    [Fact]
    public void Constructor_ShouldOpenOnTheSavedPrinter_WhenTheMachineStillListsIt()
    {
        var preview = CreatePreview(
            printers: (string[])["Label A", "Receiving Printer"],
            setup: new Model_PrintSetup
            {
                PrinterName = "Receiving Printer",
                FavoriteSettingName = "Label Paper",
            }
        );

        preview.PrinterNames.Should().Equal("Label A", "Receiving Printer");
        preview.SelectedPrinter.Should().Be("Receiving Printer");
    }

    [Fact]
    public void Constructor_ShouldOfferThePrintersFavoriteSettings_WhenThePreviewOpens()
    {
        var preview = CreatePreview();

        preview.FavoriteSettingNames.Should().Equal("Default Setting", "Label Paper", "Tray2 Thick3");
        preview.SelectedFavoriteSetting.Should().Be("Label Paper");
    }

    [Fact]
    public void SelectedPrinter_ShouldFollowTheChoiceAndReloadFavorites_WhenAnotherIsPicked()
    {
        var preview = CreatePreview(printers: (string[])["Label A", "Label B"]);

        preview.SelectedPrinter = "Label B";

        preview.SummaryText.Should().Contain("Label B");
        preview.FavoriteSettingNames.Should().Equal("Default Setting", "Label B Only");
        preview.SelectedFavoriteSetting.Should().Be("Default Setting");
    }

    [Fact]
    public void SelectedFavoriteSetting_ShouldFollowTheChoiceIntoTheSummary_WhenAnotherIsPicked()
    {
        var preview = CreatePreview();

        preview.SelectedFavoriteSetting = "Tray2 Thick3";

        preview.SummaryText.Should().Contain("Tray2 Thick3");
        preview.DestinationText.Should().Contain("Tray 2").And.Contain("Thick 3");
    }

    internal static ViewModel_Shared_PrintPreview CreatePreview(
        int pageCount = 3,
        Model_PrintSetup? setup = null,
        Mock<IService_SharedPrintSettings>? settings = null,
        IReadOnlyList<string>? printers = null,
        string printTypeKey = PrintTypeCatalog.NormalLabelsKey,
        IReadOnlyList<Model_PrintBlock>? blocks = null,
        string? printerRefusal = null,
        Mock<IService_SharedPrinterCapabilities>? capabilities = null
    )
    {
        var pages = new List<Image>();

        for (var index = 0; index < pageCount; index++)
        {
            var bitmap = new Bitmap(110, 85);
            bitmap.SetResolution(96, 96);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.White);
            }

            pages.Add(bitmap);
        }

        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Label,
            "Receiving labels",
            printTypeKey,
            Pages: (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_LabelLayout[])[],
            Blocks: blocks
        );

        return new ViewModel_Shared_PrintPreview(
            pages,
            document,
            setup
                ?? new Model_PrintSetup
                {
                    PrinterName = "Receiving Printer",
                    FavoriteSettingName = "Label Paper",
                },
            settings?.Object,
            printers,
            printerRefusal: printerRefusal,
            capabilities: (capabilities ?? CreateCapabilities()).Object
        );
    }

    private static Mock<IService_SharedPrinterCapabilities> CreateCapabilities()
    {
        var capabilities = new Mock<IService_SharedPrinterCapabilities>();
        capabilities
            .Setup(service => service.GetFavoriteSettings(It.IsAny<string>()))
            .Returns(
                new Model_PrinterFavoriteSetting[]
                {
                    Model_PrinterFavoriteSetting.Default,
                    new("Label Paper", "Tray 2\r\nThick 3\r\nLandscape"),
                    new("Tray2 Thick3", "Tray 2\r\nThick 3\r\nLandscape\r\n1 Sided"),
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