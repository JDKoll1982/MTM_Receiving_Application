using System;
using System.Collections.Generic;
using FluentAssertions;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.ViewModels;

public sealed class ViewModel_LabelPrinting_DocumentDialogsTests
{
    [Fact]
    public void EndOfDayDialog_ShouldReturnFalseAndMessage_WhenNoAreaIsTicked()
    {
        var viewModel = new ViewModel_LabelPrinting_EndOfDayReportDialog
        {
            IncludeReceiving = false,
            IncludeDunnage = false,
            IncludeVolvo = false,
        };

        viewModel.Validate().Should().BeFalse();
        viewModel.ValidationMessage.Should().Contain("at least one area");
    }

    [Fact]
    public void EndOfDayDialog_ShouldBuildInput_WhenDatesAndAreasAreValid()
    {
        var start = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var end = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero);
        var viewModel = new ViewModel_LabelPrinting_EndOfDayReportDialog();
        viewModel.SetStartDate(start);
        viewModel.SetEndDate(end);
        viewModel.IncludeVolvo = false;

        var input = viewModel.BuildInput();

        viewModel.Validate().Should().BeTrue();
        input.StartDate.Should().Be(start);
        input.EndDate.Should().Be(end);
        input.IncludeReceiving.Should().BeTrue();
        input.IncludeVolvo.Should().BeFalse();
    }

    [Fact]
    public void DeliveryScheduleDialog_ShouldReturnFalse_WhenNearFillPercentageIsInvalid()
    {
        var viewModel = new ViewModel_LabelPrinting_DeliveryScheduleDialog
        {
            ShowNearFilled = true,
            NearFillPctText = "TEST-BAD",
        };

        viewModel.Validate().Should().BeFalse();
        viewModel.ValidationMessage.Should().Contain("percentage");
    }

    [Fact]
    public void ReceivingAnalyticsDialog_ShouldMapMonthPeriodAndIncomingMode_WhenIndexesSet()
    {
        var viewModel = new ViewModel_LabelPrinting_ReceivingAnalyticsDialog
        {
            SelectedViewModeIndex = 1,
            SelectedPeriodIndex = 2,
        };

        var input = viewModel.BuildInput();

        input.IsIncoming.Should().BeTrue();
        input.Period.Should().Be("Month");
        viewModel.Validate().Should().BeTrue();
    }

    [Fact]
    public void PartDossierDialog_ShouldExposeRangeMode_WhenRangeModeSelected()
    {
        var viewModel = new ViewModel_LabelPrinting_PartDossierDialog
        {
            SearchModeIndex = 2,
        };

        viewModel.IsRangeMode.Should().BeTrue();
        viewModel.IsSingleSearchMode.Should().BeFalse();
        viewModel.Validate().Should().BeFalse();
        viewModel.BuildInput().SearchMode.Should().Be(
            Enum_PrintLabels_PartDossierSearchMode.LocationRange
        );
    }

    [Fact]
    public void TransactionSheetDialog_ShouldReturnFalse_WhenReceiptRangeIsBackwards()
    {
        var viewModel = new ViewModel_LabelPrinting_TransactionSheetDialog
        {
            RangeStart = "TEST-START",
            RangeStop = "TEST-STOP",
        };
        viewModel.SetReceiptStart(new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero));
        viewModel.SetReceiptEnd(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

        viewModel.Validate().Should().BeFalse();
        viewModel.ValidationMessage.Should().Contain("receipt start date");
    }

    [Fact]
    public void HeatLotDialog_ShouldSendNullDatesAndPart_WhenEverythingIsBlank()
    {
        var viewModel = new ViewModel_LabelPrinting_HeatLotReportDialog(
            (string[])["TEST-PART"]
        );

        var input = viewModel.BuildInput();

        input.SearchText.Should().BeEmpty();
        input.PartId.Should().BeNull();
        input.FromDate.Should().BeNull();
        input.ToDate.Should().BeNull();
    }

    [Fact]
    public void HeatLotDialog_ShouldSendDatesAndPart_WhenDateRangeAndPartAreChosen()
    {
        var viewModel = new ViewModel_LabelPrinting_HeatLotReportDialog(
            (string[])["TEST-PART"]
        );
        viewModel.UseDateRange = true;
        viewModel.SelectedPartOption = "TEST-PART";
        viewModel.SetFromDate(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        viewModel.SetToDate(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero));

        var input = viewModel.BuildInput();

        input.PartId.Should().Be("TEST-PART");
        input.FromDate.Should().NotBeNull();
        input.ToDate.Should().NotBeNull();
    }

    [Fact]
    public void NonInventoriedBookDialog_ShouldCollectSelectedParts_WhenEntriesAreTicked()
    {
        var groups = CreateBookGroups();

        var viewModel = new ViewModel_LabelPrinting_NonInventoriedBookDialog(groups);
        groups[0].Entries[0].IsSelected = true;

        var input = viewModel.BuildInput();

        input.SelectedPartIds.Should().Contain("TEST-PART-A");
        input.SelectedPartIds.Should().NotContain("TEST-PART-B");
        viewModel.Validate().Should().BeTrue();
    }

    [Fact]
    public void NonInventoriedBookDialog_ShouldFilterEntries_WhenSearchTextChanges()
    {
        var groups = CreateBookGroups();
        var viewModel = new ViewModel_LabelPrinting_NonInventoriedBookDialog(groups);

        viewModel.SearchText = "PART-B";

        viewModel.VisibleEntries.Should().HaveCount(1);
        viewModel.VisibleEntries[0].PartId.Should().Be("TEST-PART-B");
    }

    private static List<Model_Tool_DunnageBook_TypeGroup> CreateBookGroups()
    {
        var group = new Model_Tool_DunnageBook_TypeGroup
        {
            TypeId = 1,
            TypeName = "TEST-TYPE",
        };
        group.Entries.Add(
            new Model_Tool_DunnageBook_Entry(
                new Model_DunnagePart
                {
                    PartId = "TEST-PART-A",
                    TypeId = 1,
                    DunnageTypeName = "TEST-TYPE",
                }
            )
        );
        group.Entries.Add(
            new Model_Tool_DunnageBook_Entry(
                new Model_DunnagePart
                {
                    PartId = "TEST-PART-B",
                    TypeId = 1,
                    DunnageTypeName = "TEST-TYPE",
                }
            )
        );

        return new List<Model_Tool_DunnageBook_TypeGroup> { group };
    }
}
