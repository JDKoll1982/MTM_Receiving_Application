using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// The behaviour behind the Non-PO reference dialog: the loaded part default applies only to an
/// untouched field, confirmation waits for that default to be known, an overwrite is decided inline,
/// a failed write keeps the dialog open with the typed values and a retry, saving to the list and
/// updating the default are separate opt-ins, and each saved reference is removed only after its own
/// inline confirmation (FR-025, FR-026, FR-028, FR-035).
/// </summary>
public partial class ViewModel_Receiving_NonPOEntryDialog : ObservableObject
{
    private readonly IService_MySQL_Receiving _receivingService;
    private readonly IService_ErrorHandler _errorHandler;
    private readonly string? _partId;
    private readonly string _updatedBy;

    private string? _savedPartDefaultValue;
    private string? _savedToListReference;
    private bool _isApplyingDefault;
    private bool _hasOperatorTyped;

    public ViewModel_Receiving_NonPOEntryDialog(
        IService_MySQL_Receiving receivingService,
        IService_ErrorHandler errorHandler,
        string? partId,
        string? updatedBy
    )
    {
        _receivingService =
            receivingService ?? throw new ArgumentNullException(nameof(receivingService));
        _errorHandler = errorHandler ?? throw new ArgumentNullException(nameof(errorHandler));
        _partId = string.IsNullOrWhiteSpace(partId) ? null : partId.Trim();
        _updatedBy = string.IsNullOrWhiteSpace(updatedBy) ? "System" : updatedBy.Trim();
    }

    /// <summary>Raised once the reference is accepted, so the view can close the dialog.</summary>
    public event EventHandler? Accepted;

    /// <summary>Raised after a saved reference is removed, so the view can move focus to the next row.</summary>
    public event EventHandler? RowRemoved;

    /// <summary>The saved references, each with its own inline delete state.</summary>
    public ObservableCollection<Model_ReceivingNonPOEntryRow> SavedEntries { get; } = new();

    /// <summary>The index the last removed reference held, for the view's focus move (FR-035).</summary>
    public int LastRemovedRowIndex { get; private set; }

    /// <summary>The reference the operator typed or picked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConfirmEnabled))]
    public partial string ReferenceText { get; set; } = string.Empty;

    /// <summary>The saved reference picked from the list, when the picker is used.</summary>
    [ObservableProperty]
    public partial Model_ReceivingNonPOEntryRow? SelectedSavedEntry { get; set; }

    /// <summary>The separate opt-in that stores the reference in the saved list (FR-026).</summary>
    [ObservableProperty]
    public partial bool SaveForNextTime { get; set; } = true;

    /// <summary>The separate opt-in that updates the part's default reference (FR-026).</summary>
    [ObservableProperty]
    public partial bool UpdatePartDefault { get; set; } = true;

    /// <summary>True when the dialog is offered the part-default opt-in, which needs a part.</summary>
    public bool IsPartDefaultOptionVisible => _partId is not null;

    /// <summary>
    /// True once the initial part default has been read (or its read failed), so confirmation is
    /// never answered before the default is known (FR-025).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConfirmEnabled))]
    public partial bool IsInitialDefaultKnown { get; set; }

    /// <summary>True while a write is in flight; every write entry point is disabled and re-entrant.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConfirmEnabled))]
    public partial bool IsBusy { get; set; }

    /// <summary>The safe operator message of the last failed write, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFailure))]
    public partial string FailureMessage { get; set; } = string.Empty;

    /// <summary>True when the dialog shows a failure with a retry.</summary>
    public bool HasFailure => !string.IsNullOrWhiteSpace(FailureMessage);

    /// <summary>True while the inline overwrite prompt is shown inside the dialog (FR-026).</summary>
    [ObservableProperty]
    public partial bool IsOverwritePromptVisible { get; set; }

    /// <summary>The inline overwrite prompt's text.</summary>
    [ObservableProperty]
    public partial string OverwritePromptText { get; set; } = string.Empty;

    /// <summary>The accepted reference, or null while the dialog is still open.</summary>
    [ObservableProperty]
    public partial string? Result { get; set; }

    /// <summary>True when the reference may be confirmed: the default is known and a value is typed.</summary>
    public bool IsConfirmEnabled =>
        IsInitialDefaultKnown && !IsBusy && !string.IsNullOrWhiteSpace(ReferenceText);

    /// <summary>True when at least one saved reference is shown.</summary>
    public bool HasSavedEntries => SavedEntries.Count > 0;

    /// <summary>
    /// Reads the saved references and then the part's stored default. Nothing the operator has typed
    /// by the time the reads return is overwritten, and confirmation stays blocked until both reads
    /// have settled (FR-025).
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            await LoadSavedEntriesAsync();
            await LoadPartDefaultAsync();
        }
        finally
        {
            IsInitialDefaultKnown = true;
        }
    }

    private async Task LoadSavedEntriesAsync()
    {
        var result = await _receivingService.GetNonPOEntriesAsync();
        if (!result.IsSuccess || result.Data is null)
        {
            return;
        }

        foreach (var entry in result.Data)
        {
            if (entry is null)
            {
                continue;
            }

            SavedEntries.Add(new Model_ReceivingNonPOEntryRow(entry));
        }

        OnPropertyChanged(nameof(HasSavedEntries));
    }

    private async Task LoadPartDefaultAsync()
    {
        if (_partId is null)
        {
            return;
        }

        var result = await _receivingService.GetNonPOPartDefaultAsync(_partId);
        if (!result.IsSuccess || string.IsNullOrWhiteSpace(result.Data))
        {
            return;
        }

        _savedPartDefaultValue = result.Data.Trim();
        ApplyDefaultToUntouchedField(_savedPartDefaultValue);

        var matchingRow = SavedEntries.FirstOrDefault(row =>
            string.Equals(row.Value, _savedPartDefaultValue, StringComparison.OrdinalIgnoreCase)
        );

        if (matchingRow is not null)
        {
            _isApplyingDefault = true;
            try
            {
                SelectedSavedEntry = matchingRow;
            }
            finally
            {
                _isApplyingDefault = false;
            }
        }
    }

    /// <summary>
    /// Applies the loaded default only while the field is still untouched: text the operator has
    /// typed is never replaced by a default that arrived later (FR-025).
    /// </summary>
    private void ApplyDefaultToUntouchedField(string value)
    {
        if (_hasOperatorTyped || !string.IsNullOrWhiteSpace(ReferenceText))
        {
            return;
        }

        _isApplyingDefault = true;
        try
        {
            ReferenceText = value;
        }
        finally
        {
            _isApplyingDefault = false;
        }
    }

    partial void OnReferenceTextChanged(string value)
    {
        if (!_isApplyingDefault)
        {
            _hasOperatorTyped = true;
        }
    }

    partial void OnSelectedSavedEntryChanged(Model_ReceivingNonPOEntryRow? value)
    {
        if (value is null || _isApplyingDefault)
        {
            return;
        }

        _hasOperatorTyped = true;
        ReferenceText = value.Value;
    }

    /// <summary>
    /// Confirms the typed reference. A failed write keeps the dialog open with the typed values and a
    /// retry; an existing part default that differs is confirmed inline before it is overwritten;
    /// saving to the list and updating the default each happen only when their own opt-in is ticked
    /// (FR-026).
    /// </summary>
    [RelayCommand]
    public async Task ConfirmAsync()
    {
        if (!IsConfirmEnabled || IsOverwritePromptVisible)
        {
            return;
        }

        IsBusy = true;

        try
        {
            ClearFailure();

            var reference = ReferenceText.Trim();

            if (!await SaveReferenceToListAsync(reference))
            {
                return;
            }

            if (!WantsPartDefaultWrite())
            {
                Complete(reference);
                return;
            }

            if (IsOverwriteRequired(reference))
            {
                OverwritePromptText = BuildOverwritePromptText(reference);
                IsOverwritePromptVisible = true;
                return;
            }

            if (await SavePartDefaultAsync(reference))
            {
                Complete(reference);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// The operator chose to overwrite the stored part default, answering the prompt inside the same
    /// dialog (FR-026).
    /// </summary>
    [RelayCommand]
    public async Task ConfirmOverwriteAsync()
    {
        if (!IsOverwritePromptVisible || IsBusy)
        {
            return;
        }

        IsBusy = true;

        try
        {
            ClearFailure();

            var reference = ReferenceText.Trim();
            if (await SavePartDefaultAsync(reference))
            {
                IsOverwritePromptVisible = false;
                Complete(reference);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// The operator kept the stored part default. The typed reference is still accepted, so the
    /// dialog closes with it and the earlier list write stands (FR-026).
    /// </summary>
    [RelayCommand]
    public void KeepExistingDefault()
    {
        if (!IsOverwritePromptVisible)
        {
            return;
        }

        IsOverwritePromptVisible = false;
        Complete(ReferenceText.Trim());
    }

    private bool WantsPartDefaultWrite() => _partId is not null && UpdatePartDefault;

    private bool IsOverwriteRequired(string reference) =>
        !string.IsNullOrWhiteSpace(_savedPartDefaultValue)
        && !string.Equals(_savedPartDefaultValue, reference, StringComparison.OrdinalIgnoreCase);

    private string BuildOverwritePromptText(string reference) =>
        $"Part {_partId} already has '{_savedPartDefaultValue}' saved. Overwrite it with '{reference}' for future non-PO prompts?";

    private async Task<bool> SaveReferenceToListAsync(string reference)
    {
        if (!SaveForNextTime)
        {
            return true;
        }

        // A retry after a later failure must not store the same reference twice.
        if (string.Equals(_savedToListReference, reference, StringComparison.Ordinal))
        {
            return true;
        }

        var result = await _receivingService.SaveNonPOEntryAsync(reference, _updatedBy);
        if (result.IsSuccess)
        {
            _savedToListReference = reference;
            return true;
        }

        await ReportFailureAsync(
            "The reference could not be saved to the list. Select Retry.",
            result
        );
        return false;
    }

    private async Task<bool> SavePartDefaultAsync(string reference)
    {
        if (_partId is null)
        {
            return true;
        }

        var result = await _receivingService.SaveNonPOPartDefaultAsync(
            _partId,
            reference,
            _updatedBy
        );
        if (result.IsSuccess)
        {
            _savedPartDefaultValue = reference;
            return true;
        }

        await ReportFailureAsync("The part default could not be updated. Select Retry.", result);
        return false;
    }

    private void Complete(string reference)
    {
        Result = reference;
        Accepted?.Invoke(this, EventArgs.Empty);
    }

    private void ClearFailure()
    {
        FailureMessage = string.Empty;
    }

    private async Task ReportFailureAsync(string operatorAction, Model_Dao_Result result)
    {
        var incident = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
            _errorHandler,
            operatorAction,
            result
        );

        FailureMessage = incident.OperatorMessage;
    }

    /// <summary>
    /// Opens the inline confirmation for one saved reference. The delete itself only happens when the
    /// operator picks Delete, and Cancel stays the safe choice (FR-035).
    /// </summary>
    [RelayCommand]
    public void RequestDelete(Model_ReceivingNonPOEntryRow? row)
    {
        if (row is null || row.IsDeletePending)
        {
            return;
        }

        foreach (var other in SavedEntries)
        {
            if (!ReferenceEquals(other, row))
            {
                other.IsDeletePromptOpen = false;
            }
        }

        row.IsDeleteFailed = false;
        row.IsDeletePromptOpen = true;
    }

    /// <summary>Closes a row's inline delete prompt without deleting its reference.</summary>
    [RelayCommand]
    public void CancelDelete(Model_ReceivingNonPOEntryRow? row)
    {
        if (row is null)
        {
            return;
        }

        row.IsDeletePromptOpen = false;
    }

    /// <summary>
    /// Deletes one saved reference. A double click is ignored while the delete is in flight, the
    /// failure keeps the row and shows its retry, and a confirmed removal tells the view to move
    /// focus to the next row (FR-035).
    /// </summary>
    [RelayCommand]
    public async Task ConfirmDeleteAsync(Model_ReceivingNonPOEntryRow? row)
    {
        if (row is null || row.IsDeletePending)
        {
            return;
        }

        row.IsDeletePromptOpen = false;
        row.IsDeletePending = true;
        row.IsDeleteFailed = false;
        row.DeleteFailureText = string.Empty;

        try
        {
            var result = await _receivingService.DeleteNonPOEntryAsync(row.Id);
            if (!result.IsSuccess)
            {
                var incident = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
                    _errorHandler,
                    "The saved reference could not be removed. Select Retry.",
                    result
                );

                row.DeleteFailureText = incident.OperatorMessage;
                row.IsDeleteFailed = true;
                return;
            }

            LastRemovedRowIndex = SavedEntries.IndexOf(row);
            SavedEntries.Remove(row);
            OnPropertyChanged(nameof(HasSavedEntries));
            RowRemoved?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            row.IsDeletePending = false;
        }
    }
}
