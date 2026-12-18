using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Volvo.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Helpers;

/// <summary>
/// Maps each label family's queue rows to the shared dialog row shapes, keeping the mapping rules
/// identical to the workflows that own them.
/// </summary>
public static class Helper_PrintLabelsLabelRows
{
    /// <summary>
    /// Whether one saved receiving row needs a lot code card: it carries a heat/lot and a shape code,
    /// and its part is still on the enabled lot-marking list (or that list could not be read).
    /// </summary>
    /// <param name="load">The saved receiving row.</param>
    /// <param name="enabledLotMarkingParts">Enabled part numbers, or null when unreadable.</param>
    /// <returns>True when the row needs a card.</returns>
    public static bool NeedsLotCodeCard(
        Model_ReceivingLoad load,
        IReadOnlySet<string>? enabledLotMarkingParts
    )
    {
        ArgumentNullException.ThrowIfNull(load);

        return !string.IsNullOrWhiteSpace(load.HeatLotNumber)
            && !string.IsNullOrWhiteSpace(load.HeatShapeCode)
            && (
                enabledLotMarkingParts is null
                || enabledLotMarkingParts.Contains(load.PartID?.Trim() ?? string.Empty)
            );
    }

    /// <summary>Whether any saved receiving row needs a lot code card.</summary>
    /// <param name="loads">The saved receiving rows.</param>
    /// <param name="enabledLotMarkingParts">Enabled part numbers, or null when unreadable.</param>
    /// <returns>True when at least one row needs a card.</returns>
    public static bool HasLotCodeCardRows(
        IReadOnlyList<Model_ReceivingLoad>? loads,
        IReadOnlySet<string>? enabledLotMarkingParts
    ) =>
        loads is not null && loads.Any(load => NeedsLotCodeCard(load, enabledLotMarkingParts));

    /// <summary>Builds the shared master label rows for the operator's receiving rows.</summary>
    /// <param name="loads">The saved receiving rows.</param>
    /// <param name="operatorEmployeeNumber">The signed-in operator's employee number.</param>
    /// <returns>The master label source rows.</returns>
    public static IReadOnlyList<Model_MasterLabelSourceRow> BuildReceivingMasterRows(
        IReadOnlyList<Model_ReceivingLoad> loads,
        int operatorEmployeeNumber
    ) =>
        loads.Where(load => load.EmployeeNumber == operatorEmployeeNumber)
            .Select(load => new Model_MasterLabelSourceRow
            {
                Module = "Receiving",
                SourceRowId = load.LoadID.ToString(),
                LoadNumber = load.LoadNumber.ToString(),
                WeightQuantity = load.WeightQuantity,
                PackageTypeName = load.PackageTypeDisplayName,
                PackagesPerLoad = load.PackagesPerLoad,
                WeightPerPackage = load.WeightPerPackage,
                UnitOfMeasure = load.UnitOfMeasure,
                HeatLotNumber = load.HeatLotNumber,
                InitialLocation = load.InitialLocation,
                PoNumber = load.PoNumber ?? string.Empty,
                PartId = load.PartID,
                Location = load.InitialLocation,
                WorkDate = DateOnly.FromDateTime(load.ReceivedDate),
                OperatorEmployeeNumber = load.EmployeeNumber,
            })
            .ToList();

    /// <summary>Builds the saved label rows the shared saved-labels window displays for Receiving.</summary>
    /// <param name="loads">The saved receiving rows.</param>
    /// <param name="enabledLotMarkingParts">Enabled part numbers, or null when unreadable.</param>
    /// <returns>The saved label rows.</returns>
    public static IReadOnlyList<Model_PrintSavedLabelRow> BuildReceivingSavedRows(
        IReadOnlyList<Model_ReceivingLoad> loads,
        IReadOnlySet<string>? enabledLotMarkingParts
    ) =>
        loads.Select(load => new Model_PrintSavedLabelRow
            {
                SourceRowId = load.LoadID.ToString(),
                LabelNumber = load.LoadNumber.ToString(),
                PartId = load.PartID,
                VendorName = load.PoVendor ?? string.Empty,
                Quantity = load.WeightQuantity,
                Location = load.InitialLocation,
                PoNumber = load.PoNumber ?? string.Empty,
                HeatLotNumber = load.HeatLotNumber ?? string.Empty,
                PackageTypeName = load.PackageTypeName ?? string.Empty,
                PackagesPerLoad = load.PackagesPerLoad,
                WeightPerPackage = load.WeightPerPackage,
                UnitOfMeasure = load.UnitOfMeasure ?? string.Empty,
                WorkDate = DateOnly.FromDateTime(load.ReceivedDate),
                GroupKey = load.BatchKey,
                GroupTimestamp = load.CreatedAt ?? load.ReceivedDate,
                OperatorEmployeeNumber = load.EmployeeNumber,
                RequiresLotCode = NeedsLotCodeCard(load, enabledLotMarkingParts),
            })
            .ToList();

    /// <summary>Builds the shared master label rows for the operator's non-inventoried rows.</summary>
    /// <param name="loads">The dunnage queue rows.</param>
    /// <param name="operatorEmployeeNumber">The signed-in operator's employee number.</param>
    /// <returns>The master label source rows.</returns>
    public static IReadOnlyList<Model_MasterLabelSourceRow> BuildDunnageMasterRows(
        IReadOnlyList<Model_DunnageLoad> loads,
        int operatorEmployeeNumber
    ) =>
        loads.Where(load => (load.EmployeeNumber ?? 0) == operatorEmployeeNumber)
            .Select(load => new Model_MasterLabelSourceRow
            {
                Module = "Dunnage",
                SourceRowId = load.LoadUuid.ToString(),
                LoadNumber = load.LabelNumber ?? string.Empty,
                WeightQuantity = load.Quantity,
                HeatLotNumber = string.Empty,
                InitialLocation = load.Location ?? string.Empty,
                PoNumber = load.PoNumber,
                PartId = load.PartId,
                Location = load.Location ?? string.Empty,
                WorkDate = DateOnly.FromDateTime(load.ReceivedDate),
                OperatorEmployeeNumber = load.EmployeeNumber ?? 0,
            })
            .ToList();

    /// <summary>Builds the saved label rows the shared saved-labels window displays for Dunnage.</summary>
    /// <param name="loads">The dunnage queue rows.</param>
    /// <param name="vendorNames">Vendor names keyed by PO number, or null.</param>
    /// <returns>The saved label rows.</returns>
    public static IReadOnlyList<Model_PrintSavedLabelRow> BuildDunnageSavedRows(
        IReadOnlyList<Model_DunnageLoad> loads,
        IReadOnlyDictionary<string, string>? vendorNames = null
    ) =>
        loads.Select(load =>
            {
                var savedAt = load.CreatedDate == default ? load.ReceivedDate : load.CreatedDate;
                var poNumber = load.PoNumber?.Trim() ?? string.Empty;

                return new Model_PrintSavedLabelRow
                {
                    SourceRowId = load.LoadUuid.ToString(),
                    LabelNumber = load.LabelNumber ?? string.Empty,
                    PartId = load.PartId ?? string.Empty,
                    VendorName = vendorNames is null
                        ? string.Empty
                        : vendorNames.GetValueOrDefault(poNumber, string.Empty),
                    Quantity = load.Quantity,
                    Location = load.Location ?? string.Empty,
                    PoNumber = load.PoNumber ?? string.Empty,
                    WorkDate = DateOnly.FromDateTime(load.ReceivedDate),
                    GroupKey = $"{load.PartId}|{savedAt.Ticks / TimeSpan.TicksPerSecond}",
                    GroupTimestamp = savedAt,
                    OperatorEmployeeNumber = load.EmployeeNumber ?? 0,
                };
            })
            .ToList();

    /// <summary>Builds the shared master label rows for the operator's Volvo label rows.</summary>
    /// <param name="rows">The generated Volvo label rows.</param>
    /// <param name="operatorEmployeeNumber">The signed-in operator's employee number.</param>
    /// <param name="poNumberByShipment">The PO number lookup keyed by shipment id.</param>
    /// <returns>The master label source rows.</returns>
    public static IReadOnlyList<Model_MasterLabelSourceRow> BuildVolvoMasterRows(
        IReadOnlyList<Model_VolvoGeneratedLabelData> rows,
        int operatorEmployeeNumber,
        IReadOnlyDictionary<int, string> poNumberByShipment
    ) =>
        rows.Where(row => row.EmployeeNumber == operatorEmployeeNumber)
            .Select(row => new Model_MasterLabelSourceRow
            {
                Module = "Volvo",
                SourceRowId = row.Id.ToString(),
                LoadNumber = string.Empty,
                WeightQuantity = row.Quantity,
                HeatLotNumber = string.Empty,
                InitialLocation = string.Empty,
                PoNumber = poNumberByShipment.TryGetValue(row.ShipmentId, out var poNumber)
                    ? poNumber
                    : string.Empty,
                PartId = row.PartNumber,
                Location = string.Empty,
                WorkDate = DateOnly.FromDateTime(row.ShipmentDate),
                OperatorEmployeeNumber = operatorEmployeeNumber,
            })
            .ToList();
}
