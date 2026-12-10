using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The print control opens a window instead of a flyout, and the window is a shell: it shows the page the
/// requester prints from, the pages its own choices are about, and the setup the job will use. Nothing it
/// holds may reach back into the page that asked for the print.
/// </summary>
public sealed class ViewModel_Shared_PrintWindowTests
{
    [Fact]
    public void Window_ShouldOpenOnTheLabelsPage_WhenTheSurfacePrintsLabels()
    {
        var window = new ViewModel_Shared_PrintWindow(PrintControlTestDoubles.CreateControl());

        window.Pages.Select(page => page.Kind)
            .Should()
            .Equal(Enum_PrintWindowPage.Labels, Enum_PrintWindowPage.Settings);
        window.SelectedPageViewModel.Should().BeOfType<ViewModel_Shared_PrintWindowPageLabels>();
    }

    [Fact]
    public void Window_ShouldOpenOnTheDocumentPage_WhenTheSurfacePrintsATableDocument()
    {
        var control = new ViewModel_Shared_PrintControl(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This board",
            scopeCount: 4
        );

        var window = new ViewModel_Shared_PrintWindow(control);

        window.Pages[0].Kind.Should().Be(Enum_PrintWindowPage.Document);
        window.SelectedPageViewModel.Should().BeOfType<ViewModel_Shared_PrintWindowPageDocument>();
    }

    [Fact]
    public void Window_ShouldOpenOnTheCardsPage_WhenTheSurfaceSaysItPrintsCards()
    {
        var control = new ViewModel_Shared_PrintControl(
            PrintTypeCatalog.NormalLabelsKey,
            "This card run",
            scopeCount: 6,
            requesterPage: Enum_PrintWindowPage.Cards
        );

        var window = new ViewModel_Shared_PrintWindow(control);

        window.Pages[0].Kind.Should().Be(Enum_PrintWindowPage.Cards);
        window.SelectedPageViewModel.Should().BeOfType<ViewModel_Shared_PrintWindowPageCards>();
    }

    [Fact]
    public void Window_ShouldOfferTheMiniLabelPage_WhenASurfaceChoiceIsAboutMiniLabels()
    {
        var control = PrintControlTestDoubles.CreateControl(
            surfaceItems: [MiniLabelChoice(), MasterLabelChoice()]
        );

        control.WindowPages.Select(page => page.Kind)
            .Should()
            .Equal(
                Enum_PrintWindowPage.Labels,
                Enum_PrintWindowPage.MiniLabels,
                Enum_PrintWindowPage.Settings
            );

        var window = new ViewModel_Shared_PrintWindow(control);

        window
            .SelectedPageViewModel!.SecondaryActions.Select(item => item.ActionKey)
            .Should()
            .Contain(MiniLabelActionKey, "the choice is how the operator reaches the mini-label page");
    }

    [Fact]
    public async Task RunAsync_ShouldShowTheMiniLabelPage_WhenAChoiceIsAboutAnotherKindOfPrint()
    {
        var control = PrintControlTestDoubles.CreateControl(
            surfaceItems: [MiniLabelChoice(), MasterLabelChoice()]
        );
        var window = new ViewModel_Shared_PrintWindow(control);

        await window.SelectedPageViewModel!.RunAsync(MiniLabelActionKey);

        window.SelectedPage!.Kind.Should().Be(Enum_PrintWindowPage.MiniLabels);
    }

    [Fact]
    public void MiniLabelPage_ShouldPrintTheSurfaceMiniLabel_WhenTheOperatorPressesPrint()
    {
        var window = new ViewModel_Shared_PrintWindow(
            PrintControlTestDoubles.CreateControl(
                surfaceItems: [MiniLabelChoice(), MasterLabelChoice()]
            )
        );

        window.MoveTo(Enum_PrintWindowPage.MiniLabels);

        window.SelectedPageViewModel!.PrintActionKey.Should().Be(MiniLabelActionKey);
    }

    [Fact]
    public void DocumentPage_ShouldNotOfferTheSingleLabelReplacement_WhenTheJobIsATableDocument()
    {
        var window = ViewModel_Shared_PrintWindow.For(
            new ViewModel_Shared_PrintControl(
                PrintTypeCatalog.NormalPrintPaperKey,
                "This report",
                scopeCount: 1
            )
        );

        window.SelectedPageViewModel!.ShowsSingleLabelReplacement.Should().BeFalse();
    }

    [Fact]
    public async Task OpenWindowAsync_ShouldShowTheOnePrintWindow_WhenTheOperatorPressesPrint()
    {
        var launcher = new RecordingPrintWindowLauncher();
        var control = PrintControlTestDoubles.CreateControl(windowLauncher: launcher);

        await control.OpenWindowAsync();

        launcher.Controls.Should().ContainSingle().Which.Should().BeSameAs(control);
    }

    [Fact]
    public async Task Dismiss_ShouldCompleteTheWindow_WhenTheOperatorClosesIt()
    {
        var window = new ViewModel_Shared_PrintWindow(PrintControlTestDoubles.CreateControl());

        window.Dismiss();

        await window.Completion;
        window.Completion.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public void SetSurfaceItem_ShouldOfferTheCardsPage_WhenTheReceiptNeedsLotCodeCards()
    {
        var control = PrintControlTestDoubles.CreateControl();

        control.WindowPages.Select(page => page.Kind)
            .Should()
            .Equal(Enum_PrintWindowPage.Labels, Enum_PrintWindowPage.Settings);

        control.SetSurfaceItem(CardsChoice(), isOffered: true);

        control.WindowPages.Select(page => page.Kind)
            .Should()
            .Equal(
                Enum_PrintWindowPage.Labels,
                Enum_PrintWindowPage.Cards,
                Enum_PrintWindowPage.Settings
            );
    }

    [Fact]
    public void SetSurfaceItem_ShouldWithdrawTheCardsPage_WhenTheReceiptNeedsNoCard()
    {
        var control = PrintControlTestDoubles.CreateControl();
        control.SetSurfaceItem(CardsChoice(), isOffered: true);

        control.SetSurfaceItem(CardsChoice(), isOffered: false);

        control.WindowPages.Select(page => page.Kind)
            .Should()
            .Equal(Enum_PrintWindowPage.Labels, Enum_PrintWindowPage.Settings);
        control.MenuItems.Should().NotContain(item => item.ActionKey == LotCodeCardsActionKey);
    }

    [Fact]
    public void SetSurfaceItem_ShouldKeepTheFallbackLast_WhenTheCardsChoiceIsAdded()
    {
        var control = PrintControlTestDoubles.CreateControl(
            surfaceItems: [MasterLabelChoice(), LabelViewChoice()]
        );

        control.SetSurfaceItem(CardsChoice(), isOffered: true);

        control.MenuItems[^1].IsFallback.Should().BeTrue("a fallback never leads the choices");
        control
            .MenuItems.Select(item => item.ActionKey)
            .Should()
            .ContainInOrder(MasterLabelActionKey, LotCodeCardsActionKey, LabelViewActionKey);
    }

    private const string MiniLabelActionKey = "mini-receiving-label";
    private const string MasterLabelActionKey = "master-label";
    private const string LotCodeCardsActionKey = "lot-code-cards";
    private const string LabelViewActionKey = "labelview-file";

    private static Model_PrintControlItem LabelViewChoice() =>
        new(
            "Open the label file in LABELVIEW",
            LabelViewActionKey,
            IsPrimaryAction: false,
            IsFallback: true
        );

    private static Model_PrintControlItem CardsChoice() =>
        new(
            "Print Lot Code Cards",
            LotCodeCardsActionKey,
            IsPrimaryAction: false,
            OpensPage: Enum_PrintWindowPage.Cards
        );

    private static Model_PrintControlItem MiniLabelChoice() =>
        new(
            "Print Mini Label",
            MiniLabelActionKey,
            IsPrimaryAction: false,
            OpensPage: Enum_PrintWindowPage.MiniLabels
        );

    private static Model_PrintControlItem MasterLabelChoice() =>
        new("Print Master Label", MasterLabelActionKey, IsPrimaryAction: false);

    private sealed class RecordingPrintWindowLauncher : IService_SharedPrintWindowLauncher
    {
        public List<ViewModel_Shared_PrintControl> Controls { get; } = [];

        public Task ShowAsync(ViewModel_Shared_PrintControl control)
        {
            Controls.Add(control);

            return Task.CompletedTask;
        }
    }
}
