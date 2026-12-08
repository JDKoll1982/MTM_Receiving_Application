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
    private string _partNumber = string.Empty;

    /// <summary>Part Description</summary>
    [ObservableProperty]
    private string _description = string.Empty;

    /// <summary>Part Type (PURCHASED, MANUFACTURED, etc.)</summary>
    [ObservableProperty]
    private string _partType = string.Empty;

    /// <summary>Standard Unit Cost</summary>
    [ObservableProperty]
    private decimal _unitCost;

    /// <summary>Primary Unit of Measure</summary>
    [ObservableProperty]
    private string _primaryUom = InforVisualDefaults.DefaultUom;

    /// <summary>On-Hand Quantity at Warehouse 002</summary>
    [ObservableProperty]
    private decimal _onHandQty;

    /// <summary>Allocated Quantity (reserved for orders)</summary>
    [ObservableProperty]
    private decimal _allocatedQty;

    /// <summary>Available Quantity (OnHandQty - AllocatedQty)</summary>
    [ObservableProperty]
    private decimal _availableQty;

    /// <summary>Default Warehouse/Site</summary>
    [ObservableProperty]
    private string _defaultSite = InforVisualDefaults.DefaultSiteId;

    /// <summary>Default receiving location for the default site.</summary>
    [ObservableProperty]
    private string _defaultLocationId = string.Empty;

    /// <summary>Part Status (ACTIVE, OBSOLETE, etc.)</summary>
    [ObservableProperty]
    private string _partStatus = InforVisualDefaults.DefaultPartStatus;

    /// <summary>Product Line/Category</summary>
    [ObservableProperty]
    private string _productLine = string.Empty;

    /// <summary>
    /// The part's free-form <c>USER_8</c> value, which the receiving label prints as the scrap type.
    /// </summary>
    [ObservableProperty]
    private string _scrapType = string.Empty;
}
