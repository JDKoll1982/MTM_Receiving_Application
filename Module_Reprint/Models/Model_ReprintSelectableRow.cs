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
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial bool ShowDateColumn { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowPartColumn { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowQtyColumn { get; set; } = true;

    [ObservableProperty]
    public partial bool ShowReferenceColumn { get; set; } = true;

    /// <summary>
    /// Location is visible by default, because "which skid was in V-F0-07" is the question asked
    /// after the fact.
    /// </summary>
    [ObservableProperty]
    public partial bool ShowLocationColumn { get; set; } = true;

    /// <summary>Heat/Lot is hidden by default and available from the column chooser.</summary>
    [ObservableProperty]
    public partial bool ShowHeatLotColumn { get; set; }

    /// <summary>
    /// Who queued an already-queued row and when, in the operator's words, or empty when the row is
    /// not queued. Composed by the view model so the text comes from settings.
    /// </summary>
    [ObservableProperty]
    public partial string QueuedDetailText { get; set; } = string.Empty;

    /// <summary>
    /// True when this row's queue record belongs to the batch driving the page, which is what
    /// distinguishes it from a row queued by an earlier run (FR-052).
    /// </summary>
    [ObservableProperty]
    public partial bool IsQueuedByCurrentBatch { get; set; }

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
