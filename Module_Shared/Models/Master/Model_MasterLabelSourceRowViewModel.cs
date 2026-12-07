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
    private bool _isSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSelect))]
    private bool _isAssigned;

    public Model_MasterLabelSourceRowViewModel(Model_MasterLabelSourceRow sourceRow)
    {
        SourceRow = sourceRow;
    }

    public Model_MasterLabelSourceRow SourceRow { get; }

    /// <summary>True while no pending label owns this row, so the tick box stays enabled.</summary>
    public bool CanSelect => !IsAssigned;

    /// <summary>Names load number, part id, quantity and lot, as the selection contract pins.</summary>
    public string Description =>
        $"Load {SourceRow.LoadNumber} ({SourceRow.PartId}), "
        + $"{Helper_MasterLabelPayload.FormatQuantity(SourceRow.WeightQuantity)} pieces, "
        + $"lot {SourceRow.HeatLotNumber}";
}
