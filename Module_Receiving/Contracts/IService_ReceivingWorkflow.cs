using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Contracts;
/// <summary>
/// Service for orchestrating the receiving workflow state machine.
/// Manages step transitions, validation gates, and session state.
/// </summary>
public interface IService_ReceivingWorkflow
{
    /// <summary>
    /// Event raised when a status message should be shown.
    /// </summary>
    public event EventHandler<string> StatusMessageRaised;

    /// <summary>
    /// Raises a status message.
    /// </summary>
    /// <param name="message"></param>
    public void RaiseStatusMessage(string message);

    /// <summary>
    /// Event raised when the workflow step changes.
    /// </summary>
    public event EventHandler StepChanged;

    /// <summary>
    /// Gets the current workflow step.
    /// </summary>
    public Enum_ReceivingWorkflowStep CurrentStep { get; }

    /// <summary>
    /// Gets the current session.
    /// </summary>
    public Model_ReceivingSession CurrentSession { get; }

    /// <summary>
    /// True while a receipt save is running. A second save started while this is true is refused, and
    /// the guard is released on every outcome including exceptions, validation failures and cancels.
    /// </summary>
    public bool IsSaving { get; }

    /// <summary>
    /// Gets or sets the current PO number being processed.
    /// </summary>
    public string? CurrentPONumber { get; set; }

    /// <summary>
    /// True once the PO loaded on the PO step has produced its part list. The part page shows
    /// that list, so the walk must not move there until the list exists.
    /// </summary>
    public bool IsPoPartListLoaded { get; set; }

    /// <summary>
    /// Gets or sets the current part being processed.
    /// </summary>
    public Model_InforVisualPart? CurrentPart { get; set; }

    /// <summary>
    /// Gets or sets whether the current item is a non-PO item.
    /// </summary>
    public bool IsNonPOItem { get; set; }

    /// <summary>
    /// Gets or sets the number of loads to create for the current part.
    /// </summary>
    public int NumberOfLoads { get; set; }

    /// <summary>
    /// Gets or sets the location entered for the current guided receiving batch.
    /// Applied to each generated load for the current part.
    /// </summary>
    public string CurrentLocation { get; set; }

    /// <summary>
    /// Gets or sets the current PO vendor name from Infor Visual.
    /// </summary>
    public string? CurrentPOVendor { get; set; }

    /// <summary>
    /// Gets or sets the current PO status code from Infor Visual.
    /// </summary>
    public string? CurrentPOStatus { get; set; }

    /// <summary>
    /// Gets or sets the current PO due date from Infor Visual.
    /// </summary>
    public DateTime? CurrentPODueDate { get; set; }

    /// <summary>
    /// Gets or sets which data source Edit Mode should load when entered.
    /// </summary>
    public Enum_DataSourceType RequestedEditDataSource { get; set; }

    /// <summary>
    /// True while the receipt being entered came from Manual Entry rather than the guided walk.
    /// Review uses it to send the clerk back to the grid they typed into, not to a guided step
    /// they never saw.
    /// </summary>
    public bool IsManualEntryFlow { get; }

    /// <summary>
    /// True while the walk was opened from the By Receiver mode, so its first screen is the
    /// receiver list and Back from Load Entry returns there.
    /// </summary>
    public bool IsByReceiverFlow { get; }

    /// <summary>
    /// The receiver row the walk was started from, or null when it was not started from a row.
    /// </summary>
    public Model_InforVisualReceiverRow? SelectedReceiver { get; set; }

    /// <summary>
    /// Identifies the chosen row for the list highlight as receiver|part|line.
    /// </summary>
    public string? SelectedReceiverKey { get; }

    /// <summary>
    /// The chosen row's remaining quantity on its PO line, shown read-only on Load Entry.
    /// </summary>
    public decimal CurrentReceiverRemainingQty { get; }

    /// <summary>
    /// Starts a new receiving workflow session.
    /// Always starts fresh and discards any stale persisted draft session.
    /// </summary>
    /// <returns>False, because persisted receiving drafts are not restored on startup</returns>
    public Task<bool> StartWorkflowAsync();

    /// <summary>
    /// Advances to the next step if validation passes.
    /// </summary>
    /// <returns>Result indicating success and any validation errors</returns>
    public Task<Model_ReceivingWorkflowStepResult> AdvanceToNextStepAsync();

    /// <summary>
    /// Moves from the PO step straight to the load step, skipping the part page.
    /// Used when the PO carries a single part number, so there is nothing to choose.
    /// </summary>
    /// <returns>Result indicating success and any validation errors</returns>
    public Model_ReceivingWorkflowStepResult SkipPartSelection();

    /// <summary>
    /// Goes back to the previous step.
    /// </summary>
    /// <returns>Result indicating success</returns>
    public Model_ReceivingWorkflowStepResult GoToPreviousStep();

    /// <summary>
    /// Goes to a specific step (used for "Add Another Part/PO").
    /// </summary>
    /// <param name="step">Target step</param>
    /// <returns>Result indicating success</returns>
    public Model_ReceivingWorkflowStepResult GoToStep(Enum_ReceivingWorkflowStep step);

    /// <summary>
    /// Saves all loads in session and returns a reconcile-ready result: the receipt outcome carried on
    /// <see cref="Model_SaveResult.ReceiptSaveResult"/> reports the inserted, replayed, conflicted and
    /// unmarked load identifiers separately, and <see cref="Model_ReceivingReceiptSaveResult.IsUncertain"/>
    /// when the outcome could not be confirmed. An uncertain outcome must be reconciled with
    /// <see cref="ReconcileReceiptsAsync"/> before the retry submits the same rows again.
    /// A failure, cancellation or exception keeps the draft intact, never advances the step, carries a
    /// safe failure description on the receipt result and releases the save guard before returning.
    /// </summary>
    /// <param name="messageProgress">Progress reporter for status messages</param>
    /// <param name="percentProgress">Progress reporter for percentage completion</param>
    /// <returns>Result with save operation details and the receipt outcome</returns>
    public Task<Model_SaveResult> SaveSessionAsync(
        IProgress<string>? messageProgress = null,
        IProgress<int>? percentProgress = null
    );

    /// <summary>
    /// Clears all UI inputs in registered ViewModels.
    /// </summary>
    public void ClearUIInputs();

    /// <summary>
    /// Saves all loads in session to the current label-data store only.
    /// </summary>
    /// <returns>Result whose receipt outcome reports the confirmed, replayed and conflicted loads</returns>
    public Task<Model_SaveResult> SaveToLabelDataOnlyAsync();

    /// <summary>
    /// Saves all loads in session to database only.
    /// </summary>
    /// <returns>Result whose receipt outcome reports the confirmed, replayed and conflicted loads</returns>
    public Task<Model_SaveResult> SaveToDatabaseOnlyAsync();

    /// <summary>
    /// Reconciles the loads an uncertain save submitted with the receipts already stored for them, so a
    /// retry never submits a row that was already stored. A stored row with identical values is reported
    /// as a replay, a stored row with different values as a conflict naming the load identifier, and a row
    /// missing from every list was never stored and is the only set the retry may submit again.
    /// </summary>
    /// <param name="submittedLoads">The loads the save whose outcome was uncertain submitted</param>
    /// <returns>The reconciled receipt outcome, marked uncertain when the stored receipts could not be read</returns>
    public Task<Model_ReceivingReceiptSaveResult> ReconcileReceiptsAsync(
        IReadOnlyList<Model_ReceivingLoad> submittedLoads
    );

    /// <summary>
    /// Resets the workflow to initial state.
    /// </summary>
    public Task ResetWorkflowAsync();

    ///  <summary>
    /// Resets the label-data store.
    /// </summary>
    /// <param name="clearAllRows"></param>
    public Task<Model_LabelDataClearResult> ResetLabelDataAsync(bool clearAllRows = false);

    /// <summary>
    /// Checks whether the active receiving label-data queue contains any rows.
    /// </summary>
    public Task<bool> HasActiveLabelDataAsync();

    /// <summary>
    /// Persists current session state to JSON.
    /// </summary>
    public Task PersistSessionAsync();
}
