using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Reprint.Models;
using MTM_Receiving_Application.Module_Reprint.Settings;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Reprint.ViewModels;

/// <summary>
/// Dunnage mode of the Reprint Labels page.
/// </summary>
public partial class ViewModel_Reprint_Dunnage : ViewModel_Reprint_ModuleBase
{
    private readonly IService_Reprint_Dunnage _reprintService;
    private readonly IService_LabelPrinting? _labelPrinting;

    /// <summary>This page has a native dunnage layout, so its print action prints from the application.</summary>
    public override bool ShowsLabelPrintActions => _labelPrinting is not null;

    protected override string SearchBySettingsKey =>
        ReprintSettingsKeys.UserPreferences.DunnageSearchBy;

    protected override string ColumnOptionsSettingsKey =>
        ReprintSettingsKeys.UserPreferences.DunnageColumns;

    protected override string ModuleDisplayName => "Non-Inventoried Labels";

    public ViewModel_Reprint_Dunnage(
        IService_Reprint_Dunnage reprintService,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SettingsCoreFacade settingsCore,
        IService_UserSessionManager sessionManager,
        IService_ReprintBatchHandoff batchHandoff,
        IService_LabelPrinting? labelPrinting = null
    )
        : base(
            errorHandler,
            logger,
            notificationService,
            settingsCore,
            sessionManager,
            batchHandoff,
            offersMiniLabelPrint: true
        )
    {
        _reprintService = reprintService;
        _labelPrinting = labelPrinting;
    }

    protected override IReadOnlyList<Model_ReprintSearchByOption> BuildSearchByOptions() =>
    (Model_ReprintSearchByOption[])[
        new() { Key = "part", Label = "Part Number" },
        new() { Key = "po", Label = "PO Number" },
        new() { Key = "type", Label = "Type" },
        new() { Key = "quantity", Label = "Quantity" },
    ];

    protected override Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> LoadHistoryAsync(
        Model_ReprintHistoryFilter filter
    ) => _reprintService.GetReprintHistoryAsync(filter);

    /// <summary>
    /// Loads the page and then counts the shared queue, so the panel can name the queue beside this
    /// page's own batch from the first moment the operator can see it (FR-067).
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

    protected override Task<Model_Dao_Result<Model_ReprintBatchResult>> ExecuteReprintAsync(
        IReadOnlyList<string> historyIds
    ) => _reprintService.ReprintAsync(historyIds);

    /// <summary>
    /// Prints only the tags this page just queued, from the application's own dunnage layout. The queue holds
    /// every operator's pending tags, so only the rows reprinted here print.
    /// </summary>
    /// <returns>The job's result; a refused job names the reason and sent nothing.</returns>
    protected override Task<Model_PrintJobResult> PrintQueuedLabelsFromApplicationAsync() =>
        PrintQueuedAsync(useMiniLabel: false);

    /// <summary>Prints the tags this page just queued on the miniature dunnage tag.</summary>
    /// <returns>The job's result; a refused job names the reason and sent nothing.</returns>
    protected override Task<Model_PrintJobResult> PrintQueuedMiniLabelsFromApplicationAsync() =>
        PrintQueuedAsync(useMiniLabel: true);

    private async Task<Model_PrintJobResult> PrintQueuedAsync(bool useMiniLabel)
    {
        if (_labelPrinting is null)
        {
            return Refused(
                "The application label printer is not available, so nothing was printed."
            );
        }

        var queuedLoadIds = QueuedLoadIds;

        if (queuedLoadIds.Count == 0)
        {
            return Refused(
                "Queue the labels first; the application prints the tags this page queued."
            );
        }

        try
        {
            var queued = await _reprintService.GetQueuedLabelsAsync();

            if (!queued.IsSuccess || queued.Data is null)
            {
                return Refused(queued.ErrorMessage ?? "The queued labels could not be read.");
            }

            QueueScopeCounts = QueueScopeCounts with { SharedQueue = queued.Data.Count };

            var loads = queued
                .Data.Where(load => queuedLoadIds.Contains(load.LoadUuid.ToString()))
                .ToList();

            if (loads.Count == 0)
            {
                return Refused(
                    "The reprinted tags are no longer in the queue, so there is nothing to print."
                );
            }

            var tags = Helper_DunnageLabelContent.BuildAll(loads);

            return useMiniLabel
                ? await _labelPrinting.PreviewDunnageMiniLabelsAsync(
                    tags,
                    GetWindowHandle?.Invoke() ?? IntPtr.Zero
                )
                : await _labelPrinting.PreviewDunnageLabelsAsync(
                    tags,
                    GetWindowHandle?.Invoke() ?? IntPtr.Zero
                );
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "The dunnage labels could not be printed from the application.",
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
                    "The application label printer is not available, so the job could not be sent again."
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
