using System;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// Opens the batch window on the current selection, then folds what the window applied back into the
/// selection bar.
/// </summary>
/// <remarks>
/// The window needs a <c>ContentDialog</c> on the UI thread, so the view presents it. Everything
/// else stays here: which rows the window is given, and what the bar shows once it closes.
/// </remarks>
public partial class ViewModel_Receiving_EditMode
{
    private TaskCompletionSource<bool>? _batchDialogCompletion;

    /// <summary>Raised when a batch window is ready to be presented.</summary>
    public event EventHandler<ViewModel_Receiving_BatchEdit>? BatchEditDialogRequested;

    /// <summary>
    /// Called by the view once the window has closed, so the bar reflects what was applied.
    /// </summary>
    public void CompleteBatchEdit(bool applied)
    {
        _batchDialogCompletion?.TrySetResult(applied);
    }

    private partial async Task OnBatchEditRequestedAsync()
    {
        var rows = _allLoads
            .Where(load => load.IsSelected && !_deletedLoads.Contains(load))
            .ToList();

        if (rows.Count == 0 || BatchEditDialogRequested is null)
        {
            return;
        }

        var batchEdit = new ViewModel_Receiving_BatchEdit(
            rows,
            CurrentDataSource,
            _inforVisual,
            _qualityHoldWarning,
            _receivingSettings,
            _errorHandler,
            _logger,
            _notificationService
        );

        _batchDialogCompletion = new TaskCompletionSource<bool>();
        BatchEditDialogRequested.Invoke(this, batchEdit);
        var applied = await _batchDialogCompletion.Task;
        _batchDialogCompletion = null;

        if (applied)
        {
            RememberBatch(batchEdit.LastResult);
        }

        if (!applied)
        {
            return;
        }

        RecomputeSelectionSummary();
        RefreshReconciliation();
        StatusMessage = string.Format(
            System.Globalization.CultureInfo.CurrentCulture,
            SelectedText(Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.AppliedInMemory),
            rows.Count,
            rows.Count == 1 ? string.Empty : "s"
        );
    }

    private static string SelectedText(string key) =>
        Settings.ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
            ? value
            : string.Empty;
}
