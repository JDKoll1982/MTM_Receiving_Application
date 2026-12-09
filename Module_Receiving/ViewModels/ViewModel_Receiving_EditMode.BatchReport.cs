using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// The batch report seam: the view presents the report window, and that window prints through the
/// one preview like every other surface.
/// </summary>
/// <remarks>
/// The batch reported is the one the last save published. When no save has run, the report describes
/// the current selection, so the operator can print what they are about to save.
/// </remarks>
public partial class ViewModel_Receiving_EditMode
{
    /// <summary>Raised when the batch report is ready to be presented.</summary>
    public event EventHandler<ViewModel_Receiving_BatchReport>? BatchReportRequested;

    private partial Task OnPrintReportRequestedAsync()
    {
        var skids = SkidsForReport();

        if (skids.Count == 0)
        {
            StatusMessage = ReportText(ReceivingSettingsKeys.BatchEdit.UiText.ReportNoSkids);
            return Task.CompletedTask;
        }

        var batch = _reprintBatchHandoff.Current ?? BuildBatchForSelection(skids);
        var report = new ViewModel_Receiving_BatchReport(
            batch,
            skids,
            _reconciliationTolerance,
            _logger,
            App.GetService<Module_Shared.Contracts.IService_SharedPrintPreviewLauncher>(),
            App.GetService<Module_Shared.Contracts.IService_SharedPrintPdf>()
        );

        BatchReportRequested?.Invoke(this, report);
        return Task.CompletedTask;
    }

    /// <summary>
    /// The skids the report is about: the saved batch's own skids when it still lists them, and the
    /// current selection otherwise.
    /// </summary>
    private IReadOnlyList<Model_ReceivingLoad> SkidsForReport()
    {
        if (_reprintBatchHandoff.Current?.AffectedLoadIds is { Count: > 0 } affectedIds)
        {
            var affected = affectedIds.ToHashSet(StringComparer.Ordinal);
            var fromBatch = _allLoads
                .Where(load => affected.Contains(load.LoadID.ToString()))
                .ToList();

            if (fromBatch.Count > 0)
            {
                return fromBatch;
            }
        }

        return _allLoads.Where(load => load.IsSelected && !_deletedLoads.Contains(load)).ToList();
    }

    /// <summary>
    /// Describes the current selection as a batch so its report can be printed before it is saved.
    /// </summary>
    private Model_ReprintBatchHandoff BuildBatchForSelection(
        IReadOnlyList<Model_ReceivingLoad> skids
    )
    {
        var reconciliation = Reconciliation;
        var part = DominantPart(skids);

        return new Model_ReprintBatchHandoff
        {
            BatchId = Helper_ReceivingBatchId.Next(DateTime.Now),
            SourceModule = "Module_Receiving",
            SourcePartId = part,
            TargetPartId = part,
            AffectedHistoryIds = [],
            AffectedLoadIds = skids
                .Select(skid => skid.LoadID.ToString())
                .Distinct()
                .ToList(),
            AffectedLocations = skids
                .Select(skid => skid.InitialLocation?.Trim() ?? string.Empty)
                .Where(location => location.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            SelectedTotal = reconciliation.SelectedTotal,
            ExpectedTotal = reconciliation.ExpectedTotal,
            Variance = reconciliation.Variance,
            Tolerance = reconciliation.Tolerance,
            CreatedUtc = DateTime.UtcNow,
            CreatedByUserId = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0,
            SourceMode = CurrentDataSource,
        };
    }

    private static string ReportText(string key) =>
        ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
            ? value
            : string.Empty;
}
