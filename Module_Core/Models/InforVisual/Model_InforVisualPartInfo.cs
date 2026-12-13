using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Defaults;

namespace MTM_Receiving_Application.Module_Core.Models.InforVisual;

/// <summary>
/// Flat DAO-layer representation of a PART entity row returned from an Infor Visual SQL query.
/// Used internally by DAOs and converted to <see cref="Model_InforVisualPart"/> at the service layer.
/// </summary>
public partial class Model_InforVisualPartInfo : ObservableObject
{
    /// <summary>Part Number (unique identifier)</summary>
    [ObservableProperty]
    public partial string PartNumber { get; set; } = string.Empty;

    /// <summary>Part Description</summary>
    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    /// <summary>Part Type (PURCHASED, MANUFACTURED, etc.)</summary>
    [ObservableProperty]
    public partial string PartType { get; set; } = string.Empty;

    /// <summary>Standard Unit Cost</summary>
    [ObservableProperty]
    public partial decimal UnitCost { get; set; }

    /// <summary>Primary Unit of Measure</summary>
    [ObservableProperty]
    public partial string PrimaryUom { get; set; } = InforVisualDefaults.DefaultUom;

    /// <summary>On-Hand Quantity at Warehouse 002</summary>
    [ObservableProperty]
    public partial decimal OnHandQty { get; set; }

    /// <summary>Allocated Quantity (reserved for orders)</summary>
    [ObservableProperty]
    public partial decimal AllocatedQty { get; set; }

    /// <summary>Available Quantity (OnHandQty - AllocatedQty)</summary>
    [ObservableProperty]
    public partial decimal AvailableQty { get; set; }

    /// <summary>Default Warehouse/Site</summary>
    [ObservableProperty]
    public partial string DefaultSite { get; set; } = InforVisualDefaults.DefaultSiteId;

    /// <summary>Default receiving location for the default site.</summary>
    [ObservableProperty]
    public partial string DefaultLocationId { get; set; } = string.Empty;

    /// <summary>Part Status (ACTIVE, OBSOLETE, etc.)</summary>
    [ObservableProperty]
    public partial string PartStatus { get; set; } = InforVisualDefaults.DefaultPartStatus;

    /// <summary>Product Line/Category</summary>
    [ObservableProperty]
    public partial string ProductLine { get; set; } = string.Empty;

    /// <summary>
    /// The part's free-form <c>USER_8</c> value, which the receiving label prints as the scrap type.
    /// </summary>
    [ObservableProperty]
    public partial string ScrapType { get; set; } = string.Empty;
}
