using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.ViewModels;

public sealed class ViewModel_LabelPrinting_DieLocationTests
{
    private static ViewModel_LabelPrinting_DieLocation CreateViewModel(
        Mock<IService_LabelDieLocation> service,
        Mock<IService_LabelPrinting>? printing = null
    ) =>
        new(
            service.Object,
            (printing ?? new Mock<IService_LabelPrinting>()).Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );

    private static void SetupResolve(
        Mock<IService_LabelDieLocation> service,
        string partNumber,
        string dieNumber,
        string location
    ) =>
        service
            .Setup(item =>
                item.ResolvePartAsync(partNumber, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_DieLocationPartEntry(partNumber, dieNumber, location)
                )
            );

    private static void SetupResolveFailure(
        Mock<IService_LabelDieLocation> service,
        string partNumber,
        string message
    ) =>
        service
            .Setup(item =>
                item.ResolvePartAsync(partNumber, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_DieLocationPartEntry>(message)
            );

    private static void SetupRange(
        Mock<IService_LabelDieLocation> service,
        string start,
        string stop,
        params Model_DieLocationPartEntry[] entries
    ) =>
        service
            .Setup(item =>
                item.GetDiesInRangeAsync(start, stop, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_DieLocationPartEntry>>(
                    entries
                )
            );

    [Fact]
    public async Task AddPartsAsync_ShouldAddAReadyLabel_WhenAPartResolves()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupResolve(service, "00262100", "FGT0304-01", "U-D0-12");
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "00262100";

        await viewModel.AddPartsAsync();

        var label = viewModel.Rows.Should().ContainSingle().Subject;
        label.Location.Should().Be("U-D0-12");
        label.DieCount.Should().Be(1);
        label.IsSingleDie.Should().BeTrue();
        label.Dies.Single().PartNumber.Should().Be("00262100");
        label.Dies.Single().DieNumber.Should().Be("FGT0304-01");
        viewModel.SelectedRow.Should().Be(label);
        viewModel.CanPreview.Should().BeTrue();
        viewModel.SummaryText.Should().Contain("1 label for 1 die across 1 location");
    }

    [Fact]
    public async Task AddPartsAsync_ShouldGroupTwoPartsAtTheSameLocationOntoOneLabel_WhenBothResolve()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupResolve(service, "777395", "FGT0085-01", "R-H0-00");
        SetupResolve(service, "812404", "FGT0142-01", "R-H0-00");
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "777395, 812404";

        await viewModel.AddPartsAsync();

        var label = viewModel.Rows.Should().ContainSingle().Subject;
        label.Location.Should().Be("R-H0-00");
        label.DieCount.Should().Be(2);
        label.IsSingleDie.Should().BeFalse();
        label.DiesSummary.Should().Contain("777395").And.Contain("FGT0085-01");
        viewModel.SummaryText.Should().Contain("1 label for 2 dies across 1 location");
    }

    [Fact]
    public async Task AddPartsAsync_ShouldSplitFivePartsAtTheSameLocationIntoTwoLabels_WhenTheLocationExceedsFourDies()
    {
        var service = new Mock<IService_LabelDieLocation>();
        var parts = new[] { "P1", "P2", "P3", "P4", "P5" };

        foreach (var part in parts)
        {
            SetupResolve(service, part, $"FGT000{part[1]}-01", "R-H0-00");
        }

        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = string.Join(", ", parts);

        await viewModel.AddPartsAsync();

        viewModel.Rows.Should().HaveCount(2);
        viewModel.Rows[0].DieCount.Should().Be(4);
        viewModel.Rows[1].DieCount.Should().Be(1);
        viewModel.Rows.Should().OnlyContain(label => label.Location == "R-H0-00");
        viewModel.Rows[1].Dies.Single().PartNumber.Should().Be("P5");
    }

    [Fact]
    public async Task AddPartsAsync_ShouldBlockThePartAndAddNothing_WhenResolveFails()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupResolveFailure(
            service,
            "777395",
            "Part '777395' has no associated die (FGT#) in Infor Visual, so it cannot be printed."
        );
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "777395";

        await viewModel.AddPartsAsync();

        viewModel.Rows.Should().BeEmpty();
        viewModel.Message.Should().Contain("no associated die");
        viewModel.CanPreview.Should().BeFalse();
    }

    [Fact]
    public async Task AddPartsAsync_ShouldSkipADuplicatePartWithAMessage_WhenTheSamePartIsAddedTwice()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupResolve(service, "00262100", "FGT0304-01", "U-D0-12");
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "00262100";
        await viewModel.AddPartsAsync();

        await viewModel.AddPartsAsync();

        viewModel.Rows.Should().ContainSingle();
        viewModel.Message.Should().Contain("already in the list");
        service.Verify(
            item => item.ResolvePartAsync("00262100", It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task AddPartsAsync_ShouldAddOnlyTheValidParts_WhenAPastedListMixesValidAndBlockedParts()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupResolve(service, "00262100", "FGT0304-01", "U-D0-12");
        SetupResolveFailure(
            service,
            "1722097",
            "Part '1722097' is assigned to die FGT0001-01, which is the placeholder die (die still needs location) and cannot be printed."
        );
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "00262100, 1722097";

        await viewModel.AddPartsAsync();

        viewModel.Rows.Should().ContainSingle();
        viewModel.Rows[0].Location.Should().Be("U-D0-12");
        viewModel.Message.Should().Contain("FGT0001-01");
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldAddEveryPartInTheRangeGroupedByLocation_WhenTheRangeIsValid()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupRange(
            service,
            "R-A0-01",
            "R-A0-10",
            new Model_DieLocationPartEntry("P1", "FGT0002-01", "R-A0-09"),
            new Model_DieLocationPartEntry("P2", "FGT0003-01", "R-A0-09"),
            new Model_DieLocationPartEntry("P3", "FGT0004-01", "R-A0-09"),
            new Model_DieLocationPartEntry("P4", "FGT0005-01", "R-A0-09"),
            new Model_DieLocationPartEntry("P5", "FGT0006-01", "R-A0-10")
        );
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "r-a0-01";
        viewModel.StopLocation = "r-a0-10";

        await viewModel.ShowByRangeAsync();

        viewModel.StartLocation.Should().Be("R-A0-01");
        viewModel.StopLocation.Should().Be("R-A0-10");
        viewModel.Rows.Should().HaveCount(2);
        viewModel.Rows[0].Location.Should().Be("R-A0-09");
        viewModel.Rows[0].DieCount.Should().Be(4);
        viewModel.Rows[1].Location.Should().Be("R-A0-10");
        viewModel.Rows[1].DieCount.Should().Be(1);
        viewModel.CanPreview.Should().BeTrue();
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldSwapTheBounds_WhenTheStopIsBeforeTheStart()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupRange(
            service,
            "R-A0-01",
            "R-A0-10",
            new Model_DieLocationPartEntry("P1", "FGT0002-01", "R-A0-09")
        );
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "R-A0-10";
        viewModel.StopLocation = "r-a0-01";

        await viewModel.ShowByRangeAsync();

        viewModel.StartLocation.Should().Be("R-A0-01");
        viewModel.StopLocation.Should().Be("R-A0-10");
        viewModel.Rows.Should().ContainSingle();
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldRefuseDifferentPrefixes_WhenTheBoundsDoNotMatch()
    {
        var service = new Mock<IService_LabelDieLocation>();
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "R-A0-01";
        viewModel.StopLocation = "X-L2-06";

        await viewModel.ShowByRangeAsync();

        viewModel.Rows.Should().BeEmpty();
        viewModel.Message.Should().Contain("same rack, bay and height");
        service.Verify(
            item =>
                item.GetDiesInRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldShowAMessage_WhenABoundIsMissing()
    {
        var service = new Mock<IService_LabelDieLocation>();
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "R-A0-01";

        await viewModel.ShowByRangeAsync();

        viewModel.Message.Should().Contain("Start Location and a Stop Location");
        service.Verify(
            item =>
                item.GetDiesInRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldShowAMessage_WhenNoDiesAreFoundInTheRange()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupRange(service, "R-A0-01", "R-A0-10");
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "R-A0-01";
        viewModel.StopLocation = "R-A0-10";

        await viewModel.ShowByRangeAsync();

        viewModel.Rows.Should().BeEmpty();
        viewModel.Message.Should().Contain("No printable die locations");
        viewModel.CanPreview.Should().BeFalse();
    }

    [Fact]
    public async Task PreviewAsync_ShouldSendEveryLabelToThePreview_WhenLabelsExist()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupResolve(service, "P1", "FGT0002-01", "R-A0-09");
        SetupResolve(service, "P2", "FGT0003-01", "R-A0-10");
        var printing = new Mock<IService_LabelPrinting>();
        printing
            .Setup(item =>
                item.PreviewDieLocationLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_DieLocationLabel>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });
        var viewModel = CreateViewModel(service, printing);
        viewModel.PartNumberText = "P1, P2";
        await viewModel.AddPartsAsync();

        await viewModel.PreviewAsync();

        printing.Verify(
            item =>
                item.PreviewDieLocationLabelsAsync(
                    It.Is<IReadOnlyList<Model_DieLocationLabel>>(labels =>
                        labels.Count == 2
                        && labels[0].Location == "R-A0-09"
                        && labels[0].DieCount == 1
                        && labels[1].Location == "R-A0-10"
                    ),
                    IntPtr.Zero,
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Fact]
    public void ApplySuggestion_ShouldPutThePartNumberIntoTheBox_WhenASuggestionIsPicked()
    {
        var viewModel = CreateViewModel(new Mock<IService_LabelDieLocation>());

        viewModel.ApplySuggestion(
            new Model_FuzzySearchResult
            {
                Key = "00262100",
                Label = "00262100",
                Detail = "Cutter, Drift",
            }
        );

        viewModel.PartNumberText.Should().Be("00262100");
    }

    [Fact]
    public void NormalizeStartLocation_ShouldNormalizeAndFlagAnInvalidFormat_WhenTheLocationCannotBeRanged()
    {
        var viewModel = CreateViewModel(new Mock<IService_LabelDieLocation>());
        viewModel.StartLocation = "r-a0-01";

        viewModel.NormalizeStartLocation();

        viewModel.StartLocation.Should().Be("R-A0-01");
        viewModel.StartLocationError.Should().BeEmpty();

        viewModel.StartLocation = "nonsense";

        viewModel.NormalizeStartLocation();

        viewModel.StartLocation.Should().Be("NONSENSE");
        viewModel.StartLocationError.Should().Contain("1–2 digit number");
    }

    [Fact]
    public async Task Clear_ShouldResetEveryFieldAndLabel_WhenCalled()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupResolve(service, "00262100", "FGT0304-01", "U-D0-12");
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "00262100";
        viewModel.StartLocation = "R-A0-01";
        viewModel.StopLocation = "R-A0-10";
        await viewModel.AddPartsAsync();

        viewModel.Clear();

        viewModel.PartNumberText.Should().BeEmpty();
        viewModel.StartLocation.Should().BeEmpty();
        viewModel.StopLocation.Should().BeEmpty();
        viewModel.Rows.Should().BeEmpty();
        viewModel.SelectedRow.Should().BeNull();
        viewModel.Message.Should().BeEmpty();
        viewModel.SummaryText.Should().BeEmpty();
        viewModel.CanPreview.Should().BeFalse();
    }

    [Fact]
    public async Task ClearList_ShouldRemoveEveryLabelAndKeepTheTypedInputs_WhenCalled()
    {
        var service = new Mock<IService_LabelDieLocation>();
        SetupResolve(service, "00262100", "FGT0304-01", "U-D0-12");
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "00262100";
        viewModel.StartLocation = "R-A0-01";
        viewModel.StopLocation = "R-A0-10";
        await viewModel.AddPartsAsync();
        viewModel.Message = "old";

        viewModel.ClearList();

        viewModel.Rows.Should().BeEmpty();
        viewModel.SelectedRow.Should().BeNull();
        viewModel.Message.Should().BeEmpty();
        viewModel.SummaryText.Should().BeEmpty();
        viewModel.CanPreview.Should().BeFalse();
        viewModel.PartNumberText.Should().Be("00262100");
        viewModel.StartLocation.Should().Be("R-A0-01");
        viewModel.StopLocation.Should().Be("R-A0-10");
    }
}
