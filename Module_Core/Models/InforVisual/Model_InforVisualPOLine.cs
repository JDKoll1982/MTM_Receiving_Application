using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Defaults;

namespace MTM_Receiving_Application.Module_Core.Models.InforVisual;

/// <summary>
/// Flat DAO-layer representation of a single PO line row returned from an Infor Visual SQL query.
/// Used internally by DAOs and converted to <see cref="Model_InforVisualPO"/> at the service layer.
/// </summary>
public partial class Model_InforVisualPOLine : ObservableObject
{
    [ObservableProperty]
    public partial string PoNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int PoLine { get; set; }

    [ObservableProperty]
    public partial string PartNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PartDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial decimal OrderedQty { get; set; }

    [ObservableProperty]
    public partial decimal ReceivedQty { get; set; }

    [ObservableProperty]
    public partial decimal RemainingQty { get; set; }

    [ObservableProperty]
    public partial string UnitOfMeasure { get; set; } = InforVisualDefaults.DefaultUom;

    [ObservableProperty]
    public partial DateTime? DueDate { get; set; }

    [ObservableProperty]
    public partial DateTime? HeaderPromiseDate { get; set; }

    [ObservableProperty]
    public partial DateTime? HeaderDesiredReceiveDate { get; set; }

    [ObservableProperty]
    public partial string FreeOnBoard { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string VendorCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string VendorName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PoStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SiteId { get; set; } = InforVisualDefaults.DefaultSiteId;

    [ObservableProperty]
    public partial string DefaultLocationId { get; set; } = string.Empty;
}
