namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// Per-part average weight/quantity of one completed load/skid, read from receiving history and
/// the active label queue.
/// </summary>
public sealed class Model_ReceivingPackageAverage
{
    public string PartID { get; set; } = string.Empty;

    public int LoadCount { get; set; }

    public decimal TotalWeightQuantity { get; set; }

    public string PackageTypeName { get; set; } = string.Empty;

    public decimal AverageWeightQuantity =>
        LoadCount > 0 ? TotalWeightQuantity / LoadCount : 0m;
}
