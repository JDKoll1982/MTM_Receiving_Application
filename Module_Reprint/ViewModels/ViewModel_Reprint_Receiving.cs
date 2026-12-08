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
using MTM_Receiving_Application.Module_Reprint.Models;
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
        IService_LabelViewLauncher labelViewLauncher,
        IService_ReceivingLabelPathResolver labelPathResolver,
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
            labelViewLauncher,
            labelPathResolver
        )
    {
        _reprintService = reprintService;
        _labelPrinting = labelPrinting;
        _inforVisual = inforVisual;
    }

    protected override IReadOnlyList<Model_ReprintSearchByOption> BuildSearchByOptions() =>
    [
        new() { Key = "part", Label = "Part Number" },
        new() { Key = "po", Label = "PO Number" },
        new() { Key = "description", Label = "Part Description" },
        new() { Key = "vendor", Label = "Vendor" },
        new() { Key = "heat", Label = "Heat / Lot" },
        new() { Key = "location", Label = "Location" },
    ];

    protected override Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> LoadHistoryAsync(
        Model_ReprintHistoryFilter filter
    ) => _reprintService.GetReprintHistoryAsync(filter);

    protected override Task<Model_Dao_Result<Model_ReprintBatchResult>> ExecuteReprintAsync(
        IReadOnlyList<string> historyIds
    ) => _reprintService.ReprintAsync(historyIds);

    /// <summary>
    /// Prints only the tags this page just queued, from the application's own receiving layout.
    /// </summary>
    protected override async Task PrintQueuedLabelsFromApplicationAsync()
    {
        if (_labelPrinting is null)
        {
            ShowStatus(
                "The application label printer is not available. Print the labels through LabelView instead.",
                InfoBarSeverity.Warning
            );
            return;
        }

        var queuedLoadIds = QueuedLoadIds;

        if (queuedLoadIds.Count == 0)
        {
            ShowStatus(
                "Queue the labels first; the application prints the tags this page queued.",
                InfoBarSeverity.Warning
            );
            return;
        }

        try
        {
            var queued = await _reprintService.GetQueuedLabelsAsync();

            if (!queued.IsSuccess || queued.Data is null)
            {
                ShowStatus(
                    queued.ErrorMessage ?? "The queued labels could not be read.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            // The queue holds every operator's pending tags, so only the rows reprinted here print.
            var loads = queued
                .Data.Where(load => queuedLoadIds.Contains(load.LoadID.ToString()))
                .ToList();

            if (loads.Count == 0)
            {
                ShowStatus(
                    "The reprinted tags are no longer in the queue, so there is nothing to print.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            var tags = Helper_ReceivingLabelContent.Build(loads);
            tags = await Helper_ReceivingLabelScrapType.ApplyAsync(_inforVisual, tags);

            _logger.LogInfo(
                $"Reprint: showing {tags.Count} queued receiving label(s) from the application's own layout for printing."
            );

            var result = await _labelPrinting.PreviewReceivingLabelsAsync(tags, OwnerWindowHandle);

            if (!result.WasPrinted)
            {
                ShowStatus(
                    result.Message ?? "Printing was cancelled.",
                    result.Message is null ? InfoBarSeverity.Informational : InfoBarSeverity.Warning
                );
                return;
            }

            ShowStatus(
                $"Printed {result.LabelsPrinted} receiving label(s) from the application.",
                InfoBarSeverity.Success
            );
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "The receiving labels could not be printed from the application.",
                Enum_ErrorSeverity.Error,
                ex
            );
        }
    }
}
