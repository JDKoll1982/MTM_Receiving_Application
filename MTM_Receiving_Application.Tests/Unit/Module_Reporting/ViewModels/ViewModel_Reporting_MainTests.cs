using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Models;
using MTM_Receiving_Application.Module_Reporting.Settings;
using MTM_Receiving_Application.Module_Reporting.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reporting.ViewModels;

public sealed class ViewModel_Reporting_MainTests
{
    [Fact]
    public void TheCopiedReportTitle_ShouldNameTheDay_WithoutCallingItselfAPreview()
    {
        var viewModel = CreateViewModel();
        viewModel.SelectedDateRangePreset = "Today";
        string day = DateTimeOffset.Now.Date.ToString("M/d/yyyy", CultureInfo.InvariantCulture);

        viewModel
            .ReportDocumentTitle.Should()
            .Be(
                $"End of Day Report for {day}",
                "the paste is the report itself, not a preview of one"
            );
        viewModel
            .ReportDocumentTitle.Should()
            .NotContain("Preview", "the word read as part of the report's own heading once pasted");
    }

    [Fact]
    public void SelectingYesterdayPreset_ShouldSetBothDates_ToYesterday()
    {
        var viewModel = CreateViewModel();
        var today = DateTimeOffset.Now.Date;

        viewModel.SelectedDateRangePreset = "Yesterday";

        viewModel.StartDate.Should().HaveValue();
        viewModel.EndDate.Should().HaveValue();
        viewModel.StartDate!.Value.Date.Should().Be(today.AddDays(-1));
        viewModel.EndDate!.Value.Date.Should().Be(today.AddDays(-1));
    }

    [Fact]
    public void SelectingTodayPreset_ShouldSetBothDates_ToToday()
    {
        var viewModel = CreateViewModel();
        var today = DateTimeOffset.Now.Date;

        viewModel.SelectedDateRangePreset = "Today";

        viewModel.StartDate.Should().HaveValue();
        viewModel.EndDate.Should().HaveValue();
        viewModel.StartDate!.Value.Date.Should().Be(today);
        viewModel.EndDate!.Value.Date.Should().Be(today);
    }

    [Fact]
    public void SelectingThisWeekPreset_ShouldStart_AtCurrentCultureWeekBoundary()
    {
        var viewModel = CreateViewModel();
        var today = DateTimeOffset.Now.Date;
        var firstDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        var delta = ((int)today.DayOfWeek - (int)firstDayOfWeek + 7) % 7;

        viewModel.SelectedDateRangePreset = "This Week";

        viewModel.StartDate.Should().HaveValue();
        viewModel.EndDate.Should().HaveValue();
        viewModel.StartDate!.Value.Date.Should().Be(today.AddDays(-delta));
        viewModel.EndDate!.Value.Date.Should().Be(today);
    }

    [Fact]
    public void ChangingDateManually_ShouldResetPreset_ToCustom()
    {
        var viewModel = CreateViewModel();

        viewModel.SelectedDateRangePreset = "Today";
        viewModel.StartDate.Should().HaveValue();
        viewModel.StartDate = viewModel.StartDate!.Value.AddDays(-2);

        viewModel.SelectedDateRangePreset.Should().Be("Custom");
    }

    [Fact]
    public void GetDateRangeText_ShouldReturnSingleDate_WhenStartAndEndMatch()
    {
        var viewModel = CreateViewModel();
        var singleDate = new DateTimeOffset(2026, 4, 26, 17, 45, 0, TimeSpan.Zero);

        viewModel.StartDate = singleDate;
        viewModel.EndDate = singleDate;

        var method = typeof(ViewModel_Reporting_Main).GetMethod(
            "GetDateRangeText",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
        );

        method.Should().NotBeNull();
        var result = method!.Invoke(viewModel, null);

        result.Should().Be("4/26/2026");
    }

    [Fact]
    public void RecipientCommands_ShouldOnlyBeEnabled_WhenRecipientsContainText()
    {
        var viewModel = CreateViewModel();
        viewModel.IncludedPreviewModuleCards =
        [
            new Model_ReportingPreviewModuleCard { ModuleName = "Reporting" },
        ];

        viewModel.CopyToRecipientsCommand.CanExecute(null).Should().BeFalse();
        viewModel.CopyCcRecipientsCommand.CanExecute(null).Should().BeFalse();

        viewModel.ToRecipients = "to@example.com";
        viewModel.CcRecipients = "cc@example.com";

        viewModel.CopyToRecipientsCommand.CanExecute(null).Should().BeTrue();
        viewModel.CopyCcRecipientsCommand.CanExecute(null).Should().BeTrue();

        viewModel.ToRecipients = string.Empty;
        viewModel.CcRecipients = "   ";

        viewModel.CopyToRecipientsCommand.CanExecute(null).Should().BeFalse();
        viewModel.CopyCcRecipientsCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public void RowDisplayModeSettings_ShouldBeCollapsed_ByDefault()
    {
        var viewModel = CreateViewModel();

        viewModel.IsRowDisplayModeSettingsExpanded.Should().BeFalse();
    }

    [Fact]
    public void SelectedRowDisplayModeOption_ShouldTrackUnderlyingEnumSelection_WhenTheOptionIsChosen()
    {
        var viewModel = CreateViewModel();
        var option = viewModel.RowDisplayModeOptions.Single(item =>
            item.Value == Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay
        );

        viewModel.SelectedRowDisplayModeOption = option;

        viewModel
            .SelectedRowDisplayMode.Should()
            .Be(Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay);
        viewModel.SelectedRowDisplayModeOption.Should().BeSameAs(option);
    }

    [Fact]
    public void SelectedRowDisplayModeExplanation_ShouldDescribeCurrentSelection_WhenAModeIsSelected()
    {
        var viewModel = CreateViewModel();

        viewModel.SelectedRowDisplayMode =
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersEntireDateRange;

        viewModel
            .SelectedRowDisplayModeExplanation.Should()
            .Be("Adds the rows together for each part number and lot over all the dates you picked.");
    }

    [Fact]
    public void CreateDetailColumnOptions_ForReceiving_ShouldRemoveRequestedColumnsAndDefaultRemainingOn()
    {
        var columns = InvokeCreateDetailColumnOptions(CreateSection("Receiving"));

        columns
            .Select(column => column.Header)
            .Should()
            .NotContain((string[])[
                "PO / Line",
                "PO Line #",
                "Part / Dunnage",
                "Part Description",
                "Raw Quantity",
                "Weight Lbs",
                "Created At",
                "Transaction Date",
                "Created By",
                "User ID",
                "Vendor",
                "Load #",
                "Label #",
                "Units Per Skid",
                "Packages/Load",
                "Package Type",
                "Weight/Package",
                "PO Status",
                "PO Due Date",
                "Qty Ordered",
                "UOM",
                "Remaining Qty",
                "Non-PO",
                "Quality Hold Required",
                "Quality Hold Ack",
                "Part Skid Total",
                "Source Module",
                "ID",
            ]);
        columns.Should().OnlyContain(column => column.IsIncluded);
    }

    [Fact]
    public void CreateDetailColumnOptions_ForDunnage_ShouldRemoveRequestedColumnsAndDefaultRemainingOn()
    {
        var columns = InvokeCreateDetailColumnOptions(CreateSection("Dunnage"));

        columns
            .Select(column => column.Header)
            .Should()
            .NotContain((string[])[
                "Part / Dunnage",
                "Raw Quantity",
                "Created At",
                "Created By",
                "Non-PO",
                "Quality Hold Required",
                "Quality Hold Ack",
                "Source Module",
                "ID",
            ]);
        columns.Should().OnlyContain(column => column.IsIncluded);
    }

    [Fact]
    public void CreateDetailColumnOptions_ForVolvo_ShouldRemoveRequestedColumnsAndDefaultRemainingOn()
    {
        var columns = InvokeCreateDetailColumnOptions(CreateSection("Volvo"));

        columns
            .Select(column => column.Header)
            .Should()
            .NotContain((string[])[
                "PO / Line",
                "Part / Dunnage",
                "Raw Quantity",
                "Created At",
                "Shipment #",
                "Units Per Skid",
                "Non-PO",
                "Quality Hold Required",
                "Quality Hold Ack",
                "Qty/Skid",
                "Source Module",
                "ID",
            ]);
        columns.Should().OnlyContain(column => column.IsIncluded);
    }

    [Fact]
    public void ApplySavedModulePreferences_ShouldNotOverrideExplicitModuleSelection_WhenTheUserHasSelectedTheModule()
    {
        var settingsService = new StubReportingSettingsService(
            new Model_ReportingPreviewSettings
            {
                ModuleSettings = new Dictionary<string, Model_ReportingPreviewModuleSettings>(
                    StringComparer.OrdinalIgnoreCase
                )
                {
                    ["Receiving"] = new() { IsIncluded = false },
                },
            }
        );
        var viewModel = CreateViewModel(reportingSettings: settingsService);
        viewModel.IsReceivingEnabled = true;
        viewModel.IsReceivingChecked = true;
        var previewModuleCard = new Model_ReportingPreviewModuleCard
        {
            ModuleName = "Receiving",
            IsIncluded = true,
        };

        InvokeApplySavedModulePreferences(viewModel, previewModuleCard);

        previewModuleCard.IsIncluded.Should().BeTrue();
        viewModel.IsReceivingChecked.Should().BeTrue();
    }

    [Fact]
    public void ChangingDateRange_ShouldNotChangeOutgoingPreviewModuleSelection_WhenTheStartDateMoves()
    {
        var viewModel = CreateViewModel();
        viewModel.IsReceivingEnabled = true;
        viewModel.IsReceivingChecked = true;
        var outgoingPreviewModuleCard = new Model_ReportingPreviewModuleCard
        {
            ModuleName = "Receiving",
            IsIncluded = true,
        };
        viewModel.PreviewModuleCards = [outgoingPreviewModuleCard];

        viewModel.StartDate = viewModel.StartDate!.Value.AddDays(-2);

        outgoingPreviewModuleCard.IsIncluded.Should().BeTrue();
        viewModel.PreviewModuleCards.Should().BeEmpty();
        viewModel.IsReceivingChecked.Should().BeFalse();
        viewModel.IsReceivingEnabled.Should().BeFalse();
    }

    // ── Save PDF writes to the configured folder and reveals it ──────────────────

    [Fact]
    public async Task SaveReportPdfAsync_ShouldWriteIntoTheConfiguredFolder_AndRevealTheFile()
    {
        const string folder = @"\\server\share\RECEIVING\EoD Reports";
        const string savedPath = folder + @"\End of Day Report.pdf";

        var reportingSettings = new Mock<IService_ReportingSettings>();
        reportingSettings.Setup(service => service.GetPdfSaveFolderAsync(It.IsAny<int?>()))
            .ReturnsAsync(folder);

        var reportingOutput = new Mock<IService_ReportingOutput>();
        reportingOutput
            .Setup(service =>
                service.WriteReportPdfAsync(
                    It.IsAny<IReadOnlyList<Model_ReportingPreviewModuleCard>>(),
                    It.IsAny<string>(),
                    folder,
                    It.IsAny<string>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(savedPath));
        reportingOutput
            .Setup(service => service.RevealSavedFileAsync(savedPath))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var viewModel = CreateViewModel(
            reportingSettings: reportingSettings.Object,
            reportingOutput: reportingOutput.Object
        );

        var result = await viewModel.SaveReportPdfAsync();

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        result.Data.Should().Be(savedPath);

        // The folder comes from settings, and the saved file is revealed in one click.
        reportingOutput.Verify(
            service => service.RevealSavedFileAsync(savedPath),
            Times.Once
        );
        viewModel.StatusMessage.Should().Contain(savedPath);
    }

    [Fact]
    public async Task SaveReportPdfAsync_ShouldNotRevealAnything_WhenTheWriteFails()
    {
        const string folder = @"\\server\share\RECEIVING\EoD Reports";

        var reportingSettings = new Mock<IService_ReportingSettings>();
        reportingSettings.Setup(service => service.GetPdfSaveFolderAsync(It.IsAny<int?>()))
            .ReturnsAsync(folder);

        var reportingOutput = new Mock<IService_ReportingOutput>();
        reportingOutput
            .Setup(service =>
                service.WriteReportPdfAsync(
                    It.IsAny<IReadOnlyList<Model_ReportingPreviewModuleCard>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<string>(
                    $"Could not reach the report folder '{folder}'."
                )
            );

        var viewModel = CreateViewModel(
            reportingSettings: reportingSettings.Object,
            reportingOutput: reportingOutput.Object
        );

        var result = await viewModel.SaveReportPdfAsync();

        result.IsSuccess.Should().BeFalse();
        viewModel.StatusMessage.Should().Contain(folder);
        reportingOutput.Verify(
            service => service.RevealSavedFileAsync(It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task SaveReportPdfAsync_ShouldKeepTheSave_WhenTheFolderCannotBeRevealed()
    {
        const string savedPath = @"\\server\share\RECEIVING\EoD Reports\report.pdf";

        var reportingOutput = new Mock<IService_ReportingOutput>();
        reportingOutput
            .Setup(service =>
                service.WriteReportPdfAsync(
                    It.IsAny<IReadOnlyList<Model_ReportingPreviewModuleCard>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(savedPath));
        reportingOutput
            .Setup(service => service.RevealSavedFileAsync(savedPath))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure("File Explorer could not be opened.")
            );

        var viewModel = CreateViewModel(
            reportingSettings: CreateSettingsWithFolder(
                @"\\server\share\RECEIVING\EoD Reports"
            ).Object,
            reportingOutput: reportingOutput.Object
        );

        var result = await viewModel.SaveReportPdfAsync();

        // Revealing is a convenience; a failure there must not mark the saved report as failed.
        result.IsSuccess.Should().BeTrue();
        viewModel.StatusMessage.Should().Contain("File Explorer could not be opened.");
        viewModel.StatusMessage.Should().Contain(savedPath);
    }

    private static Mock<IService_ReportingSettings> CreateSettingsWithFolder(string folder)
    {
        var settings = new Mock<IService_ReportingSettings>();
        settings.Setup(service => service.GetPdfSaveFolderAsync(It.IsAny<int?>()))
            .ReturnsAsync(folder);
        return settings;
    }

    private static void InvokeApplySavedModulePreferences(
        ViewModel_Reporting_Main viewModel,
        Model_ReportingPreviewModuleCard previewModuleCard
    )
    {
        var method = typeof(ViewModel_Reporting_Main).GetMethod(
            "ApplySavedModulePreferences",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
        );

        method.Should().NotBeNull();
        method!.Invoke(viewModel, [previewModuleCard]);
    }

    [Fact]
    public void IsAllSelected_ShouldTickEveryAreaWithRecords_WhenItIsTurnedOn()
    {
        var viewModel = CreateViewModel();
        viewModel.ReceivingCount = 40;
        viewModel.DunnageCount = 16;
        viewModel.VolvoCount = 2;
        viewModel.IsReceivingEnabled = true;
        viewModel.IsDunnageEnabled = true;
        viewModel.IsVolvoEnabled = true;

        viewModel.IsAllSelected = true;

        viewModel.IsReceivingChecked.Should().BeTrue();
        viewModel.IsDunnageChecked.Should().BeTrue();
        viewModel.IsVolvoChecked.Should().BeTrue();
    }

    [Fact]
    public void IsAllSelected_ShouldUntickEveryArea_WhenItIsTurnedOff()
    {
        var viewModel = CreateViewModel();
        viewModel.ReceivingCount = 40;
        viewModel.DunnageCount = 16;
        viewModel.VolvoCount = 2;
        viewModel.IsReceivingEnabled = true;
        viewModel.IsDunnageEnabled = true;
        viewModel.IsVolvoEnabled = true;
        viewModel.IsAllSelected = true;

        viewModel.IsAllSelected = false;

        viewModel.IsReceivingChecked.Should().BeFalse();
        viewModel.IsDunnageChecked.Should().BeFalse();
        viewModel.IsVolvoChecked.Should().BeFalse();
    }

    [Fact]
    public void TotalSelectedSummary_ShouldCountOnlyTickedAreas_WhenOneAreaIsUnticked()
    {
        var viewModel = CreateViewModel();
        viewModel.ReceivingCount = 40;
        viewModel.DunnageCount = 16;
        viewModel.VolvoCount = 2;
        viewModel.IsReceivingEnabled = true;
        viewModel.IsDunnageEnabled = true;
        viewModel.IsVolvoEnabled = true;
        viewModel.IsAllSelected = true;

        viewModel.IsVolvoChecked = false;

        viewModel.TotalSelectedRecords.Should().Be(56);
        viewModel.SelectedAreaCount.Should().Be(2);
        viewModel
            .TotalSelectedSummary.Should()
            .Be("Total Selected: 56 records across 2 areas");
        viewModel.IsAllSelected.Should().BeFalse("one area is no longer ticked");
    }

    [Fact]
    public async Task CheckAvailabilityCommand_ShouldEnableOnlyTheAreasWithRecords_WhenTheLookupSucceeds()
    {
        var reporting = new Mock<IService_Reporting>();
        reporting
            .Setup(service =>
                service.CheckAvailabilityAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Dictionary<string, int>
                    {
                        ["Receiving"] = 40,
                        ["Dunnage"] = 0,
                        ["Volvo"] = 2,
                    }
                )
            );
        var viewModel = CreateViewModel(reportingService: reporting.Object);
        viewModel.IsDunnageChecked = true;

        await viewModel.CheckAvailabilityCommand.ExecuteAsync(null);

        viewModel.ReceivingCount.Should().Be(40);
        viewModel.DunnageCount.Should().Be(0);
        viewModel.VolvoCount.Should().Be(2);
        viewModel.IsReceivingEnabled.Should().BeTrue();
        viewModel.IsDunnageEnabled.Should().BeFalse("nothing was recorded in Dunnage");
        viewModel.IsVolvoEnabled.Should().BeTrue();
        viewModel.IsDunnageChecked.Should().BeFalse("an area with no records cannot stay ticked");
        viewModel.StatusMessage.Should().Contain("42 records");
    }

    [Fact]
    public async Task CheckAvailabilityCommand_ShouldWarn_WhenNothingWasRecorded()
    {
        var reporting = new Mock<IService_Reporting>();
        reporting
            .Setup(service =>
                service.CheckAvailabilityAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Dictionary<string, int>
                    {
                        ["Receiving"] = 0,
                        ["Dunnage"] = 0,
                        ["Volvo"] = 0,
                    }
                )
            );
        var viewModel = CreateViewModel(reportingService: reporting.Object);

        await viewModel.CheckAvailabilityCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Be("Nothing was recorded on these dates");
        viewModel.IsReceivingChecked.Should().BeFalse();
        viewModel.GenerateReportsCommand.CanExecute(null).Should().BeFalse(
            "an area with no records cannot produce a report"
        );
    }

    [Fact]
    public async Task CheckAvailabilityCommand_ShouldShowTheFailure_WhenTheLookupCannotBeReached()
    {
        var reporting = new Mock<IService_Reporting>();
        reporting
            .Setup(service =>
                service.CheckAvailabilityAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Dictionary<string, int>>(
                    "The reporting database is not reachable"
                )
            );
        var viewModel = CreateViewModel(reportingService: reporting.Object);
        viewModel.IsReceivingEnabled = true;

        await viewModel.CheckAvailabilityCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Contain("not reachable");
        viewModel.IsReceivingEnabled.Should().BeFalse("an area nobody could count is not available");
        viewModel.ReceivingCount.Should().Be(0);
    }

    [Fact]
    public void RowDisplayModeFlags_ShouldFollowTheSelectedMode_WhenEachFlagIsTurnedOn()
    {
        var viewModel = CreateViewModel();
        var modes = new (Func<bool> Get, Action<bool> Set)[]
        {
            (() => viewModel.IsRawRowsMode, value => viewModel.IsRawRowsMode = value),
            (
                () => viewModel.IsUniquePartNumbersEntireDateRangeMode,
                value => viewModel.IsUniquePartNumbersEntireDateRangeMode = value
            ),
            (
                () => viewModel.IsUniquePartNumbersAndLotNumbersEntireDateRangeMode,
                value => viewModel.IsUniquePartNumbersAndLotNumbersEntireDateRangeMode = value
            ),
            (
                () => viewModel.IsUniquePartNumbersPerDayMode,
                value => viewModel.IsUniquePartNumbersPerDayMode = value
            ),
            (
                () => viewModel.IsUniquePartNumbersAndLotNumbersPerDayMode,
                value => viewModel.IsUniquePartNumbersAndLotNumbersPerDayMode = value
            ),
        };

        foreach (var mode in modes)
        {
            mode.Set(true);

            mode.Get().Should().BeTrue();
            modes
                .Where(other => !ReferenceEquals(other.Get, mode.Get))
                .Should()
                .OnlyContain(other => !other.Get(), "the display mode is one choice, not a set");
            viewModel.SelectedRowDisplayModeExplanation.Should().NotBeEmpty();
        }
    }

    [Fact]
    public async Task GenerateReportsCommand_ShouldShowTheFailure_WhenATickedAreaCannotBeLoaded()
    {
        var reporting = new Mock<IService_Reporting>();
        reporting
            .Setup(service =>
                service.GetReceivingHistoryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_ReportRow>>(
                    "The receiving history could not be read"
                )
            );
        var viewModel = CreateViewModel(reportingService: reporting.Object);
        viewModel.IsReceivingEnabled = true;
        viewModel.IsReceivingChecked = true;

        await viewModel.GenerateReportsCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Contain("could not be read");
        viewModel.PreviewSections.Should().BeEmpty();
        viewModel.CanPrintReport.Should().BeFalse();
    }

    [Fact]
    public async Task GenerateReportsCommand_ShouldShowTheFailure_WhenTheTotalsCannotBeBuilt()
    {
        var reporting = new Mock<IService_Reporting>();
        reporting
            .Setup(service =>
                service.GetReceivingHistoryAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReportRow>()));
        reporting
            .Setup(service => service.BuildSummaryTablesAsync(It.IsAny<List<Model_ReportSection>>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_ReportSummaryTable>>(
                    "The totals could not be added up"
                )
            );
        var viewModel = CreateViewModel(reportingService: reporting.Object);
        viewModel.IsReceivingEnabled = true;
        viewModel.IsReceivingChecked = true;

        await viewModel.GenerateReportsCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Contain("totals could not be added up");
        viewModel.PreviewSections.Should().BeEmpty();
    }

    [Fact]
    public async Task GenerateReportsCommand_ShouldAskForAnArea_WhenNothingIsTicked()
    {
        var reporting = new Mock<IService_Reporting>(MockBehavior.Strict);
        var viewModel = CreateViewModel(reportingService: reporting.Object);

        await viewModel.GenerateReportsCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Be("Tick at least one area before creating the report.");
        reporting.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PersistPreviewSettingsAsync_ShouldWriteOnce_WhenTheSameSnapshotIsQueuedTwice()
    {
        var saves = 0;
        var reportingSettings = new Mock<IService_ReportingSettings>();
        reportingSettings
            .Setup(service =>
                service.SavePreviewSettingsAsync(
                    It.IsAny<Model_ReportingPreviewSettings>(),
                    It.IsAny<int?>()
                )
            )
            .Returns(
                () =>
                {
                    saves++;
                    return Task.FromResult(Model_Dao_Result_Factory.Success());
                }
            );
        var viewModel = CreateViewModel(reportingSettings: reportingSettings.Object);

        await InvokePersistPreviewSettingsAsync(viewModel);
        await InvokePersistPreviewSettingsAsync(viewModel);

        saves.Should().Be(1, "the second event carried the same settings snapshot");
    }

    [Fact]
    public async Task PersistPreviewSettingsAsync_ShouldCoalesceOverlappingEvents_WhenASaveIsStillRunning()
    {
        var saves = 0;
        var gate = new TaskCompletionSource<Model_Dao_Result>();
        var reportingSettings = new Mock<IService_ReportingSettings>();
        reportingSettings
            .Setup(service =>
                service.SavePreviewSettingsAsync(
                    It.IsAny<Model_ReportingPreviewSettings>(),
                    It.IsAny<int?>()
                )
            )
            .Returns(
                () =>
                {
                    saves++;
                    return gate.Task;
                }
            );
        var viewModel = CreateViewModel(reportingSettings: reportingSettings.Object);

        var first = InvokePersistPreviewSettingsAsync(viewModel);
        var second = InvokePersistPreviewSettingsAsync(viewModel);
        gate.SetResult(Model_Dao_Result_Factory.Success());
        await Task.WhenAll(first, second);

        saves.Should().Be(1, "the overlapping event was folded into the running save");
    }

    private static Task InvokePersistPreviewSettingsAsync(ViewModel_Reporting_Main viewModel)
    {
        var method = typeof(ViewModel_Reporting_Main).GetMethod(
            "PersistPreviewSettingsAsync",
            System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic
        );
        method.Should().NotBeNull();
        return (Task)method!.Invoke(viewModel, null)!;
    }

    private static ViewModel_Reporting_Main CreateViewModel(
        IService_Reporting? reportingService = null,
        IService_ReportingSettings? reportingSettings = null,
        IService_ReportingOutput? reportingOutput = null
    )
    {
        return new ViewModel_Reporting_Main(
            reportingService ?? new Mock<IService_Reporting>().Object,
            new Mock<IService_ReportingClipboard>().Object,
            new Mock<IService_ReportingRecipientSettings>().Object,
            reportingSettings ?? new Mock<IService_ReportingSettings>().Object,
            reportingOutput ?? new Mock<IService_ReportingOutput>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            new Mock<MTM_Receiving_Application.Module_Shared.Contracts.IService_SharedPrintPreviewLauncher>().Object
        );
    }

    private sealed class StubReportingSettingsService : IService_ReportingSettings
    {
        private readonly Model_ReportingPreviewSettings _initialSettings;

        public StubReportingSettingsService(Model_ReportingPreviewSettings initialSettings)
        {
            _initialSettings = initialSettings;
        }

        public Task<Model_ReportingPreviewSettings> GetPreviewSettingsAsync(int? userId = null) =>
            Task.FromResult(_initialSettings);

        public Task<Model_Dao_Result> SavePreviewSettingsAsync(
            Model_ReportingPreviewSettings settings,
            int? userId = null
        ) => Task.FromResult(Model_Dao_Result_Factory.Success());

        public Task<string> GetPdfSaveFolderAsync(int? userId = null) =>
            Task.FromResult(ReportingSettingsKeys.DefaultPdfSaveFolder);

        public Task<Model_Dao_Result> SavePdfSaveFolderAsync(
            string folderPath,
            int? userId = null
        ) => Task.FromResult(Model_Dao_Result_Factory.Success());
    }

    private static List<Model_ReportingPreviewColumnOption> InvokeCreateDetailColumnOptions(
        Model_ReportSection section
    )
    {
        var method = typeof(ViewModel_Reporting_Main).GetMethod(
            "CreateDetailColumnOptions",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic
        );

        method.Should().NotBeNull();

        var result = method!.Invoke(null, [section]);
        result.Should().BeOfType<List<Model_ReportingPreviewColumnOption>>();
        return (List<Model_ReportingPreviewColumnOption>)result!;
    }

    private static Model_ReportSection CreateSection(string moduleName)
    {
        return new Model_ReportSection
        {
            ModuleName = moduleName,
            Rows =
            [
                new Model_ReportRow
                {
                    SourceModule = moduleName,
                    Id = "ROW-1",
                    PONumber = "123456",
                    POLineNumber = "10",
                    PartNumber = "PART-1",
                    PartDescription = "Part Description",
                    Quantity = 5m,
                    WeightLbs = 12m,
                    HeatLotNumber = "LOT-1",
                    CreatedDate = new DateTime(2026, 3, 20),
                    CreatedAt = new DateTime(2026, 3, 20, 8, 30, 0),
                    TransactionDate = new DateTime(2026, 3, 21),
                    EmployeeNumber = "1001",
                    CreatedByUsername = "tester",
                    UserId = "user-1",
                    DunnageType = "Rack",
                    SpecsCombined = "Spec-A",
                    ShipmentNumber = 22,
                    ReceiverNumber = "REC-99",
                    Status = "Open",
                    PartCount = 3,
                    Location = "A-01",
                    VendorName = "Vendor A",
                    Notes = "Notes",
                    LoadNumber = 7,
                    LabelNumber = 8,
                    PackagesPerLoad = 9,
                    PackageTypeName = "Box",
                    WeightPerPackage = 1.5m,
                    PoStatus = "Due",
                    PoDueDate = new DateTime(2026, 3, 25),
                    QtyOrdered = 11m,
                    UnitOfMeasure = "EA",
                    RemainingQuantity = 4,
                    IsNonPOItem = true,
                    IsQualityHoldRequired = true,
                    IsQualityHoldAcknowledged = true,
                    QualityHoldRestrictionType = "Restricted",
                    PartSkidTotal = 6,
                    CoilsOnSkid = 2,
                    QuantityPerSkid = 10,
                    ReceivedSkidCount = 1,
                },
            ],
        };
    }
}
