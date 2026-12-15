using System;

namespace MTM_Receiving_Application.Module_Core.Models.Master;

/// <summary>
/// In-memory projection of a module's current label queue, passed into the master label
/// dialog. Never persisted by the master-label code.
/// </summary>
public class Model_MasterLabelSourceRow
{
    public string Module { get; set; } = string.Empty;
    public string SourceRowId { get; set; } = string.Empty;
    public string LoadNumber { get; set; } = string.Empty;
    public decimal WeightQuantity { get; set; }
    public string PackageTypeName { get; set; } = string.Empty;
    public int PackagesPerLoad { get; set; }
    public decimal WeightPerPackage { get; set; }
    public string UnitOfMeasure { get; set; } = string.Empty;
    public string HeatLotNumber { get; set; } = string.Empty;
    public string InitialLocation { get; set; } = string.Empty;
    public string PoNumber { get; set; } = string.Empty;
    public string PartId { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public int OperatorEmployeeNumber { get; set; }
}
