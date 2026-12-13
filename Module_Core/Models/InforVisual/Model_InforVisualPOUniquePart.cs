using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Core.Models.InforVisual;

/// <summary>
/// Flat DAO-layer representation of one unique part on a purchase order,
/// including the PO header fields and the part's total on-hand quantity and
/// current location display. Returned from an Infor Visual SQL query and
/// converted to <see cref="Model_InforVisualPO"/> (unique
/// <see cref="Model_InforVisualPart"/> rows) at the service layer.
/// </summary>
public partial class Model_InforVisualPOUniquePart : ObservableObject
{
    [ObservableProperty]
    public partial string PoNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PoStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string VendorName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? HeaderPromiseDate { get; set; }

    [ObservableProperty]
    public partial DateTime? HeaderDesiredReceiveDate { get; set; }

    [ObservableProperty]
    public partial string FreeOnBoard { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PartNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PoLineNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PartDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial decimal OnHandQty { get; set; }

    /// <summary>
    /// Ordered minus received, summed across every line of the PO that carries this part. This is
    /// the quantity the clerk can still receive against the PO.
    /// </summary>
    [ObservableProperty]
    public partial decimal RemainingQty { get; set; }

    [ObservableProperty]
    public partial string Location { get; set; } = string.Empty;

    /// <summary>
    /// When this part was last actually received, taken as the latest receipt across the PO lines
    /// that carry it. Null when no line on the PO has been received yet.
    /// </summary>
    [ObservableProperty]
    public partial DateTime? LastReceivedDate { get; set; }
}
