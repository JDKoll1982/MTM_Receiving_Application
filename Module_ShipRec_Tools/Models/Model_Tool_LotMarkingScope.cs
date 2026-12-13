using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Models;

/// <summary>
/// One entry on the list of part numbers that receive heat/lot markings,
/// as stored in the lot_marking_part_scope table. Removing a part deactivates
/// it rather than deleting the row, so markings already recorded keep their meaning.
/// </summary>
public partial class Model_Tool_LotMarkingScope : ObservableObject
{
    [ObservableProperty]
    public partial int Id { get; set; }

    [ObservableProperty]
    public partial string PartId { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsEnabled { get; set; }

    [ObservableProperty]
    public partial string AddedBy { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? AddedAt { get; set; }
}
