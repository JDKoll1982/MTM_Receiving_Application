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
/// The preview pages through the job it was given, zooms, opens on the saved orientation and colour,
/// keeps what the operator chose for the next job, and sends nothing when it is closed
/// (FR-004, FR-005, FR-007, FR-008, FR-012, FR-039, FR-043).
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
    public void GoToCommands_ShouldNotExecute_WhenTheJobIsAtItsEnds()
    {
        var preview = CreatePreview(pageCount: 2);

        preview
            .GoToFirstCommand.CanExecute(null)
            .Should()
            .BeFalse("there is no earlier page on the first one (US1/AC2)");
        preview.GoToPreviousCommand.CanExecute(null).Should().BeFalse();
        preview.GoToNextCommand.CanExecute(null).Should().BeTrue();
        preview.GoToLastCommand.CanExecute(null).Should().BeTrue();

        preview.GoToNextCommand.Execute(null);

        preview.GoToNextCommand.CanExecute(null).Should().BeFalse();
        preview.GoToLastCommand.CanExecute(null).Should().BeFalse("the second page is the last");
        preview.GoToFirstCommand.CanExecute(null).Should().BeTrue();
        preview.GoToPreviousCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public void BeginPageLoad_ShouldDisablePrintAndNavigation_WhenPageIsLoading()
    {
        var preview = CreatePreview(pageCount: 3);
        preview.GoToNextCommand.Execute(null);

        preview.BeginPageLoad();

        preview.IsLoading.Should().BeTrue();
        preview.CanInteract.Should().BeFalse();
        preview.CanPrint.Should().BeFalse("Print must wait until the preview page is ready");
        preview.CanGoPrevious.Should().BeFalse();
        preview.CanGoNext.Should().BeFalse();
        preview.GoToPreviousCommand.CanExecute(null).Should().BeFalse();
        preview.GoToNextCommand.CanExecute(null).Should().BeFalse();
        preview.ShowPrintSetupCommand.CanExecute(null).Should().BeFalse();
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
        preview.GoToNextCommand.CanExecute(null).Should().BeTrue();
        preview.ShowPrintSetupCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task PrintAsync_ShouldNotSend_WhenPageIsStillLoading()
    {
        var preview = CreatePreview();
        var sent = false;
        preview.SendJob = _ =>
        {
            sent = true;

            return Task.FromResult(
                new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent }
            );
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
        preview.CanPrint.Should().BeFalse("a second click must not start a second send");
        preview.PrintButtonLabel.Should().Be("Printing…");

        completion.SetResult(
            new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent }
        );
        await printTask;

        preview.IsSending.Should().BeFalse();
        preview.HasSent.Should().BeTrue();
        preview.PrintButtonLabel.Should().Be("Close");
    }

    [Fact]
    public async Task PrintAsync_ShouldNotSend_WhenPagesAreRerendering()
    {
        var preview = CreatePreview();
        var sent = false;
        preview.SendJob = _ =>
        {
            sent = true;

            return Task.FromResult(
                new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent }
            );
        };
        preview.IsRerendering = true;

        preview.CanPrint.Should().BeFalse();
        await preview.PrintAsync();

        sent.Should().BeFalse();
        preview.WasPrinted.Should().BeFalse();
    }

    [Fact]
    public void SelectedPrinter_ShouldUseAMachinePrinterAndClearTheSavedDriverBlock_WhenSavedPrinterIsGone()
    {
        var setup = new Model_PrintSetup
        {
            PrinterName = "Saved Printer",
            PaperName = "Letter",
            DevModeBase64 = "test-device-block",
        };

        var preview = new ViewModel_Shared_PrintPreview(
            (System.Drawing.Image[])[new Bitmap(110, 85)],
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
        setup.DevModeBase64.Should().BeEmpty();
    }

    [Fact]
    public void ToggleFitToWindow_ShouldSwitchBetweenFitAndActualSize_WhenItIsToggled()
    {
        var preview = CreatePreview();

        preview.IsFitToWindow.Should().BeTrue("fit to window is the default zoom");
        preview
            .PageDisplayWidth.Should()
            .Be(double.NaN, "a fitted page takes the size the surface gives it");

        preview.ToggleFitToWindowCommand.Execute(null);

        preview.IsFitToWindow.Should().BeFalse();
        preview
            .PageDisplayWidth.Should()
            .BeApproximately(110d, 0.01d, "the page is drawn at its own size, 110 pixels at 96 dpi");
        preview.PageDisplayHeight.Should().BeApproximately(85d, 0.01d);
    }

    [Fact]
    public void ZoomPercent_ShouldScaleThePageAndLeaveFitToWindow_WhenTheSliderMoves()
    {
        var preview = CreatePreview();

        preview.ZoomPercent = 200;

        preview.IsFitToWindow.Should().BeFalse("choosing a zoom says how big the page should be");
        preview.PageDisplayWidth.Should().BeApproximately(220d, 0.01d);
        preview.PageDisplayHeight.Should().BeApproximately(170d, 0.01d);
        preview.ZoomPercentText.Should().Be("200%");
    }

    [Fact]
    public void Constructor_ShouldOpenOnTheSavedOrientationAndColour_WhenASetupExists()
    {
        var preview = CreatePreview(setup: new Model_PrintSetup { Landscape = false });

        preview.Landscape.Should().BeFalse();
        preview.Grayscale.Should().BeFalse();
        preview.SummaryText.Should().Contain("portrait");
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
    public async Task PrintAsync_ShouldCompleteAsPrintedAndKeepTheChosenSetup_WhenTheOperatorPrints()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var preview = CreatePreview(settings: settings);

        preview.Landscape = false;
        await preview.PrintAsync();

        (await preview.Completion).Should().BeTrue();
        preview.WasPrinted.Should().BeTrue();
        settings.Verify(
            store =>
                store.SaveAsync(
                    PrintTypeCatalog.NormalLabelsKey,
                    It.Is<Model_PrintSetup>(setup => setup.Landscape == false)
                ),
            Times.Once
        );
    }

    [Fact]
    public void SummaryText_ShouldNameThePrinterAndTheCount_WhenThePreviewOpens()
    {
        CreatePreview()
            .SummaryText.Should()
            .Be("3 pages · Receiving Printer · Letter · landscape · 1 copy");
    }

    [Fact]
    public void DestinationText_ShouldNameThePrinterPaperOrientationAndCopies_WhenThePreviewOpens()
    {
        var preview = CreatePreview();

        preview
            .DestinationText.Should()
            .Be("Receiving Printer · Letter · Landscape · 1 copy");
        preview.VersionText.Should().BeEmpty("the caller did not say which build this is");
    }

    [Fact]
    public void VersionText_ShouldStateTheBuild_WhenTheCallerSuppliesTheVersion()
    {
        var preview = new ViewModel_Shared_PrintPreview(
            (Image[])[new Bitmap(110, 85)],
            new Model_PrintDocument(Enum_PrintDocumentKind.Label, "Receiving labels", PrintTypeCatalog.NormalLabelsKey, Pages: (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_LabelLayout[])[]),
            new Model_PrintSetup { PrinterName = "Receiving Printer", PaperName = "Letter" },
            applicationVersion: "6.0.0"
        );

        preview.VersionText.Should().Be("ver 6.0.0");
    }

    [Fact]
    public void Constructor_ShouldOpenOnTheSavedPrinter_WhenTheMachineStillListsIt()
    {
        var preview = CreatePreview(
            printers: (string[])["Label A", "Receiving Printer"],
            setup: new Model_PrintSetup { PrinterName = "Receiving Printer", PaperName = "Letter" }
        );

        preview.PrinterNames.Should().Equal("Label A", "Receiving Printer");
        preview.SelectedPrinter.Should().Be("Receiving Printer");
    }

    [Fact]
    public void Constructor_ShouldNotOfferAPrinterTheMachineNoLongerHas_WhenOneIsSaved()
    {
        var preview = CreatePreview(
            printers: (string[])["Label A", "Label B"],
            setup: new Model_PrintSetup { PrinterName = "Retired Printer", PaperName = "Letter" }
        );

        preview.PrinterNames.Should().Contain(preview.SelectedPrinter);
        preview.SelectedPrinter.Should().NotBe("Retired Printer");
    }

    [Fact]
    public void SelectedPrinter_ShouldFollowTheChoiceIntoTheSummary_WhenAnotherIsPicked()
    {
        var preview = CreatePreview(printers: (string[])["Label A", "Label B"]);

        preview.SelectedPrinter = "Label B";

        preview.SummaryText.Should().Contain("Label B");
    }

    [Fact]
    public async Task PrintAsync_ShouldKeepGreyscaleWithTheSetup_WhenTheOperatorChoseIt()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var preview = CreatePreview(settings: settings);

        var colourPage = preview.CurrentPageImage;

        preview.Grayscale = true;

        preview.CurrentPageImage.Should().NotBeSameAs(colourPage);

        await preview.PrintAsync();

        settings.Verify(
            store =>
                store.SaveAsync(
                    PrintTypeCatalog.NormalLabelsKey,
                    It.Is<Model_PrintSetup>(setup => setup.Grayscale)
                ),
            Times.Once
        );
    }

    [Fact]
    public void RangeKindIndex_ShouldCarryTheShownPageIntoTheSpan_WhenThisPageIsChosen()
    {
        var preview = CreatePreview(pageCount: 4);

        preview.RangeKindIndex.Should().Be((int)Enum_PrintPageRangeKind.All);
        preview.IsCustomRange.Should().BeFalse();

        preview.GoToNextCommand.Execute(null);
        preview.RangeKindIndex = (int)Enum_PrintPageRangeKind.Current;

        preview.PageRange.FirstPage.Should().Be(2);
        preview.PageRange.LastPage.Should().Be(2);

        preview.RangeKindIndex = (int)Enum_PrintPageRangeKind.Custom;

        preview.IsCustomRange.Should().BeTrue();
        preview.PageRange.FirstPage.Should().Be(2);
    }

    [Fact]
    public async Task ShowPrintSetup_ShouldAdoptWhatTheDialogLeft_WhenTheOperatorAccepted()
    {
        var setup = new Model_PrintSetup { PrinterName = "Label A", PaperName = "Letter" };
        var preview = CreatePreview(printers: (string[])["Label A", "Label B"], setup: setup);

        preview.RequestPrintSetup = () =>
        {
            setup.PrinterName = "Label B";
            setup.Landscape = false;

            return Task.FromResult(true);
        };

        await preview.ShowPrintSetupCommand.ExecuteAsync(null);

        preview.SelectedPrinter.Should().Be("Label B");
        preview.Landscape.Should().BeFalse();
        preview.SummaryText.Should().Contain("Label B");
    }

    [Fact]
    public void Grayscale_ShouldKeepThePagesSize_WhenTheOperatorTurnsGreyscaleOn()
    {
        // The grey copy is a fresh bitmap. A fresh bitmap is 96 dpi, and the window turns a page's pixels
        // back into the sheet's size by dividing by its resolution, so a copy that lost the page's
        // resolution was drawn a third larger than the sheet and its bottom fell out of the view.
        var preview = CreatePreview();
        var pageSize = new SizeF(preview.Pages[0].Width, preview.Pages[0].Height);

        preview.ToggleFitToWindowCommand.Execute(null);
        var widthBefore = preview.PageDisplayWidth;
        var heightBefore = preview.PageDisplayHeight;

        preview.Grayscale = true;

        preview.CurrentPageImage.Should().NotBeNull();
        preview.CurrentPageImage!.HorizontalResolution.Should().Be(96f);
        new SizeF(preview.CurrentPageImage.Width, preview.CurrentPageImage.Height)
            .Should()
            .Be(pageSize);
        preview.PageDisplayWidth.Should().Be(widthBefore);
        preview.PageDisplayHeight.Should().Be(heightBefore);
    }

    internal static ViewModel_Shared_PrintPreview CreatePreview(
        int pageCount = 3,
        Model_PrintSetup? setup = null,
        Mock<IService_SharedPrintSettings>? settings = null,
        IReadOnlyList<string>? printers = null,
        string printTypeKey = PrintTypeCatalog.NormalLabelsKey,
        IReadOnlyList<Model_PrintBlock>? blocks = null,
        string? printerRefusal = null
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
            setup ?? new Model_PrintSetup { PrinterName = "Receiving Printer", PaperName = "Letter", Landscape = true },
            settings?.Object,
            printers,
            printerRefusal: printerRefusal
        );
    }
}
