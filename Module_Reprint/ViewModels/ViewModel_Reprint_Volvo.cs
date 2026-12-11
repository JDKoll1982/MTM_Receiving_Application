using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Reprint.Models;
using MTM_Receiving_Application.Module_Reprint.Settings;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Volvo.Contracts;
using MTM_Receiving_Application.Module_Volvo.Helpers;

namespace MTM_Receiving_Application.Module_Reprint.ViewModels;

/// <summary>
/// Volvo mode of the Reprint Labels page.
/// </summary>
public partial class ViewModel_Reprint_Volvo : ViewModel_Reprint_ModuleBase
{
    private readonly IService_Reprint_Volvo _reprintService;
    private readonly IService_LabelPrinting? _labelPrinting;

    /// <summary>This page has a native Volvo layout, so its print action prints from the application.</summary>
    public override bool ShowsLabelPrintActions => _labelPrinting is not null;

    protected override string SearchBySettingsKey =>
        ReprintSettingsKeys.UserPreferences.VolvoSearchBy;

    protected override string ColumnOptionsSettingsKey =>
        ReprintSettingsKeys.UserPreferences.VolvoColumns;

    protected override string ModuleDisplayName => "Volvo";

    public ViewModel_Reprint_Volvo(
        IService_Reprint_Volvo reprintService,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SettingsCoreFacade settingsCore,
        IService_UserSessionManager sessionManager,
        IService_ReprintBatchHandoff batchHandoff,
        IService_LabelViewLauncher labelViewLauncher,
        IService_ReceivingLabelPathResolver labelPathResolver,
        IService_LabelPrinting? labelPrinting = null
    )
        : base(
            errorHandler,
            logger,
            notificationService,
            settingsCore,
            sessionManager,
            batchHandoff,
            labelViewLauncher,
            labelPathResolver
        )
    {
        _reprintService = reprintService;
        _labelPrinting = labelPrinting;
    }

    protected override IReadOnlyList<Model_ReprintSearchByOption> BuildSearchByOptions() =>
    [
        new() { Key = "part", Label = "Part Number" },
        new() { Key = "description", Label = "Part Description" },
        new() { Key = "quantity", Label = "Quantity" },
    ];

    protected override Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> LoadHistoryAsync(
        Model_ReprintHistoryFilter filter
    ) => _reprintService.GetReprintHistoryAsync(filter);

    protected override Task<Model_Dao_Result<Model_ReprintBatchResult>> ExecuteReprintAsync(
        IReadOnlyList<string> historyIds
    ) => _reprintService.ReprintAsync(historyIds);

    /// <summary>
    /// Loads the page and then counts the shared queue, so the panel can name the queue beside this page's
    /// own batch from the first moment the operator can see it (FR-067).
    /// </summary>
    public override async Task ActivateAsync()
    {
        await base.ActivateAsync();
        await RefreshSharedQueueCountAsync();
    }

    /// <summary>
    /// Reads the shared queue and publishes its count on its own name. The queue holds every operator's
    /// pending tags, so its count is reported and never used as a print scope (FR-068).
    /// </summary>
    private async Task RefreshSharedQueueCountAsync()
    {
        try
        {
            var queued = await _reprintService.GetQueuedLabelsAsync();

            if (!queued.IsSuccess || queued.Data is null)
            {
                return;
            }

            QueueScopeCounts = QueueScopeCounts with { SharedQueue = queued.Data.Count };
        }
        catch (Exception ex)
        {
            // A queue that cannot be counted reports no number rather than a wrong one; the print action
            // reads the queue again and reports the reason if it still cannot.
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    /// <summary>
    /// Prints the signed-in operator's queued Volvo tags from the application's own layout.
    /// </summary>
    /// <remarks>
    /// The re-queue procedure mints a fresh row id, so a queued tag cannot be traced back to the history row
    /// it came from. What the queue does record is the operator who queued it, so that is the scope: this
    /// page prints the signed-in operator's tags and never a colleague's.
    /// </remarks>
    /// <returns>The job's result; a refused job names the reason and sent nothing.</returns>
    protected override async Task<Model_PrintJobResult> PrintQueuedLabelsFromApplicationAsync()
    {
        if (_labelPrinting is null)
        {
            return Refused(
                "The application label printer is not available. Print the labels through LabelView instead."
            );
        }

        var employeeNumber = SignedInEmployeeNumber;

        if (employeeNumber <= 0)
        {
            return Refused("No signed-in operator. Sign in before printing a Volvo label.");
        }

        try
        {
            var queued = await _reprintService.GetQueuedLabelsAsync();

            if (!queued.IsSuccess || queued.Data is null)
            {
                return Refused(queued.ErrorMessage ?? "The queued labels could not be read.");
            }

            QueueScopeCounts = QueueScopeCounts with { SharedQueue = queued.Data.Count };

            var mine = queued
                .Data.Where(row => (row.EmployeeNumber ?? 0) == employeeNumber)
                .ToList();

            if (mine.Count == 0)
            {
                return Refused(
                    "You have no queued Volvo labels. Queue the labels first, then print them."
                );
            }

            var tags = Helper_VolvoLabelContent.BuildAll(mine);

            _logger.LogInfo(
                $"Reprint: showing {tags.Count} queued Volvo label(s) from the application's own layout for printing."
            );

            return await _labelPrinting.PreviewVolvoLabelsAsync(tags, OwnerWindowHandle);
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "The Volvo labels could not be printed from the application.",
                Enum_ErrorSeverity.Error,
                ex
            );

            return new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Failed,
                Message = ex.Message,
            };
        }
    }

    /// <summary>
    /// Repeats the job that went out last from the snapshot the label service kept, so no queue is read
    /// again for a repeat (FR-057, FR-058).
    /// </summary>
    /// <returns>The job's result.</returns>
    protected override Task<Model_PrintJobResult> RepeatQueuedLabelsAsync() =>
        _labelPrinting is null
            ? Task.FromResult(
                Refused(
                    "The application label printer is not available. Print the labels through LabelView instead."
                )
            )
            : _labelPrinting.PrintRetainedJobAsync(IntPtr.Zero);

    private static Model_PrintJobResult Refused(string reason) =>
        new()
        {
            JobId = Guid.NewGuid().ToString("N"),
            Outcome = Enum_PrintJobOutcome.Refused,
            Message = reason,
        };
}
