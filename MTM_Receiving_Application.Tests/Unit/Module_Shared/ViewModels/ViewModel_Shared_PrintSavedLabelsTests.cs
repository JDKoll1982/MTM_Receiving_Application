using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The one print control for labels already saved on a module's label data table: it lists the rows, sends
/// only the ticked ones, and offers the miniature label only where the module has one (FR-001, FR-056).
/// </summary>
public sealed class ViewModel_Shared_PrintSavedLabelsTests
{
    private const string Module = "Receiving";
    private const int Operator = 6229;

    [Fact]
    public async Task InitializeAsync_ShouldListTheRowsAndTickNone_WhenTheModuleHasSavedRows()
    {
        var viewModel = await CreateViewModelAsync(Row("1"), Row("2"));

        viewModel.Rows.Should().HaveCount(2);
        viewModel.SelectedCount.Should().Be(0);
        viewModel.HasRows.Should().BeTrue();
        viewModel.CanPrint.Should().BeFalse("nothing is ticked yet");
        viewModel.StatusMessage.Should().Contain("2 saved row(s)");
    }

    [Fact]
    public async Task InitializeAsync_ShouldSayThereIsNothingToPrint_WhenTheTableIsEmpty()
    {
        var viewModel = await CreateViewModelAsync();

        viewModel.Rows.Should().BeEmpty();
        viewModel.HasRows.Should().BeFalse();
        viewModel.HasNoRows.Should().BeTrue();
        viewModel.StatusMessage.Should().Be("There are no saved rows to print.");
    }

    [Fact]
    public async Task SelectAllCommand_ShouldTickEveryRowAndDeselectAllShouldClearThem_WhenBothAreUsed()
    {
        var viewModel = await CreateViewModelAsync(Row("1"), Row("2"), Row("3"));

        viewModel.SelectAllCommand.Execute(null);

        viewModel.SelectedCount.Should().Be(3);
        viewModel.CanPrint.Should().BeTrue();
        viewModel.SelectedText.Should().Be("3 selected");

        viewModel.DeselectAllCommand.Execute(null);

        viewModel.SelectedCount.Should().Be(0);
        viewModel.CanPrint.Should().BeFalse();
        viewModel.SelectedText.Should().Be("0 selected");
    }

    [Fact]
    public async Task Rows_ShouldKeepOnlyTheMatches_WhenTheOperatorSearches()
    {
        var viewModel = await CreateViewModelAsync(Row("1"), Row("2"));

        viewModel.SearchText = "PART-2";

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].Row.SourceRowId.Should().Be("2");
        viewModel.SavedRowsText.Should().Be("1 saved row(s)");

        viewModel.SearchText = string.Empty;

        viewModel.Rows.Should().HaveCount(2);
    }

    [Fact]
    public async Task PrintNormalLabelCommand_ShouldSendOnlyTheTickedRows_WhenSomeAreSelected()
    {
        var printed = new List<Model_PrintSavedLabelRow>();
        var mini = true;

        var viewModel = await CreateViewModelAsync(
            rows: [Row("1"), Row("2"), Row("3")],
            print: (rows, isMini) =>
            {
                printed = rows.ToList();
                mini = isMini;
                return Task.FromResult(Sent());
            }
        );

        viewModel.Rows[0].IsSelected = true;
        viewModel.Rows[2].IsSelected = true;

        await viewModel.PrintNormalLabelCommand.ExecuteAsync(null);

        printed.Select(row => row.SourceRowId).Should().Equal("1", "3");
        mini.Should().BeFalse();
        viewModel.WasPrinted.Should().BeTrue();
        viewModel.StatusMessage.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task PrintMiniLabelCommand_ShouldSendTheRowsOnTheMiniature_WhenTheModuleOffersOne()
    {
        var mini = false;

        var viewModel = await CreateViewModelAsync(
            rows: [Row("1")],
            print: (rows, isMini) =>
            {
                mini = isMini;
                return Task.FromResult(Sent());
            }
        );

        viewModel.Rows[0].IsSelected = true;

        await viewModel.PrintMiniLabelCommand.ExecuteAsync(null);

        mini.Should().BeTrue();
    }

    [Fact]
    public async Task PrintNormalLabelCommand_ShouldSendNothing_WhenNoRowIsTicked()
    {
        var calls = 0;

        var viewModel = await CreateViewModelAsync(
            rows: [Row("1")],
            print: (rows, isMini) =>
            {
                calls++;
                return Task.FromResult(Sent());
            }
        );

        await viewModel.PrintNormalLabelCommand.ExecuteAsync(null);

        calls.Should().Be(0);
        viewModel.StatusMessage.Should().Be("Tick at least one row to print.");
    }

    [Fact]
    public async Task OffersMiniLabel_ShouldBeFalse_WhenTheModuleHasNoMiniatureLabel()    {
        var viewModel = new ViewModel_Shared_PrintSavedLabels();

        await viewModel.InitializeAsync(
            "Volvo",
            offersMiniLabel: false,
            _ => Task.FromResult<IReadOnlyList<Model_PrintSavedLabelRow>>([Row("1")]),
            (rows, isMini) => Task.FromResult(Sent())
        );

        viewModel.OffersMiniLabel.Should().BeFalse();
        viewModel.Description.Should().Contain("Volvo");
    }

    [Fact]
    public async Task Rows_ShouldShowOnlyTheOperatorsRows_WhenTheFilterIsOn()
    {
        var viewModel = await CreateOperatorViewModelAsync(
            rows: [Row("mine", operatorNumber: Operator), Row("theirs", operatorNumber: 1234)],
            showOnlyMyLabels: true
        );

        viewModel.ShowOnlyMyLabels.Should().BeTrue();
        viewModel.Rows.Select(row => row.Row.SourceRowId).Should().Equal("mine");
        viewModel.StatusMessage.Should().Contain("1 of 2");
    }

    [Fact]
    public async Task Rows_ShouldShowEveryOperatorsRows_WhenTheFilterIsTurnedOff()
    {
        var viewModel = await CreateOperatorViewModelAsync(
            rows: [Row("mine", operatorNumber: Operator), Row("theirs", operatorNumber: 1234)],
            showOnlyMyLabels: true
        );

        viewModel.ShowOnlyMyLabels = false;

        viewModel.Rows.Select(row => row.Row.SourceRowId).Should().Equal("mine", "theirs");
    }

    [Fact]
    public async Task ShowOnlyMyLabels_ShouldBeOn_WhenNothingHasBeenStored()
    {
        var viewModel = await CreateOperatorViewModelAsync(
            rows: [Row("mine", operatorNumber: Operator)],
            showOnlyMyLabels: null
        );

        viewModel.ShowOnlyMyLabels.Should().BeTrue("showing the operator's own rows is the ordinary case");
        viewModel.CanFilterByOperator.Should().BeTrue();
    }

    [Fact]
    public async Task ShowOnlyMyLabels_ShouldOpenOnTheStoredValue_WhenOneHasBeenKept()
    {
        var viewModel = await CreateOperatorViewModelAsync(
            rows: [Row("mine", operatorNumber: Operator)],
            showOnlyMyLabels: false
        );

        viewModel.ShowOnlyMyLabels.Should().BeFalse();
    }

    [Fact]
    public async Task ShowOnlyMyLabels_ShouldBeKeptForTheOperator_WhenItIsTurnedOff()
    {
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_SettingsValue { Value = "true" }));
        settings
            .Setup(facade =>
                facade.SetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var viewModel = await CreateOperatorViewModelAsync(
            rows: [Row("mine", operatorNumber: Operator)],
            showOnlyMyLabels: true,
            settings: settings
        );

        viewModel.ShowOnlyMyLabels = false;

        settings.Verify(
            facade =>
                facade.SetSettingAsync(
                    ViewModel_Shared_PrintSavedLabels.PreferenceCategory,
                    ViewModel_Shared_PrintSavedLabels.CurrentOperatorOnlyKey,
                    "false",
                    Operator
                ),
            Times.Once
        );
    }

    private static async Task<ViewModel_Shared_PrintSavedLabels> CreateOperatorViewModelAsync(
        Model_PrintSavedLabelRow[] rows,
        bool? showOnlyMyLabels,
        Mock<IService_SettingsCoreFacade>? settings = null
    )
    {
        var facade = settings ?? new Mock<IService_SettingsCoreFacade>();
        facade
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_SettingsValue
                    {
                        Value = showOnlyMyLabels is null
                            ? string.Empty
                            : showOnlyMyLabels.Value ? "true" : "false",
                    }
                )
            );

        var session = new Mock<IService_UserSessionManager>();
        session
            .SetupGet(manager => manager.CurrentSession)
            .Returns(new Model_UserSession { User = new Model_User { EmployeeNumber = Operator } });

        var viewModel = new ViewModel_Shared_PrintSavedLabels(facade.Object, session.Object);

        await viewModel.InitializeAsync(
            Module,
            offersMiniLabel: true,
            cancellationToken => Task.FromResult<IReadOnlyList<Model_PrintSavedLabelRow>>(rows),
            (chosen, isMini) => Task.FromResult(Sent())
        );

        return viewModel;
    }

    [Fact]
    public async Task ShowLotCodeCardsCommand_ShouldBeOffered_WhenATickedRowCarriesALotCode()
    {
        IReadOnlyList<Model_PrintSavedLabelRow>? opened = null;
        var viewModel = await CreateViewModelAsync(
            [Row("1", requiresLotCode: true), Row("2")],
            (chosen, isMini) => Task.FromResult(Sent()),
            rows =>
            {
                opened = rows;
                return Task.CompletedTask;
            }
        );

        viewModel.ShowsLotCodeCards.Should().BeFalse("nothing is ticked yet");

        viewModel.Rows[0].IsSelected = true;

        viewModel.ShowsLotCodeCards.Should().BeTrue();
        viewModel.CanShowLotCodeCards.Should().BeTrue();
        viewModel.LotCodeCardsVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Visible);

        viewModel.ShowLotCodeCardsCommand.Execute(null);

        opened.Should().ContainSingle();
        opened![0].SourceRowId.Should().Be("1");
    }

    [Fact]
    public async Task ShowLotCodeCardsCommand_ShouldStayHidden_WhenTheTickedRowsNeedNoCard()
    {
        var viewModel = await CreateViewModelAsync(
            [Row("1"), Row("2")],
            (chosen, isMini) => Task.FromResult(Sent()),
            _ => Task.CompletedTask
        );

        viewModel.Rows[0].IsSelected = true;

        viewModel.ShowsLotCodeCards.Should().BeFalse("neither row carries a lot code");
        viewModel.LotCodeCardsVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Collapsed);
    }

    [Fact]
    public async Task PrintAsync_ShouldSayWhatItIsPreparing_WhenAPrintIsUnderWay()
    {
        var busyWhilePrinting = false;
        var saidWhatItWasDoing = false;
        ViewModel_Shared_PrintSavedLabels? printing = null;

        var viewModel = await CreateViewModelAsync(
            [Row("1")],
            (chosen, isMini) =>
            {
                busyWhilePrinting = printing!.IsBusy;
                saidWhatItWasDoing = printing.BusyText.Contains("Preparing", StringComparison.Ordinal);

                return Task.FromResult(Sent());
            }
        );

        printing = viewModel;
        viewModel.Rows[0].IsSelected = true;

        await viewModel.PrintNormalLabelCommand.ExecuteAsync(null);

        busyWhilePrinting.Should().BeTrue("the work runs with the control busy, which is what shows the bar");
        saidWhatItWasDoing.Should().BeTrue("the bar says what is being prepared");
        viewModel.IsBusy.Should().BeFalse("the bar goes once the job has been answered");
    }

    private static async Task<ViewModel_Shared_PrintSavedLabels> CreateViewModelAsync(
        params Model_PrintSavedLabelRow[] rows
    ) => await CreateViewModelAsync(rows, (chosen, isMini) => Task.FromResult(Sent()));

    private static async Task<ViewModel_Shared_PrintSavedLabels> CreateViewModelAsync(
        Model_PrintSavedLabelRow[] rows,
        Func<IReadOnlyList<Model_PrintSavedLabelRow>, bool, Task<Model_PrintJobResult>> print,
        Func<IReadOnlyList<Model_PrintSavedLabelRow>, Task>? showLotCodeCards = null
    )
    {
        var viewModel = new ViewModel_Shared_PrintSavedLabels();

        await viewModel.InitializeAsync(
            Module,
            offersMiniLabel: true,
            cancellationToken => Task.FromResult<IReadOnlyList<Model_PrintSavedLabelRow>>(rows),
            print,
            showLotCodeCards
        );

        return viewModel;
    }

    private static Model_PrintSavedLabelRow Row(
        string id,
        int operatorNumber = Operator,
        bool requiresLotCode = false
    ) =>
        new()
        {
            SourceRowId = id,
            LabelNumber = id,
            PartId = $"TEST-PART-{id}",
            Quantity = 10m,
            Location = "TEST-LOC",
            PoNumber = "TEST-PO",
            WorkDate = new DateOnly(2026, 12, 9),
            OperatorEmployeeNumber = operatorNumber,
            RequiresLotCode = requiresLotCode,
        };

    private static Model_PrintJobResult Sent() =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrinterName = "Receiving Printer",
        };
}
