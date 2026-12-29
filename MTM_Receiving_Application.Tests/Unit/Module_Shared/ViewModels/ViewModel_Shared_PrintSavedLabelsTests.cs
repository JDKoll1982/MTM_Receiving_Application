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
        viewModel.SavedRowsText.Should().Be("1 of 2 saved row(s)");

        viewModel.SearchText = string.Empty;

        viewModel.Rows.Should().HaveCount(2);
        viewModel.SavedRowsText.Should().Be("2 saved row(s)");
    }

    [Fact]
    public async Task Rows_ShouldFindARowByAColumnTheTableDoesNotShow_WhenThatIsWhatIsTyped()
    {
        // The heat/lot and the part description have no column of their own, so a handler who knows either
        // one reaches the row here or not at all.
        var viewModel = await CreateViewModelAsync(
            Row("1", heatLotNumber: "NR1735", partDescription: "Coil, .375 X 10.394"),
            Row("2", heatLotNumber: "2607011-8", partDescription: "Washer, Plain FOR VITS")
        );

        viewModel.SearchText = "NR1735";

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].Row.SourceRowId.Should().Be("1");

        viewModel.SearchText = "plain for vits";

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].Row.SourceRowId.Should().Be("2");
    }

    [Fact]
    public async Task Rows_ShouldFindARowByVendorName_WhenPartOfTheVendorIsTyped()
    {
        var viewModel = await CreateViewModelAsync(
            Row("1", vendorName: "Facil North America Inc"),
            Row("2", vendorName: "Nucor Steel")
        );

        viewModel.SearchText = "facil";

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].Row.SourceRowId.Should().Be("1");
        viewModel.Rows[0].VendorName.Should().Be("Facil North America Inc");

        viewModel.SearchText = "north amer";

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].Row.SourceRowId.Should().Be("1");

        viewModel.SearchText = "steel";

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].Row.SourceRowId.Should().Be("2");
    }

    [Fact]
    public async Task SelectedTotalText_ShouldSumTheTickedQuantities_WhenRowsAreTicked()
    {
        var viewModel = await CreateViewModelAsync(
            Row("1", quantity: 10m),
            Row("2", quantity: 2.5m),
            Row("3", quantity: 100m)
        );

        viewModel.SelectedQuantityTotal.Should().Be(0m);
        viewModel.SelectedTotalText.Should().Be("Grand total: 0");

        viewModel.Rows[0].IsSelected = true;
        viewModel.Rows[1].IsSelected = true;

        viewModel.SelectedQuantityTotal.Should().Be(12.5m);
        viewModel.SelectedTotalText.Should().Be("Grand total: 12.5");

        viewModel.Rows[1].IsSelected = false;

        viewModel.SelectedQuantityTotal.Should().Be(10m);
        viewModel.SelectedTotalText.Should().Be("Grand total: 10");
    }

    [Fact]
    public async Task GroupHeaderCheckBox_ShouldReportAllOrNone_WhenRowsAreTicked()
    {
        var savedAt = new DateTime(2026, 12, 16, 8, 15, 0);
        var viewModel = await CreateViewModelAsync(
            Row("1", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: savedAt),
            Row("2", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: savedAt)
        );

        var group = viewModel.Groups.Should().ContainSingle().Subject;

        group.IsSelectionChecked.Should().BeFalse();
        group.SelectionStateDescription.Should().Be("No rows selected");

        viewModel.Rows[0].IsSelected = true;

        group.IsSelectionChecked.Should().BeFalse();
        group.SelectionStateDescription.Should().Be("Some rows selected");
        group.SelectionToggleText.Should().Be("Select all", "a partial panel is completed by one click");

        viewModel.Rows[1].IsSelected = true;

        group.IsSelectionChecked.Should().BeTrue();
        group.SelectionStateDescription.Should().Be("All rows selected");

        group.SelectionToggleText.Should().Be("Select none");
        group.ToggleSelectionCommand.Execute(null);

        group.IsSelectionChecked.Should().BeFalse();
        group.SelectionToggleText.Should().Be("Select all");

        group.ToggleSelectionCommand.Execute(null);

        group.IsSelectionChecked.Should().BeTrue();
        group.SelectionToggleText.Should().Be("Select none");
    }

    [Fact]
    public async Task GroupHeaderCheckBox_ShouldToggleAllAndNone_WhenTheCheckBoxSelectionChanges()
    {
        var savedAt = new DateTime(2026, 12, 16, 8, 15, 0);
        var viewModel = await CreateViewModelAsync(
            Row("1", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: savedAt),
            Row("2", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: savedAt)
        );

        var group = viewModel.Groups.Should().ContainSingle().Subject;
        group.IsSelectionChecked.Should().BeFalse();

        var raised = new List<string?>();
        group.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        group.IsSelectionChecked = true;

        viewModel.Rows.Should().OnlyContain(row => row.IsSelected);
        group.IsSelectionChecked.Should().BeTrue();

        // One notification for the finished state, never one per row: an intermediate notification
        // makes x:Bind's two-way write-back re-enter the setter with a half-applied value.
        raised
            .Should()
            .Equal(
                nameof(Model_PrintSavedLabelGroupViewModel.IsSelectionChecked),
                nameof(Model_PrintSavedLabelGroupViewModel.SelectionStateDescription),
                nameof(Model_PrintSavedLabelGroupViewModel.SelectionToggleText)
            );

        group.IsSelectionChecked = false;

        viewModel.Rows.Should().OnlyContain(row => !row.IsSelected);
        group.IsSelectionChecked.Should().BeFalse();

        viewModel.Rows[0].IsSelected = true;
        group.IsSelectionChecked.Should().BeFalse();

        // x:Bind's two-way listener writes every target change back, including the binding's own
        // update; a write-back that already matches the rows must not flip them again.
        group.IsSelectionChecked = false;
        viewModel.Rows[0].IsSelected.Should().BeTrue();

        // Clicking a partly selected panel shows checked, which selects every row.
        group.IsSelectionChecked = true;

        viewModel.Rows.Should().OnlyContain(row => row.IsSelected);
        group.IsSelectionChecked.Should().BeTrue();

        group.IsSelectionChecked = true;
        viewModel.Rows.Should().OnlyContain(row => row.IsSelected);
    }

    [Fact]
    public async Task GroupHeaderCheckBox_ShouldNotReenterTheSetter_WhenTheTwoWayBindingWritesTheCheckedValueBack()
    {
        var savedAt = new DateTime(2026, 12, 16, 8, 15, 0);
        var viewModel = await CreateViewModelAsync(
            Row("1", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: savedAt),
            Row("2", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: savedAt)
        );

        var group = viewModel.Groups.Should().ContainSingle().Subject;

        // x:Bind's two-way listener writes every IsChecked change back into the property, including
        // the change the binding itself made from a notification.
        group.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(Model_PrintSavedLabelGroupViewModel.IsSelectionChecked))
            {
                group.IsSelectionChecked = group.IsSelectionChecked;
            }
        };

        group.IsSelectionChecked = true;

        viewModel.Rows.Should().OnlyContain(row => row.IsSelected);
        group.IsSelectionChecked.Should().BeTrue();

        group.IsSelectionChecked = false;

        viewModel.Rows.Should().OnlyContain(row => !row.IsSelected);
        group.IsSelectionChecked.Should().BeFalse();
    }

    [Fact]
    public async Task Rows_ShouldFindARowByItsQuantityOrDate_WhenThoseAreTyped()
    {
        var viewModel = await CreateViewModelAsync(
            Row("1", quantity: 9573m, workDate: new DateOnly(2026, 12, 9)),
            Row("2", quantity: 7775m, workDate: new DateOnly(2026, 12, 8))
        );

        viewModel.SearchText = "9573";

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].Row.SourceRowId.Should().Be("1");

        viewModel.SearchText = "12/08/2026";

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].Row.SourceRowId.Should().Be("2");
    }

    [Fact]
    public async Task Rows_ShouldSortByTheColumn_WhenAHeadingIsChosen()
    {
        var viewModel = await CreateViewModelAsync(
            Row("1", partId: "ZZZ-PART"),
            Row("2", partId: "AAA-PART")
        );

        viewModel.SortBy(ViewModel_Shared_PrintSavedLabels.PartColumnKey, ascending: true);

        viewModel.Rows.Select(row => row.PartId).Should().Equal("AAA-PART", "ZZZ-PART");

        // The same heading again reverses the order.
        viewModel.SortBy(ViewModel_Shared_PrintSavedLabels.PartColumnKey, ascending: false);

        viewModel.Rows.Select(row => row.PartId).Should().Equal("ZZZ-PART", "AAA-PART");
    }

    [Fact]
    public async Task Rows_ShouldCompareLabelNumbersAsNumbers_WhenTheyAreNumeric()
    {
        var viewModel = await CreateViewModelAsync(Row("10"), Row("2"));

        viewModel.SortBy(ViewModel_Shared_PrintSavedLabels.LabelColumnKey, ascending: true);

        viewModel.Rows.Select(row => row.LabelNumber).Should().Equal("2", "10");
    }

    [Fact]
    public async Task Rows_ShouldKeepTheModulesOrder_WhenNoHeadingHasBeenChosen()
    {
        var viewModel = await CreateViewModelAsync(Row("3"), Row("1"), Row("2"));

        viewModel.Rows.Select(row => row.LabelNumber).Should().Equal("3", "1", "2");
    }

    [Fact]
    public async Task InitializeAsync_ShouldGroupRowsByReceivingSequenceAndExpandTheNewestGroupOnly_WhenSeveralSequencesExist()
    {
        var older = new DateTime(2026, 12, 16, 8, 15, 0);
        var newer = new DateTime(2026, 12, 16, 8, 20, 0);
        var viewModel = await CreateViewModelAsync(
            Row("1", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: older),
            Row("2", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: older),
            Row("3", partId: "MMC0000761", groupKey: "MMC0000761|2", groupTimestamp: newer),
            Row("4", partId: "MMC0000761", groupKey: "MMC0000761|2", groupTimestamp: newer)
        );

        viewModel.Groups.Should().HaveCount(2);
        viewModel.Groups[0].Rows.Select(row => row.LabelNumber).Should().Equal("1", "2");
        viewModel.Groups[0].IsExpanded.Should().BeFalse();
        viewModel.Groups[0].Title.Should().Contain("MMC0000565");
        viewModel.Groups[1].Rows.Select(row => row.LabelNumber).Should().Equal("3", "4");
        viewModel.Groups[1].IsExpanded.Should().BeTrue();
        viewModel.Groups[1].Title.Should().Contain("MMC0000761");
        viewModel.Rows.Select(row => row.LabelNumber).Should().Equal("1", "2", "3", "4");
    }

    [Fact]
    public async Task InitializeAsync_ShouldSplitTheGroupHeadingIntoTableColumns_WhenRowsShareASaveTime()
    {
        var savedAt = new DateTime(2026, 12, 29, 13, 17, 0);
        var viewModel = await CreateViewModelAsync(
            Row("1", partId: "MMC0001025", groupKey: "MMC0001025|1", groupTimestamp: savedAt),
            Row("2", partId: "MMC0001025", groupKey: "MMC0001025|1", groupTimestamp: savedAt)
        );

        var group = viewModel.Groups.Should().ContainSingle().Subject;
        group.PartNumberText.Should().Be("MMC0001025");
        group.LabelCountText.Should().Be("2 labels");
        group.SavedDateText.Should().Be("12/29");
        group.SavedTimeText.Should().Be("1:17 PM", "the header reads on a 12-hour clock");
    }

    [Fact]
    public async Task InitializeAsync_ShouldShowPartLotsPoLabelAndPackageSummary_WhenRowsCarryReceivingDetails()
    {
        var viewModel = await CreateViewModelAsync(
            Row(
                "1",
                partId: "MMC0000565",
                heatLotNumber: "NR1735",
                quantity: 4990m,
                packageTypeName: "Coils",
                packagesPerLoad: 1,
                weightPerPackage: 4990m,
                unitOfMeasure: "LBS"
            )
        );

        var row = viewModel.Rows.Should().ContainSingle().Subject;
        row.PartId.Should().Be("MMC0000565");
        row.QuantityText.Should().Be("4990");
        row.HeatLotNumber.Should().Be("NR1735");
        row.PoNumber.Should().Be("TEST-PO");
        row.LabelNumber.Should().Be("1");
        row.PackageSummaryText.Should().Be("Coils: 1 @ 4990 LBS");
    }

    [Fact]
    public async Task InitializeAsync_ShouldSummarizeMultiplePackages_WhenTheRowHasSeveralPackages()
    {
        var viewModel = await CreateViewModelAsync(
            Row(
                "1",
                partId: "MMC0000761",
                quantity: 4990m,
                packageTypeName: "Coils",
                packagesPerLoad: 2,
                weightPerPackage: 2495m,
                unitOfMeasure: "LBS"
            )
        );

        viewModel.Rows[0].PackageSummaryText.Should().Be("Coils: 2 (~2495 LBS Each)");
    }

    [Fact]
    public async Task GroupSelectionCommands_ShouldChangeOnlyTheirGroup_WhenGlobalSelectionStillCoversEveryGroup()
    {
        var older = new DateTime(2026, 12, 16, 8, 15, 0);
        var newer = new DateTime(2026, 12, 16, 8, 20, 0);
        var viewModel = await CreateViewModelAsync(
            Row("1", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: older),
            Row("2", partId: "MMC0000565", groupKey: "MMC0000565|1", groupTimestamp: older),
            Row("3", partId: "MMC0000761", groupKey: "MMC0000761|2", groupTimestamp: newer)
        );

        viewModel.Groups[0].ToggleSelectionCommand.Execute(null);

        viewModel.Groups[0].Rows.Should().OnlyContain(row => row.IsSelected);
        viewModel.Groups[1].Rows.Should().OnlyContain(row => !row.IsSelected);
        viewModel.SelectedCount.Should().Be(2);

        viewModel.Groups[0].ToggleSelectionCommand.Execute(null);

        viewModel.Groups[0].Rows.Should().OnlyContain(row => !row.IsSelected);
        viewModel.SelectedCount.Should().Be(0);

        viewModel.SelectAllCommand.Execute(null);

        viewModel.Groups[0].Rows.Should().OnlyContain(row => row.IsSelected);
        viewModel.Groups[1].Rows.Should().OnlyContain(row => row.IsSelected);
        viewModel.SelectedCount.Should().Be(3);

        viewModel.DeselectAllCommand.Execute(null);

        viewModel.SelectedCount.Should().Be(0);
    }

    [Fact]
    public async Task ClearFiltersCommand_ShouldShowEveryRowAgain_WhenTheSearchBoxNarrowedTheList()
    {
        var viewModel = await CreateViewModelAsync(Row("1"), Row("2"));

        viewModel.SearchText = "PART-1";

        viewModel.HasActiveFilters.Should().BeTrue();
        viewModel.ClearFiltersCommand.CanExecute(null).Should().BeTrue();

        viewModel.ClearFiltersCommand.Execute(null);

        viewModel.Rows.Should().HaveCount(2);
        viewModel.SearchText.Should().BeEmpty();
        viewModel.HasActiveFilters.Should().BeFalse();
        viewModel
            .ClearFiltersCommand.CanExecute(null)
            .Should()
            .BeFalse("there is nothing left to clear");
    }

    [Fact]
    public async Task PrintNormalLabelCommand_ShouldSendOnlyTheTickedRows_WhenSomeAreSelected()
    {
        var printed = new List<Model_PrintSavedLabelRow>();
        var mini = true;

        var viewModel = await CreateViewModelAsync(
            rows: [Row("1"), Row("2"), Row("3")],
            print: (rows, isMini, owner) =>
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
    public async Task PrintNormalLabelCommand_ShouldKeepDatabaseEntryOrder_WhenTheTableIsSorted()
    {
        var printed = new List<Model_PrintSavedLabelRow>();
        var viewModel = await CreateViewModelAsync(
            rows:
            [
                Row("1", partId: "ZZZ-PART"),
                Row("2", partId: "AAA-PART"),
                Row("3", partId: "MMM-PART"),
            ],
            print: (rows, _, _) =>
            {
                printed = rows.ToList();
                return Task.FromResult(Sent());
            }
        );
        viewModel.SortBy(ViewModel_Shared_PrintSavedLabels.PartColumnKey, ascending: true);
        foreach (var row in viewModel.Rows)
        {
            row.IsSelected = true;
        }

        await viewModel.PrintNormalLabelCommand.ExecuteAsync(null);

        printed.Select(row => row.SourceRowId).Should().Equal("1", "2", "3");
    }

    [Fact]
    public async Task PrintMiniLabelCommand_ShouldSendTheRowsOnTheMiniature_WhenTheModuleOffersOne()
    {
        var mini = false;

        var viewModel = await CreateViewModelAsync(
            rows: [Row("1")],
            print: (rows, isMini, owner) =>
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
            print: (rows, isMini, owner) =>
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
            _ => Task.FromResult<IReadOnlyList<Model_PrintSavedLabelRow>>((Model_PrintSavedLabelRow[])[Row("1")]),
            (rows, isMini, owner) => Task.FromResult(Sent())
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

    [Fact]
    public async Task PrintAsync_ShouldCloseTheWindow_WhenCloseAfterPrintingIsOnAndTheJobWasSent()
    {
        var viewModel = await CreateViewModelAsync(
            [Row("1")],
            (chosen, isMini, owner) => Task.FromResult(Sent())
        );

        viewModel.Rows[0].IsSelected = true;
        viewModel.CloseAfterPrinting = true;

        await viewModel.PrintNormalLabelCommand.ExecuteAsync(null);

        viewModel
            .Completion.IsCompleted.Should()
            .BeTrue("the operator asked for the window to close once the labels were printed");
    }

    [Fact]
    public async Task PrintAsync_ShouldLeaveTheWindowOpen_WhenCloseAfterPrintingIsOff()
    {
        var viewModel = await CreateViewModelAsync(
            [Row("1")],
            (chosen, isMini, owner) => Task.FromResult(Sent())
        );

        viewModel.Rows[0].IsSelected = true;

        viewModel.CloseAfterPrinting.Should().BeFalse("it is an opt-in preference");

        await viewModel.PrintNormalLabelCommand.ExecuteAsync(null);

        viewModel
            .Completion.IsCompleted.Should()
            .BeFalse("the next label is usually printed from the same window");
    }

    [Fact]
    public async Task PrintAsync_ShouldLeaveTheWindowOpen_WhenThePreviewWasDismissedWithoutPrinting()
    {
        var viewModel = await CreateViewModelAsync(
            [Row("1")],
            (chosen, isMini, owner) =>
                Task.FromResult(
                    new Model_PrintJobResult
                    {
                        JobId = "job-test",
                        Outcome = Enum_PrintJobOutcome.Cancelled,
                        PrinterName = "Receiving Printer",
                    }
                )
        );

        viewModel.Rows[0].IsSelected = true;
        viewModel.CloseAfterPrinting = true;

        await viewModel.PrintNormalLabelCommand.ExecuteAsync(null);

        viewModel
            .Completion.IsCompleted.Should()
            .BeFalse("nothing was printed, so there is nothing to move on from");
    }

    [Fact]
    public async Task CloseAfterPrinting_ShouldBeKeptForTheOperator_WhenItIsTurnedOn()
    {
        var settings = new Mock<IService_SettingsCoreFacade>();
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

        // The helper's store answers "false" for both preferences, which is the unwritten default.
        var viewModel = await CreateOperatorViewModelAsync(
            rows: [Row("mine", operatorNumber: Operator)],
            showOnlyMyLabels: false,
            settings: settings
        );

        viewModel.CloseAfterPrinting.Should().BeFalse("an unwritten preference leaves the default");

        viewModel.CloseAfterPrinting = true;

        settings.Verify(
            facade =>
                facade.SetSettingAsync(
                    ViewModel_Shared_PrintSavedLabels.PreferenceCategory,
                    ViewModel_Shared_PrintSavedLabels.CloseAfterPrintingKey,
                    "true",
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
            (chosen, isMini, owner) => Task.FromResult(Sent())
        );

        return viewModel;
    }

    [Fact]
    public async Task ShowLotCodeCardsCommand_ShouldBeOffered_WhenATickedRowCarriesALotCode()
    {
        IReadOnlyList<Model_PrintSavedLabelRow>? opened = null;
        var viewModel = await CreateViewModelAsync(
            [Row("1", requiresLotCode: true), Row("2")],
            (chosen, isMini, owner) => Task.FromResult(Sent()),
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
            (chosen, isMini, owner) => Task.FromResult(Sent()),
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
            (chosen, isMini, owner) =>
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

    [Fact]
    public async Task PrintAsync_ShouldHandTheControlsOwnWindow_WhenItOpensThePreview()
    {
        var ownerSeen = IntPtr.Zero;
        var viewModel = await CreateViewModelAsync(
            [Row("1")],
            (chosen, isMini, owner) =>
            {
                ownerSeen = owner;
                return Task.FromResult(Sent());
            }
        );

        var window = new IntPtr(0x2468);
        viewModel.OwnerWindowHandle = window;
        viewModel.Rows[0].IsSelected = true;

        await viewModel.PrintNormalLabelCommand.ExecuteAsync(null);

        ownerSeen
            .Should()
            .Be(window, "the preview has to be modal over the rows, not over the page behind them");
    }

    private static async Task<ViewModel_Shared_PrintSavedLabels> CreateViewModelAsync(
        params Model_PrintSavedLabelRow[] rows
    ) => await CreateViewModelAsync(rows, (chosen, isMini, owner) => Task.FromResult(Sent()));

    private static async Task<ViewModel_Shared_PrintSavedLabels> CreateViewModelAsync(
        Model_PrintSavedLabelRow[] rows,
        Func<IReadOnlyList<Model_PrintSavedLabelRow>, bool, IntPtr, Task<Model_PrintJobResult>> print,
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
        bool requiresLotCode = false,
        string? partId = null,
        DateOnly? workDate = null,
        decimal quantity = 10m,
        string? heatLotNumber = null,
        string? partDescription = null,
        string? vendorName = null,
        string? groupKey = null,
        DateTime? groupTimestamp = null,
        string? packageTypeName = null,
        int packagesPerLoad = 0,
        decimal weightPerPackage = 0m,
        string? unitOfMeasure = null
    ) =>
        new()
        {
            SourceRowId = id,
            LabelNumber = id,
            PartId = partId ?? $"TEST-PART-{id}",
            PartDescription = partDescription ?? string.Empty,
            VendorName = vendorName ?? string.Empty,
            Quantity = quantity,
            Location = "TEST-LOC",
            PoNumber = "TEST-PO",
            HeatLotNumber = heatLotNumber ?? string.Empty,
            PackageTypeName = packageTypeName ?? string.Empty,
            PackagesPerLoad = packagesPerLoad,
            WeightPerPackage = weightPerPackage,
            UnitOfMeasure = unitOfMeasure ?? string.Empty,
            WorkDate = workDate ?? new DateOnly(2026, 12, 9),
            GroupKey = groupKey ?? string.Empty,
            GroupTimestamp = groupTimestamp,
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


