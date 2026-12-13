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
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Reprint.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Reprint.Settings;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Module_Reprint.ViewModels;

/// <summary>
/// Receiving mode of the Reprint Labels page.
/// </summary>
public partial class ViewModel_Reprint_Receiving : ViewModel_Reprint_ModuleBase
{
    private readonly IService_Reprint_Receiving _reprintService;
    private readonly IService_LabelPrinting? _labelPrinting;
    private readonly IService_InforVisual? _inforVisual;

    protected override string SearchBySettingsKey =>
        ReprintSettingsKeys.UserPreferences.ReceivingSearchBy;

    protected override string ColumnOptionsSettingsKey =>
        ReprintSettingsKeys.UserPreferences.ReceivingColumns;

    protected override string ModuleDisplayName => "Receiving";

    /// <summary>Receiving history carries a location and a heat or lot, so both are offered.</summary>
    protected override bool OffersLocationAndHeatColumns => true;

    /// <summary>The receiving label has an application layout, so the page can print it itself.</summary>
    public override bool ShowsLabelPrintActions => _labelPrinting is not null;

    public ViewModel_Reprint_Receiving(
        IService_Reprint_Receiving reprintService,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SettingsCoreFacade settingsCore,
        IService_UserSessionManager sessionManager,
        IService_ReprintBatchHandoff batchHandoff,
        IService_LabelPrinting? labelPrinting = null,
        IService_InforVisual? inforVisual = null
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
        _inforVisual = inforVisual;
    }

    protected override IReadOnlyList<Model_ReprintSearchByOption> BuildSearchByOptions() =>
    (Model_ReprintSearchByOption[])[
        new() { Key = "part", Label = "Part Number" },
        new() { Key = "po", Label = "PO Number" },
        new() { Key = "description", Label = "Part Description" },
        new() { Key = "vendor", Label = "Vendor" },
        new() { Key = "heat", Label = "Heat / Lot" },
        new() { Key = "location", Label = "Location" },
    ];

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
    /// <returns>The queued loads, or null when they could not be read.</returns>
    private async Task<List<Model_ReceivingLoad>?> RefreshSharedQueueCountAsync()
    {
        try
        {
            var queued = await _reprintService.GetQueuedLabelsAsync();

            if (!queued.IsSuccess || queued.Data is null)
            {
                return null;
            }

            QueueScopeCounts = QueueScopeCounts with { SharedQueue = queued.Data.Count };
            return queued.Data;
        }
        catch (Exception)
        {
            // A queue that cannot be counted reports no number rather than a wrong one; the print action
            // reads the queue again and reports the reason if it still cannot.
            return null;
        }
    }

    protected override async Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> LoadHistoryAsync(
        Model_ReprintHistoryFilter filter
    )
    {
        var result = await _reprintService.GetReprintHistoryAsync(filter);

        if (!result.IsSuccess || result.Data is null)
        {
            return result;
        }

        // The grid shows only the marking the label will print, so a part the enabled list no longer
        // covers shows none. The history row keeps the codes it was recorded with; only what the page
        // shows is narrowed.
        var enabledParts = await _reprintService.GetEnabledLotMarkingPartsAsync();

        foreach (
            var row in result.Data.Where(row =>
                !enabledParts.Contains(row.Part?.Trim() ?? string.Empty)
            )
        )
        {
            row.HeatShapeCode = string.Empty;
            row.HeatColorCode = string.Empty;
        }

        return result;
    }

    protected override Task<Model_Dao_Result<Model_ReprintBatchResult>> ExecuteReprintAsync(
        IReadOnlyList<string> historyIds
    ) => _reprintService.ReprintAsync(historyIds);

    /// <summary>
    /// Prints only the tags this page just queued, from the application's own receiving layout.
    /// </summary>
    protected override Task<Model_PrintJobResult> PrintQueuedLabelsFromApplicationAsync() =>
        PrintQueuedAsync(useMiniLabel: false);

    /// <summary>
    /// Prints the tags this page just queued on the miniature receiving label.
    /// </summary>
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

            // The queue holds every operator's pending tags, so only the rows reprinted here print.
            var loads = queued
                .Data.Where(load => queuedLoadIds.Contains(load.LoadID.ToString()))
                .ToList();

            if (loads.Count == 0)
            {
                return Refused(
                    "The reprinted tags are no longer in the queue, so there is nothing to print."
                );
            }

            var tags = Helper_ReceivingLabelContent.Build(
                loads,
                await _reprintService.GetEnabledLotMarkingPartsAsync(),
                await _reprintService.GetWeldedCoilPartsAsync()
            );
            tags = await Helper_ReceivingLabelScrapType.ApplyAsync(_inforVisual, tags);

            _logger.LogInfo(
                $"Reprint: showing {tags.Count} queued receiving label(s) from the application's own layout for printing."
            );

            return useMiniLabel
                ? await _labelPrinting.PreviewReceivingMiniLabelsAsync(tags, OwnerWindowHandle)
                : await _labelPrinting.PreviewReceivingLabelsAsync(tags, OwnerWindowHandle);
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "The receiving labels could not be printed from the application.",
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
