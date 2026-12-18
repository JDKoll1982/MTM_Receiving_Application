using System;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Helpers;

public sealed class Helper_PrintLabelsDocumentInputsTests
{
    [Fact]
    public void ValidateEndOfDay_ShouldReturnNull_WhenDatesAndAreasAreValid()
    {
        var input = new Model_PrintLabels_EndOfDayReportInput(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
            true,
            false,
            false
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateEndOfDay(input);

        result.Should().BeNull();
    }

    [Fact]
    public void ValidateEndOfDay_ShouldRejectBackwardsDates_WhenStartAfterEnd()
    {
        var input = new Model_PrintLabels_EndOfDayReportInput(
            new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
            true,
            false,
            false
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateEndOfDay(input);

        result.Should().Contain("start date");
    }

    [Fact]
    public void ValidateEndOfDay_ShouldRejectNoArea_WhenAllAreasUnticked()
    {
        var input = new Model_PrintLabels_EndOfDayReportInput(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
            false,
            false,
            false
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateEndOfDay(input);

        result.Should().Contain("at least one area");
    }

    [Fact]
    public void ValidateDeliverySchedule_ShouldRejectBackwardsDates_WhenFromAfterTo()
    {
        var input = new Model_PrintLabels_DeliveryScheduleInput(
            new DateTimeOffset(2026, 2, 2, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero),
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            false,
            true,
            true,
            true,
            true,
            true,
            false,
            "90",
            true,
            true,
            true,
            true
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateDeliverySchedule(input);

        result.Should().Contain("from date");
    }

    [Fact]
    public void ValidateDeliverySchedule_ShouldRejectInvalidPercentage_WhenNearFilledIsOn()
    {
        var input = new Model_PrintLabels_DeliveryScheduleInput(
            null,
            null,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            false,
            true,
            true,
            true,
            true,
            true,
            true,
            "TEST-abc",
            true,
            true,
            true,
            true
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateDeliverySchedule(input);

        result.Should().Contain("percentage");
    }

    [Theory]
    [InlineData("95", 95)]
    [InlineData("abc", 90)]
    [InlineData("150", 99)]
    [InlineData("0", 1)]
    public void ParseNearFillPercentage_ShouldClampOrFallBack_WhenTextIsGiven(
        string text,
        int expected
    )
    {
        Helper_PrintLabelsDocumentInputs.ParseNearFillPercentage(text).Should().Be(expected);
    }

    [Fact]
    public void ValidateReceivingAnalytics_ShouldRejectNoScope_WhenAllCategoriesUnticked()
    {
        var input = new Model_PrintLabels_ReceivingAnalyticsInput(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
            false,
            "Day",
            false,
            false,
            false,
            false,
            false
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateReceivingAnalytics(input);

        result.Should().Contain("at least one category");
    }

    [Fact]
    public void ValidateReceivingAnalytics_ShouldRejectUnknownPeriod_WhenPeriodIsInvalid()
    {
        var input = new Model_PrintLabels_ReceivingAnalyticsInput(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero),
            false,
            "TEST-Year",
            true,
            true,
            true,
            true,
            true
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateReceivingAnalytics(input);

        result.Should().Contain("Day, Week, or Month");
    }

    [Fact]
    public void ValidatePartDossier_ShouldRequireTerm_WhenLocationModeWithoutTerm()
    {
        var input = new Model_PrintLabels_PartDossierInput(
            Enum_PrintLabels_PartDossierSearchMode.Location,
            "   ",
            string.Empty,
            string.Empty,
            "30"
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidatePartDossier(input);

        result.Should().Contain("search term");
    }

    [Fact]
    public void ValidatePartDossier_ShouldRequireRangeBounds_WhenRangeModeIncomplete()
    {
        var input = new Model_PrintLabels_PartDossierInput(
            Enum_PrintLabels_PartDossierSearchMode.LocationRange,
            string.Empty,
            "TEST-START",
            string.Empty,
            "30"
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidatePartDossier(input);

        result.Should().Contain("start and a stop location");
    }

    [Fact]
    public void ValidatePartDossier_ShouldRejectUnknownHighlight_WhenOptionNotAllowed()
    {
        var input = new Model_PrintLabels_PartDossierInput(
            Enum_PrintLabels_PartDossierSearchMode.Part,
            "TEST-PART",
            string.Empty,
            string.Empty,
            "45"
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidatePartDossier(input);

        result.Should().Contain("highlight window");
    }

    [Fact]
    public void ValidateTransactionSheet_ShouldRequireBothRangeBounds_WhenMissing()
    {
        var input = new Model_PrintLabels_TransactionSheetInput(
            "TEST-START",
            " ",
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateTransactionSheet(input);

        result.Should().Contain("start and a stop location");
    }

    [Fact]
    public void ValidateTransactionSheet_ShouldRejectBackwardsReceiptDates_WhenStartAfterEnd()
    {
        var input = new Model_PrintLabels_TransactionSheetInput(
            "TEST-START",
            "TEST-STOP",
            new DateTimeOffset(2026, 1, 3, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateTransactionSheet(input);

        result.Should().Contain("receipt start date");
    }

    [Fact]
    public void ValidateHeatLotReport_ShouldReturnNull_WhenEverythingIsBlank()
    {
        var input = new Model_PrintLabels_HeatLotInput(string.Empty, null, null, null);

        Helper_PrintLabelsDocumentInputs.ValidateHeatLotReport(input).Should().BeNull();
    }

    [Fact]
    public void ValidateNonInventoriedBook_ShouldRejectNoSelectedParts_WhenSelectionEmpty()
    {
        var input = new Model_PrintLabels_BookInput(
            "TEST-Book",
            true,
            true,
            "All Types",
            string.Empty,
            (string[])[]
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateNonInventoriedBook(input);

        result.Should().Contain("at least one part");
    }

    [Fact]
    public void ValidateMessageLabel_ShouldRejectNoMessage_WhenBothLinesAreBlank()
    {
        var input = new Model_PrintLabels_MessageLabelInput(
            "   ",
            string.Empty,
            "Attention",
            string.Empty,
            1,
            false,
            string.Empty
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateMessageLabel(input);

        result.Should().Contain("Line 1 or Line 2");
    }

    [Fact]
    public void ValidateMessageLabel_ShouldRejectMissingBoxName_WhenBoxCountIsOn()
    {
        var input = new Model_PrintLabels_MessageLabelInput(
            "TEST-MESSAGE",
            string.Empty,
            "Attention",
            string.Empty,
            1,
            true,
            "  "
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateMessageLabel(input);

        result.Should().Contain("box name");
    }

    [Fact]
    public void ValidateMessageLabel_ShouldRejectOutOfRangeCount_WhenCountIsAboveMaximum()
    {
        var input = new Model_PrintLabels_MessageLabelInput(
            "TEST-MESSAGE",
            string.Empty,
            "Attention",
            string.Empty,
            Helper_PrintLabelsDocumentInputs.MaximumMessageLabelCount + 1,
            false,
            string.Empty
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateMessageLabel(input);

        result.Should().Contain("1 to");
    }

    [Fact]
    public void ValidateMessageLabel_ShouldReturnNull_WhenMessageAndBoxNameAreValid()
    {
        var input = new Model_PrintLabels_MessageLabelInput(
            "TEST-MESSAGE",
            "TEST-LINE-2",
            "Attention",
            "TEST-ATTENTION",
            3,
            true,
            "TEST-BOX"
        );

        Helper_PrintLabelsDocumentInputs.ValidateMessageLabel(input).Should().BeNull();
    }

    [Fact]
    public void ValidateMessageLabel_ShouldRejectInvalidPoNumber_WhenPurchaseOrderIsSelected()
    {
        var input = new Model_PrintLabels_MessageLabelInput(
            "TEST-MESSAGE",
            string.Empty,
            "PO Number",
            "TEST-BAD",
            1,
            false,
            string.Empty
        );

        var result = Helper_PrintLabelsDocumentInputs.ValidateMessageLabel(input);

        result.Should().Contain("valid PO number");
    }

    [Fact]
    public void ValidateMessageLabel_ShouldReturnNull_WhenPurchaseOrderIsValid()
    {
        var input = new Model_PrintLabels_MessageLabelInput(
            "TEST-MESSAGE",
            string.Empty,
            "PO Number",
            "073464",
            1,
            false,
            string.Empty
        );

        Helper_PrintLabelsDocumentInputs.ValidateMessageLabel(input).Should().BeNull();
    }
}
