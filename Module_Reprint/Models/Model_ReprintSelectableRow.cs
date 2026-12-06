using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Models.Reprint;

namespace MTM_Receiving_Application.Module_Reprint.Models;

/// <summary>
/// Observable grid row for the Reprint page. Wraps a history row and exposes the checkbox state.
/// Rows that are already queued for reprint cannot be selected and render with a red background.
/// </summary>
public partial class Model_ReprintSelectableRow : ObservableObject
{
    private static readonly SolidColorBrush s_alreadyQueuedBackground = new(Microsoft.UI.Colors.LightCoral);

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _showDateColumn = true;

    [ObservableProperty]
    private bool _showPartColumn = true;

    [ObservableProperty]
    private bool _showQtyColumn = true;

    [ObservableProperty]
    private bool _showReferenceColumn = true;

    /// <summary>
    /// Location is visible by default, because "which skid was in V-F0-07" is the question asked
    /// after the fact.
    /// </summary>
    [ObservableProperty]
    private bool _showLocationColumn = true;

    /// <summary>Heat/Lot is hidden by default and available from the column chooser.</summary>
    [ObservableProperty]
    private bool _showHeatLotColumn;

    /// <summary>
    /// Who queued an already-queued row and when, in the operator's words, or empty when the row is
    /// not queued. Composed by the view model so the text comes from settings.
    /// </summary>
    [ObservableProperty]
    private string _queuedDetailText = string.Empty;

    /// <summary>
    /// True when this row's queue record belongs to the batch driving the page, which is what
    /// distinguishes it from a row queued by an earlier run (FR-052).
    /// </summary>
    [ObservableProperty]
    private bool _isQueuedByCurrentBatch;

    public Model_ReprintSelectableRow(Model_ReprintHistoryRow row)
    {
        Row = row ?? throw new ArgumentNullException(nameof(row));
    }

    public Model_ReprintHistoryRow Row { get; }

    public string HistoryId => Row.HistoryId;

    /// <summary>The load the history row came from, used to recognise the saved batch.</summary>
    public string LoadId => Row.LoadId;

    public DateTime RecordDate => Row.RecordDate;

    public string Part => Row.Part;

    public decimal Quantity => Row.Quantity;

    public string Reference => Row.Reference;

    public string Location => Row.Location;

    public string HeatLot => Row.HeatLot;

    public string QueuedBy => Row.QueuedBy;

    public DateTime? QueuedAt => Row.QueuedAt;

    public bool AlreadyQueued => Row.AlreadyQueued;

    /// <summary>
    /// Already-queued rows render red and get no checkbox.
    /// </summary>
    public bool CanSelect => !Row.AlreadyQueued;

    public Brush? RowBackground => AlreadyQueued ? s_alreadyQueuedBackground : null;
}
