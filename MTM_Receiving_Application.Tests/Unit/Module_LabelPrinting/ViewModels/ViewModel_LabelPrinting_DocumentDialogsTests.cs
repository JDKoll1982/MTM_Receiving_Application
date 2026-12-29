using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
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
    public void HeatLotDialog_ShouldDefaultToTheLastThreeMonths_WhenTheModalOpens()
    {
        var today = DateTime.Today;
        var viewModel = new ViewModel_LabelPrinting_HeatLotReportDialog(
            (string[])["TEST-PART"]
        );

        viewModel.FromDate!.Value.Date.Should().Be(today.AddMonths(-3));
        viewModel.ToDate!.Value.Date.Should().Be(today);
        viewModel
            .DateRangeText.Should()
            .Be(
                $"{today.AddMonths(-3):MM/dd/yyyy} - {today:MM/dd/yyyy}"
            );
    }

    [Fact]
    public void HeatLotDialog_ShouldSendDefaultDateRangeAndNoPart_WhenOnlyDatesDefault()
    {
        var viewModel = new ViewModel_LabelPrinting_HeatLotReportDialog(
            (string[])["TEST-PART"]
        );

        var input = viewModel.BuildInput();

        input.SearchText.Should().BeEmpty();
        input.PartId.Should().BeNull();
        input.FromDate.Should().NotBeNull();
        input.ToDate.Should().NotBeNull();
    }

    [Fact]
    public void HeatLotDialog_ShouldSendDatesAndPart_WhenDateRangeAndPartAreChosen()
    {
        var viewModel = new ViewModel_LabelPrinting_HeatLotReportDialog(
            (string[])["TEST-PART"]
        );
        viewModel.SelectedPartOption = "TEST-PART";
        viewModel.FromDate = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        viewModel.ToDate = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero);

        var input = viewModel.BuildInput();

        input.PartId.Should().Be("TEST-PART");
        input.FromDate!.Value.Date.Should().Be(new DateTime(2026, 1, 1));
        input.ToDate!.Value.Date.Should().Be(new DateTime(2026, 1, 2));
        viewModel.DateRangeText.Should().Be("01/01/2026 - 01/02/2026");
    }

    [Fact]
    public void HeatLotDialog_ShouldSayAnyDate_WhenBothDatesAreCleared()
    {
        var viewModel = new ViewModel_LabelPrinting_HeatLotReportDialog();
        viewModel.FromDate = null;
        viewModel.ToDate = null;

        viewModel.DateRangeText.Should().Be("Any date");
        viewModel.BuildInput().FromDate.Should().BeNull();
        viewModel.BuildInput().ToDate.Should().BeNull();
        viewModel.Validate().Should().BeTrue();
    }

    [Fact]
    public void HeatLotDialog_ShouldRejectABackwardsRange_WhenFromIsAfterTo()
    {
        var viewModel = new ViewModel_LabelPrinting_HeatLotReportDialog
        {
            FromDate = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
            ToDate = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        };

        viewModel.Validate().Should().BeFalse();
        viewModel.ValidationMessage.Should().Contain("from date");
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

    [Fact]
    public void ToggleSelectAll_ShouldSelectAndClearVisibleParts_WhenButtonIsPressed()
    {
        var groups = CreateBookGroups();
        var viewModel = new ViewModel_LabelPrinting_NonInventoriedBookDialog(groups);

        viewModel.SelectAllButtonText.Should().Be("Select all");

        viewModel.ToggleSelectAllCommand.Execute(null);

        groups[0].Entries.Should().OnlyContain(entry => entry.IsSelected);
        viewModel.SelectAllButtonText.Should().Be("Deselect all");
        viewModel.BuildInput().SelectedPartIds.Should().BeEquivalentTo("TEST-PART-A", "TEST-PART-B");

        viewModel.ToggleSelectAllCommand.Execute(null);

        groups[0].Entries.Should().OnlyContain(entry => entry.IsSelected == false);
        viewModel.SelectAllButtonText.Should().Be("Select all");
        viewModel.Validate().Should().BeFalse();
    }

    [Fact]
    public void ToggleSelectAll_ShouldOnlyChangeFilteredParts_WhenSearchNarrowsTheList()
    {
        var groups = CreateBookGroups();
        var viewModel = new ViewModel_LabelPrinting_NonInventoriedBookDialog(groups);
        viewModel.SearchText = "PART-B";

        viewModel.ToggleSelectAllCommand.Execute(null);

        groups[0].Entries[0].IsSelected.Should().BeFalse();
        groups[0].Entries[1].IsSelected.Should().BeTrue();

        viewModel.ToggleSelectAllCommand.Execute(null);

        groups[0].Entries[0].IsSelected.Should().BeFalse();
        groups[0].Entries[1].IsSelected.Should().BeFalse();
    }

    [Fact]
    public void SelectAllButtonText_ShouldReflectIndividualSelections_WhenEveryVisiblePartIsTicked()
    {
        var groups = CreateBookGroups();
        var viewModel = new ViewModel_LabelPrinting_NonInventoriedBookDialog(groups);

        groups[0].Entries[0].IsSelected = true;
        viewModel.SelectAllButtonText.Should().Be("Select all");

        groups[0].Entries[1].IsSelected = true;
        viewModel.SelectAllButtonText.Should().Be("Deselect all");
    }

    [Fact]
    public void MessageLabelDialog_ShouldBuildNumberedLabels_WhenHowManyIsSet()
    {
        var viewModel = new ViewModel_LabelPrinting_MessageLabelDialog
        {
            Line1 = "TEST-MESSAGE",
            HowManyValue = 3,
            IsBoxCounted = true,
            BoxName = "TEST-BOX",
        };

        var labels = viewModel.BuildLabels();

        labels.Should().HaveCount(3);
        labels.Select(label => label.LabelNumber).Should().Equal(1, 2, 3);
        labels.Should().OnlyContain(label => label.TotalLabels == 3);
        labels.Should().OnlyContain(label => label.BoxName == "TEST-BOX");
    }

    [Fact]
    public void MessageLabelDialog_ShouldValidateAndExposeMessage_WhenBoxCountNameIsMissing()
    {
        var viewModel = new ViewModel_LabelPrinting_MessageLabelDialog
        {
            Line1 = "TEST-MESSAGE",
            IsBoxCounted = true,
            BoxName = string.Empty,
        };

        viewModel.Validate().Should().BeFalse();
        viewModel.HasValidationMessage.Should().BeTrue();
        viewModel.ValidationMessage.Should().Contain("box name");
    }

    [Fact]
    public void MessageLabelDialog_ShouldSwapTheValueHeader_WhenPurchaseOrderBottomIsSelected()
    {
        var viewModel = new ViewModel_LabelPrinting_MessageLabelDialog
        {
            BottomLabel = "PO Number",
        };

        viewModel.IsPurchaseOrderBottom.Should().BeTrue();
        viewModel.ValueHeader.Should().Be("PO Number");
        viewModel.ValuePlaceholder.Should().Contain("PO-");
        viewModel.BottomLabelOptions.Should().Equal("Attention", "PO Number");
    }

    [Fact]
    public void MessageLabelDialog_ShouldApplySendToPreset_WhenSendToIsChecked()
    {
        var viewModel = new ViewModel_LabelPrinting_MessageLabelDialog
        {
            Line1 = "TEST-ORIGINAL",
            Line2 = "TEST-SECOND",
            BottomLabel = "PO Number",
            BottomText = "PO-073464",
        };

        viewModel.IsSendToVitsDrive = true;

        viewModel.Line1.Should().Be("Send To");
        viewModel.Line2.Should().Be("Vits Drive");
        viewModel.BottomLabel.Should().Be("Attention");
        viewModel.CanEditMessage.Should().BeFalse();
        viewModel.IsPurchaseOrderBottom.Should().BeFalse();
        viewModel.BottomText.Should().BeEmpty("the operator can still type who it is for");

        viewModel.BottomText = "TEST-PERSON";
        var label = viewModel.BuildLabels()[0];
        label.Line1.Should().Be("Send To");
        label.Line2.Should().Be("Vits Drive");
        label.BottomLabel.Should().Be("Attention");
        label.BottomText.Should().Be("TEST-PERSON");
    }

    [Fact]
    public void MessageLabelDialog_ShouldRestoreFields_WhenSendToIsUnchecked()
    {
        var viewModel = new ViewModel_LabelPrinting_MessageLabelDialog
        {
            Line1 = "TEST-ORIGINAL",
            Line2 = "TEST-SECOND",
            BottomLabel = "Attention",
            BottomText = "TEST-ORIGINAL-ATTENTION",
        };

        viewModel.IsSendToVitsDrive = true;
        viewModel.BottomText = "TEST-NEW-PERSON";
        viewModel.IsSendToVitsDrive = false;

        viewModel.Line1.Should().Be("TEST-ORIGINAL");
        viewModel.Line2.Should().Be("TEST-SECOND");
        viewModel.BottomLabel.Should().Be("Attention");
        viewModel.BottomText.Should().Be("TEST-ORIGINAL-ATTENTION");
        viewModel.CanEditMessage.Should().BeTrue();
    }

    [Fact]
    public void MessageLabelDialog_ShouldApplyExpoPreset_WhenExpoDriveIsChecked()
    {
        var viewModel = new ViewModel_LabelPrinting_MessageLabelDialog
        {
            Line1 = "TEST-ORIGINAL",
            Line2 = "TEST-SECOND",
            BottomLabel = "PO Number",
            BottomText = "PO-073464",
        };

        viewModel.IsSendToExpoDrive = true;

        viewModel.Line1.Should().Be("Send To");
        viewModel.Line2.Should().Be("Expo Drive");
        viewModel.BottomLabel.Should().Be("Attention");
        viewModel.CanEditMessage.Should().BeFalse();
        viewModel.IsPurchaseOrderBottom.Should().BeFalse();
        viewModel.BottomText.Should().BeEmpty("the operator can still type who it is for");
    }

    [Fact]
    public void MessageLabelDialog_ShouldSwitchBetweenDrivePresets_WhenOtherDriveIsChecked()
    {
        var viewModel = new ViewModel_LabelPrinting_MessageLabelDialog
        {
            Line1 = "TEST-ORIGINAL",
            Line2 = "TEST-SECOND",
            BottomLabel = "Attention",
            BottomText = "TEST-ORIGINAL-ATTENTION",
        };

        viewModel.IsSendToVitsDrive = true;
        viewModel.BottomText = "TEST-PERSON";
        viewModel.IsSendToExpoDrive = true;

        viewModel.IsSendToVitsDrive.Should().BeFalse();
        viewModel.IsSendToExpoDrive.Should().BeTrue();
        viewModel.Line1.Should().Be("Send To");
        viewModel.Line2.Should().Be("Expo Drive");
        viewModel.BottomLabel.Should().Be("Attention");
        viewModel.BottomText.Should().Be("TEST-PERSON");

        viewModel.IsSendToExpoDrive = false;

        viewModel.Line1.Should().Be("TEST-ORIGINAL");
        viewModel.Line2.Should().Be("TEST-SECOND");
        viewModel.BottomText.Should().Be("TEST-ORIGINAL-ATTENTION");
        viewModel.CanEditMessage.Should().BeTrue();
    }

    [Fact]
    public async Task MessageLabelDialog_ShouldValidatePoAndLoadVendor_WhenPurchaseOrderExists()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetPOWithPartsAsync("PO-073464"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPO?>(
                    new Model_InforVisualPO { PONumber = "PO-073464", Vendor = "TEST-VENDOR" }
                )
            );
        var viewModel = new ViewModel_LabelPrinting_MessageLabelDialog(
            inforVisual: inforVisual.Object
        )
        {
            Line1 = "TEST-CO-123",
            BottomLabel = "PO Number",
            BottomText = "073464",
        };

        var valid = await viewModel.ValidateAsync();

        valid.Should().BeTrue();
        viewModel.VendorName.Should().Be("TEST-VENDOR");
        viewModel.PurchaseOrderError.Should().BeEmpty();
        viewModel.BuildLabels()[0].VendorName.Should().Be("TEST-VENDOR");
        viewModel.BuildPreviewContent().VendorName.Should().Be("TEST-VENDOR");
    }

    [Fact]
    public async Task MessageLabelDialog_ShouldRejectPo_WhenPurchaseOrderIsNotFound()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetPOWithPartsAsync("PO-073464"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<Model_InforVisualPO?>(null));
        var viewModel = new ViewModel_LabelPrinting_MessageLabelDialog(
            inforVisual: inforVisual.Object
        )
        {
            Line1 = "TEST-CO-123",
            BottomLabel = "PO Number",
            BottomText = "PO-073464",
        };

        var valid = await viewModel.ValidateAsync();

        valid.Should().BeFalse();
        viewModel.PurchaseOrderError.Should().Contain("not found");
        viewModel.ValidationMessage.Should().Contain("not found");
        viewModel.VendorName.Should().BeEmpty();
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
