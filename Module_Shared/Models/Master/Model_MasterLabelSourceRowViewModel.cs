using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Shared.Models.Master;

/// <summary>
/// One tickable source row in the master label dialog. Holds the row it wraps and the two
/// states the dialog toggles: whether it is ticked, and whether a pending label already owns it.
/// </summary>
public partial class Model_MasterLabelSourceRowViewModel : ObservableObject
{
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSelect))]
    public partial bool IsAssigned { get; set; }

    public Model_MasterLabelSourceRowViewModel(Model_MasterLabelSourceRow sourceRow)
    {
        SourceRow = sourceRow;
    }

    public Model_MasterLabelSourceRow SourceRow { get; }

    /// <summary>True while no pending label owns this row, so the tick box stays enabled.</summary>
    public bool CanSelect => !IsAssigned;

    /// <summary>The row's heading: the load number, with the part it carries.</summary>
    public string TitleDisplay => $"Load {SourceRow.LoadNumber} ({SourceRow.PartId})";

    /// <summary>
    /// The line under the heading: quantity, then lot and location when the module carries them.
    /// </summary>
    public string Description
    {
        get
        {
            var parts = new List<string>
            {
                $"{Helper_MasterLabelPayload.FormatQuantityForDisplay(SourceRow.WeightQuantity)} pcs",
            };

            if (!string.IsNullOrWhiteSpace(SourceRow.HeatLotNumber))
            {
                parts.Add($"Lot {SourceRow.HeatLotNumber.Trim()}");
            }

            if (!string.IsNullOrWhiteSpace(SourceRow.InitialLocation))
            {
                parts.Add($"Loc {SourceRow.InitialLocation.Trim()}");
            }

            return string.Join(" • ", parts);
        }
    }
}
