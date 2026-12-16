namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// The average weight/quantity of one load/skid for a part and the estimated number of loads still
/// expected on the purchase order.
/// </summary>
public sealed class Model_ReceivingPackageEstimate
{
    public string PartID { get; init; } = string.Empty;

    public int HistoryLoadCount { get; init; }

    public int TransactionLoadCount { get; init; }

    public int SampleCount => HistoryLoadCount + TransactionLoadCount;

    public decimal TotalWeightQuantity { get; init; }

    public decimal AverageQuantityPerPackage =>
        SampleCount > 0 ? TotalWeightQuantity / SampleCount : 0m;

    public decimal RemainingQuantity { get; init; }

    public int EstimatedPackagesRemaining { get; init; }

    public string PackageTypeName { get; init; } = string.Empty;

    public string UnitOfMeasure { get; init; } = "EA";

    public bool HasAverage => SampleCount > 0 && AverageQuantityPerPackage > 0m;
}
