using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// Checks the selection against the total on the transfer paperwork.
/// </summary>
/// <remarks>
/// The expected total is held as the operator typed it and is never rewritten, so the app cannot
/// quietly make a shortfall disappear. Every change to the selection or to that text recomputes the
/// comparison and discards any earlier acknowledgement, because the acknowledgement was given for a
/// batch that no longer exists.
/// </remarks>
public partial class ViewModel_Receiving_EditMode
{
    private decimal _reconciliationTolerance = 25m;

    /// <summary>
    /// The set of skids the last comparison was built from. A selection that changes without moving
    /// the totals still changes this, which is what discards an acknowledgement given for a batch
    /// that no longer exists.
    /// </summary>
    private string _reconciliationSelection = string.Empty;

    [ObservableProperty]
    public partial Model_ReceivingBatchReconciliation Reconciliation { get; set; } = Helper_ReceivingBatchReconciliation.Compute(0m, null, 25m);

    /// <summary>What the operator typed. Kept as text so a bad value is shown back unchanged.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasExpectedTotal))]
    public partial string ExpectedTotalText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReconciliationBalanceText))]
    public partial string ReconciliationExpectedTotalLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ReconciliationSelectedTotalLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ReconciliationVarianceLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ReconciliationAcknowledgementLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ReconciliationWarningText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReconciliationBalanceText))]
    public partial string ReconciliationBalancedText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReconciliationBalanceText))]
    public partial string ReconciliationWithinToleranceText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReconciliationBalanceText))]
    public partial string ReconciliationOverText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReconciliationBalanceText))]
    public partial string ReconciliationShortText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReconciliationBalanceText))]
    public partial string ReconciliationNotCheckedText { get; set; } = string.Empty;

    /// <summary>True when the operator has typed an expected total.</summary>
    public bool HasExpectedTotal => !string.IsNullOrWhiteSpace(ExpectedTotalText);

    /// <summary>The balance state in the operator's words.</summary>
    public string ReconciliationBalanceText =>
        Reconciliation.BalanceState switch
        {
            Enum_ReceivingBatchBalanceState.Balanced => ReconciliationBalancedText,
            Enum_ReceivingBatchBalanceState.WithinTolerance => ReconciliationWithinToleranceText,
            Enum_ReceivingBatchBalanceState.Over => ReconciliationOverText,
            Enum_ReceivingBatchBalanceState.Short => ReconciliationShortText,
            _ => ReconciliationNotCheckedText,
        };

    /// <summary>The selection total, formatted in the rows' own unit.</summary>
    public string ReconciliationSelectedTotalDisplay =>
        Reconciliation.SelectedTotal.ToString("N0", CultureInfo.CurrentCulture);

    /// <summary>The signed difference, or nothing when the batch was not checked.</summary>
    public string ReconciliationVarianceDisplay =>
        Reconciliation.Variance is { } variance
            ? variance.ToString("+0;-0;0", CultureInfo.CurrentCulture)
            : string.Empty;

    /// <summary>True when the difference is outside tolerance and still unacknowledged.</summary>
    public bool IsAcknowledgementRequired =>
        Reconciliation.RequiresAcknowledgement && !Reconciliation.IsAcknowledged;

    /// <summary>True when the outside-tolerance warning is shown.</summary>
    public bool IsReconciliationWarningVisible => Reconciliation.RequiresAcknowledgement;

    /// <summary>True when the single acknowledgement is offered.</summary>
    public bool IsReconciliationAcknowledgementVisible => IsReconciliationWarningVisible;

    /// <summary>
    /// The acknowledgement tick. Unticking it withdraws the acknowledgement, which puts the warning
    /// back in force.
    /// </summary>
    public bool IsReconciliationAcknowledged
    {
        get => Reconciliation.IsAcknowledged;
        set
        {
            if (value)
            {
                AcknowledgeReconciliation();
                return;
            }

            Reconciliation.IsAcknowledged = false;
            NotifyReconciliationChanged();
        }
    }

    /// <summary>
    /// Records the operator's single acknowledgement for the current comparison. Recomputing the
    /// comparison later discards it.
    /// </summary>
    [RelayCommand]
    private void AcknowledgeReconciliation()
    {
        if (!Reconciliation.RequiresAcknowledgement)
        {
            return;
        }

        Reconciliation.IsAcknowledged = true;
        NotifyReconciliationChanged();
    }

    /// <summary>
    /// Loads the configured tolerance and recomputes the comparison. Awaiting it leaves the
    /// comparison settled, which is what a caller that needs a definite answer does.
    /// </summary>
    public async Task LoadReconciliationToleranceAsync()
    {
        _reconciliationTolerance = await _receivingSettings.GetIntAsync(
            Settings.ReceivingSettingsKeys.BatchEdit.ReconciliationTolerance
        );
        RefreshReconciliation();
    }

    /// <summary>
    /// Recomputes the comparison from the full load collection and the configured tolerance, and
    /// discards any acknowledgement held for a comparison that no longer applies.
    /// </summary>
    /// <remarks>
    /// The acknowledgement survives a recompute that produces the same comparison, so a refresh that
    /// changes nothing does not quietly withdraw the operator's tick. Any change to the selection,
    /// the expected total or the tolerance produces a different comparison and drops it.
    /// </remarks>
    private void RefreshReconciliation()
    {
        var selectedTotal = Helper_ReceivingBatchSelection.Build(_allLoads).CombinedTotal;
        var selection = string.Join(
            ",",
            _allLoads.Where(load => load.IsSelected).Select(load => load.LoadNumber).Order()
        );
        var previous = Reconciliation;
        var next = Helper_ReceivingBatchReconciliation.Compute(
            selectedTotal,
            ReadExpectedTotal(),
            _reconciliationTolerance
        );

        if (
            previous.IsAcknowledged
            && string.Equals(_reconciliationSelection, selection, StringComparison.Ordinal)
            && previous.SelectedTotal == next.SelectedTotal
            && previous.ExpectedTotal == next.ExpectedTotal
            && previous.Variance == next.Variance
            && previous.RequiresAcknowledgement == next.RequiresAcknowledgement
        )
        {
            next.IsAcknowledged = true;
        }

        _reconciliationSelection = selection;
        Reconciliation = next;
    }

    /// <summary>
    /// Reads the typed expected total. Text that is not a number counts as "not entered": the
    /// operator's text is left exactly as they typed it so they can see and correct it.
    /// </summary>
    private decimal? ReadExpectedTotal() =>
        decimal.TryParse(
            ExpectedTotalText,
            NumberStyles.Number,
            CultureInfo.CurrentCulture,
            out var expectedTotal
        )
            ? expectedTotal
            : null;

    private void NotifyReconciliationChanged()
    {
        OnPropertyChanged(nameof(ReconciliationBalanceText));
        OnPropertyChanged(nameof(ReconciliationSelectedTotalDisplay));
        OnPropertyChanged(nameof(ReconciliationVarianceDisplay));
        OnPropertyChanged(nameof(IsAcknowledgementRequired));
        OnPropertyChanged(nameof(IsReconciliationAcknowledgementVisible));
        OnPropertyChanged(nameof(IsReconciliationAcknowledged));
        OnPropertyChanged(nameof(HasExpectedTotal));
    }

    partial void OnExpectedTotalTextChanged(string value) => RefreshReconciliation();

    partial void OnReconciliationChanged(Model_ReceivingBatchReconciliation value) =>
        NotifyReconciliationChanged();
}
