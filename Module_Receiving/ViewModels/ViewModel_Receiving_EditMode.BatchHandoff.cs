using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// The save seam: once storage has accepted the rows, the batch is published for Reprint Labels.
/// </summary>
/// <remarks>
/// A failed save publishes nothing. A short save publishes what storage accepted, reports how many
/// rows did not save, and leaves those rows marked. Saving never prints: the handoff only opens
/// Reprint, and physical output still needs the operator's click and confirmation.
/// </remarks>
public partial class ViewModel_Receiving_EditMode
{
    private string? _pendingBatchId;
    private string _pendingSourcePartId = string.Empty;
    private string _pendingTargetPartId = string.Empty;
    private IReadOnlyList<Model_ReceivingLoad> _pendingBatchRows = (Model_ReceivingLoad[])[];

    /// <summary>The rows the last save actually wrote, so the handoff names those and no others.</summary>
    private IReadOnlyList<Model_ReceivingLoad> _lastSavedRows = (Model_ReceivingLoad[])[];

    /// <summary>The short-save status, in the operator's words, loaded from settings on activation.</summary>
    private string _shortSaveStatusText = DefaultUiText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.ShortSaveStatus
    );

    private static string DefaultUiText(string key) =>
        Settings.ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
            ? value
            : string.Empty;

    /// <summary>The operator's name for the banner and the report, or the employee number alone.</summary>
    private string OperatorName()
    {
        var user = _sessionManager.CurrentSession?.User;
        return string.IsNullOrWhiteSpace(user?.FullName)
            ? (user?.EmployeeNumber ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : user!.FullName;
    }

    /// <summary>
    /// Mints this save's identity once, so every line the save logs and the handoff it publishes
    /// share one id (FR-064).
    /// </summary>
    private string EnsureBatchId() => _pendingBatchId ??= Helper_ReceivingBatchId.Next(DateTime.Now);

    /// <summary>
    /// Drops an identity minted for a save that threw, so the next attempt is its own batch rather
    /// than a continuation of a batch that never existed.
    /// </summary>
    private void DiscardPendingBatch()
    {
        _pendingBatchId = null;
        _pendingBatchRows = (Model_ReceivingLoad[])[];
        _pendingSourcePartId = string.Empty;
        _pendingTargetPartId = string.Empty;
    }

    private void RememberBatch(Model_ReceivingBatchEditResult result)
    {
        _pendingBatchId = result.BatchId;
        _pendingBatchRows = result.AppliedRows;
        _pendingSourcePartId = ReadSourcePart(result);
        _pendingTargetPartId = result.TargetPartId ?? _pendingSourcePartId;
    }

    /// <summary>
    /// The part the skids carried before the batch. Applied rows already carry the new part, so the
    /// before value is read from the recorded changes and falls back to the rows only when the part
    /// was not part of the batch.
    /// </summary>
    private static string ReadSourcePart(Model_ReceivingBatchEditResult result)
    {
        var beforePart = result
            .BeforeAndAfter.SelectMany(row => row.Changes)
            .Where(change => change.FieldKey == Enum_ReceivingBatchFieldKey.PartId)
            .Select(change => change.BeforeText.Trim())
            .Where(text => text.Length > 0)
            .GroupBy(text => text, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => group.Count())
            .Select(group => group.Key)
            .FirstOrDefault();

        return beforePart ?? DominantPart(result.AppliedRows);
    }

    /// <summary>The part most of these skids carry, which is the part the batch is about.</summary>
    private static string DominantPart(IEnumerable<Model_ReceivingLoad> rows) =>
        rows.Where(row => !string.IsNullOrWhiteSpace(row.PartID))
            .GroupBy(row => row.PartID)
            .OrderByDescending(group => group.Count())
            .Select(group => group.Key)
            .FirstOrDefault()
        ?? string.Empty;

    /// <summary>
    /// Publishes the batch that storage just accepted.
    /// </summary>
    partial void OnBatchSaveCompleted(int requestedRowCount, int persistedRowCount)
    {
        if (requestedRowCount <= 0)
        {
            return;
        }

        var rows = _pendingBatchRows.Count > 0 ? _pendingBatchRows : _lastSavedRows;
        var batchId = _pendingBatchId ?? Helper_ReceivingBatchId.Next(DateTime.Now);
        var shortCount = Math.Max(0, requestedRowCount - persistedRowCount);

        var persistedRows = persistedRowCount >= rows.Count
            ? rows.ToList()
            : rows.Take(Math.Max(0, persistedRowCount)).ToList();

        if (_pendingSourcePartId.Length == 0)
        {
            _pendingSourcePartId = DominantPart(persistedRows);
            _pendingTargetPartId = _pendingSourcePartId;
        }

        foreach (var row in persistedRows)
        {
            row.HasPendingBatchChange = false;
        }

        if (shortCount > 0)
        {
            StatusMessage = string.Format(
                System.Globalization.CultureInfo.CurrentCulture,
                _shortSaveStatusText,
                batchId,
                shortCount,
                shortCount == 1 ? string.Empty : "s"
            );
        }

        var reconciliation = Reconciliation;

        var handoff = new Model_ReprintBatchHandoff
        {
            BatchId = batchId,
            SourceModule = "Module_Receiving",
            SourcePartId = _pendingSourcePartId,
            TargetPartId = _pendingTargetPartId,
            AffectedHistoryIds = [],
            AffectedLoadIds = persistedRows
                .Select(row => row.LoadID.ToString())
                .Distinct()
                .ToList(),
            AffectedLocations = persistedRows
                .Select(row => row.InitialLocation?.Trim() ?? string.Empty)
                .Where(location => location.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            SelectedTotal = reconciliation.SelectedTotal,
            ExpectedTotal = reconciliation.ExpectedTotal,
            Variance = reconciliation.Variance,
            Tolerance = reconciliation.Tolerance,
            CreatedUtc = DateTime.UtcNow,
            CreatedByUserId = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0,
            CreatedByDisplayName = OperatorName(),
            SourceMode = CurrentDataSource,
        };

        _reprintBatchHandoff.Set(handoff);

        _logger.LogInfo(
            $"Batch {batchId}: saved {persistedRows.Count} of {requestedRowCount} row(s); handoff published for Reprint"
        );

        _pendingBatchId = null;
        _pendingBatchRows = (Model_ReceivingLoad[])[];
        _pendingSourcePartId = string.Empty;
        _pendingTargetPartId = string.Empty;
    }
}
