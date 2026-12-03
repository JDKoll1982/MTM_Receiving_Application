using System;
using System.Globalization;

namespace MTM_Receiving_Application.Module_Core.Models.Reporting;

public class Model_ReportRow
{
    public string Id { get; set; } = string.Empty;

    public string? PONumber { get; set; }

    public string? POLineNumber { get; set; }

    public string? PartNumber { get; set; }

    public string? PartDescription { get; set; }

    /// <summary>
    /// Absolute path to the part photo used by the report PDF image cards, when the item has one.
    /// Only the Dunnage report attaches this value; other modules leave it null.
    /// </summary>
    public string? ImagePath { get; set; }

    public decimal? Quantity { get; set; }

    public decimal? WeightLbs { get; set; }

    public string? HeatLotNumber { get; set; }

    public DateTime CreatedDate { get; set; }

    public DateTime? TransactionDate { get; set; }

    public DateTime? CreatedAt { get; set; }

    public string SourceModule { get; set; } = string.Empty;

    public string? EmployeeNumber { get; set; }

    public string? CreatedByUsername { get; set; }

    public string? UserId { get; set; }

    public string? DunnageType { get; set; }

    public string? SpecsCombined { get; set; }

    public int? ShipmentNumber { get; set; }

    public string? ReceiverNumber { get; set; }

    public string? Status { get; set; }

    public int? PartCount { get; set; }

    public string? Location { get; set; }

    public string? VendorName { get; set; }

    public string? Notes { get; set; }

    public int? LoadNumber { get; set; }

    public int? LabelNumber { get; set; }

    public int? PackagesPerLoad { get; set; }

    public string? PackageTypeName { get; set; }

    public decimal? WeightPerPackage { get; set; }

    public string? PoStatus { get; set; }

    public DateTime? PoDueDate { get; set; }

    public decimal? QtyOrdered { get; set; }

    public string? UnitOfMeasure { get; set; }

    public int? RemainingQuantity { get; set; }

    public bool IsNonPOItem { get; set; }

    public bool IsQualityHoldRequired { get; set; }

    public bool IsQualityHoldAcknowledged { get; set; }

    public string? QualityHoldRestrictionType { get; set; }

    public int? PartSkidTotal { get; set; }

    public int? CoilsOnSkid { get; set; }

    public int? QuantityPerSkid { get; set; }

    public int? ReceivedSkidCount { get; set; }

    public string GetColumnValue(string columnKey)
    {
        return columnKey switch
        {
            nameof(Id) => Id,
            nameof(SourceModule) => SourceModule,
            nameof(PONumber) => PONumber?.Trim() ?? string.Empty,
            nameof(POLineNumber) => POLineNumber?.Trim() ?? string.Empty,
            nameof(PartNumber) => PartNumber?.Trim() ?? string.Empty,
            nameof(PartDescription) => PartDescription?.Trim() ?? string.Empty,
            nameof(Quantity) => Quantity?.ToString("0.##", CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(WeightLbs) => WeightLbs?.ToString("0.##", CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(HeatLotNumber) => HeatLotNumber?.Trim() ?? string.Empty,
            nameof(CreatedDate) => DisplayCreatedDate,
            nameof(TransactionDate) => DisplayTransactionDate,
            nameof(CreatedAt) => DisplayCreatedAt,
            nameof(EmployeeNumber) => EmployeeNumber?.Trim() ?? string.Empty,
            nameof(CreatedByUsername) => CreatedByUsername?.Trim() ?? string.Empty,
            nameof(UserId) => UserId?.Trim() ?? string.Empty,
            nameof(DunnageType) => DunnageType?.Trim() ?? string.Empty,
            nameof(SpecsCombined) => SpecsCombined?.Trim() ?? string.Empty,
            nameof(ShipmentNumber) => ShipmentNumber?.ToString(CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(ReceiverNumber) => ReceiverNumber?.Trim() ?? string.Empty,
            nameof(Status) => Status?.Trim() ?? string.Empty,
            nameof(PartCount) => PartCount?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            nameof(Location) => DisplayLocation,
            nameof(VendorName) => VendorName?.Trim() ?? string.Empty,
            nameof(Notes) => DisplayNotes,
            nameof(LoadNumber) => LoadNumber?.ToString(CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(LabelNumber) => LabelNumber?.ToString(CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(PackagesPerLoad) => PackagesPerLoad?.ToString(CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(PackageTypeName) => PackageTypeName?.Trim() ?? string.Empty,
            nameof(WeightPerPackage) => WeightPerPackage?.ToString(
                "0.##",
                CultureInfo.InvariantCulture
            ) ?? string.Empty,
            nameof(PoStatus) => PoStatus?.Trim() ?? string.Empty,
            nameof(PoDueDate) => DisplayPoDueDate,
            nameof(QtyOrdered) => QtyOrdered?.ToString("0.##", CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(UnitOfMeasure) => UnitOfMeasure?.Trim() ?? string.Empty,
            nameof(RemainingQuantity) => RemainingQuantity?.ToString(CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(IsNonPOItem) => IsNonPOItem ? "Yes" : "No",
            nameof(IsQualityHoldRequired) => IsQualityHoldRequired ? "Yes" : "No",
            nameof(IsQualityHoldAcknowledged) => IsQualityHoldAcknowledged ? "Yes" : "No",
            nameof(QualityHoldRestrictionType) => QualityHoldRestrictionType?.Trim()
                ?? string.Empty,
            nameof(PartSkidTotal) => PartSkidTotal?.ToString(CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(CoilsOnSkid) => CoilsOnSkid?.ToString(CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(QuantityPerSkid) => QuantityPerSkid?.ToString(CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(ReceivedSkidCount) => ReceivedSkidCount?.ToString(CultureInfo.InvariantCulture)
                ?? string.Empty,
            nameof(DisplayPo) => DisplayPo,
            nameof(DisplayPartOrDunnage) => DisplayPartOrDunnage,
            nameof(DisplayQuantity) => DisplayQuantity,
            nameof(DisplayTransactionDate) => DisplayTransactionDate,
            nameof(DisplayCreatedAt) => DisplayCreatedAt,
            nameof(DisplayPoDueDate) => DisplayPoDueDate,
            nameof(DisplayLocation) => DisplayLocation,
            nameof(DisplayNotes) => DisplayNotes,
            nameof(DisplayLoadsOrSkids) => DisplayLoadsOrSkids,
            nameof(DisplayUnitsPerSkid) => DisplayUnitsPerSkid,
            _ => string.Empty,
        };
    }

    public string DisplayPo
    {
        get
        {
            if (SourceModule.Equals("Receiving", StringComparison.OrdinalIgnoreCase))
            {
                if (IsNonPOItem)
                {
                    return "Non-PO";
                }

                var po = PONumber?.Trim() ?? string.Empty;
                var poLine = POLineNumber?.Trim() ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(po) && !string.IsNullOrWhiteSpace(poLine))
                {
                    return $"{po} / Line {poLine}";
                }

                if (!string.IsNullOrWhiteSpace(poLine))
                {
                    return $"Line {poLine}";
                }

                return po;
            }

            return PONumber?.Trim() ?? string.Empty;
        }
    }

    public string DisplayPartOrDunnage
    {
        get
        {
            if (SourceModule.Equals("Dunnage", StringComparison.OrdinalIgnoreCase))
            {
                if (
                    !string.IsNullOrWhiteSpace(PartNumber)
                    && !string.IsNullOrWhiteSpace(DunnageType)
                )
                {
                    return $"{PartNumber} / {DunnageType}";
                }

                return PartNumber?.Trim() ?? DunnageType?.Trim() ?? string.Empty;
            }

            return PartNumber?.Trim() ?? DunnageType?.Trim() ?? string.Empty;
        }
    }

    public string DisplayQuantity =>
        Quantity?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;

    public string DisplayCreatedDate =>
        CreatedDate == default
            ? string.Empty
            : CreatedDate.ToString("M/d/yyyy", CultureInfo.InvariantCulture);

    public string DisplayTransactionDate =>
        TransactionDate.HasValue
            ? TransactionDate.Value.ToString("M/d/yyyy", CultureInfo.InvariantCulture)
            : string.Empty;

    public string DisplayCreatedAt
    {
        get
        {
            var timestamp = CreatedAt ?? (CreatedDate == default ? null : CreatedDate);
            return timestamp.HasValue
                ? timestamp.Value.ToString("M/d/yyyy h:mm tt", CultureInfo.InvariantCulture)
                : string.Empty;
        }
    }

    public string DisplayPoDueDate =>
        PoDueDate.HasValue
            ? PoDueDate.Value.ToString("M/d/yyyy", CultureInfo.InvariantCulture)
            : string.Empty;

    public string DisplayLocation => Location?.Trim() ?? string.Empty;

    public string DisplayNotes => Notes?.Trim() ?? string.Empty;

    public string DisplayLoadsOrSkids
    {
        get
        {
            if (SourceModule.Equals("Volvo", StringComparison.OrdinalIgnoreCase))
            {
                return ReceivedSkidCount?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            }

            if (SourceModule.Equals("Receiving", StringComparison.OrdinalIgnoreCase))
            {
                if (CoilsOnSkid is > 0)
                {
                    return CoilsOnSkid.Value.ToString(CultureInfo.InvariantCulture);
                }

                if (PackagesPerLoad is > 0)
                {
                    return PackagesPerLoad.Value.ToString(CultureInfo.InvariantCulture);
                }

                return string.Empty;
            }

            return string.Empty;
        }
    }

    public string DisplayUnitsPerSkid
    {
        get
        {
            if (SourceModule.Equals("Receiving", StringComparison.OrdinalIgnoreCase))
            {
                if (CoilsOnSkid is > 0)
                {
                    return $"{CoilsOnSkid.Value.ToString(CultureInfo.InvariantCulture)} coils/skid";
                }

                if (PackagesPerLoad is > 0 && !string.IsNullOrWhiteSpace(PackageTypeName))
                {
                    return $"{PackagesPerLoad.Value.ToString(CultureInfo.InvariantCulture)} {PackageTypeName.Trim()}/load";
                }

                if (PackagesPerLoad is > 0)
                {
                    return $"{PackagesPerLoad.Value.ToString(CultureInfo.InvariantCulture)} pcs/load";
                }

                return PackageTypeName?.Trim() ?? string.Empty;
            }

            if (SourceModule.Equals("Volvo", StringComparison.OrdinalIgnoreCase))
            {
                return QuantityPerSkid is > 0
                    ? $"{QuantityPerSkid.Value.ToString(CultureInfo.InvariantCulture)} pcs/skid"
                    : string.Empty;
            }

            return string.Empty;
        }
    }

    public bool HasPo => !string.IsNullOrWhiteSpace(DisplayPo);

    public bool HasLocation => !string.IsNullOrWhiteSpace(DisplayLocation);

    public bool HasNotes => !string.IsNullOrWhiteSpace(DisplayNotes);

    public bool HasLoadsOrSkids => !string.IsNullOrWhiteSpace(DisplayLoadsOrSkids);

    public bool HasUnitsPerSkid => !string.IsNullOrWhiteSpace(DisplayUnitsPerSkid);
}
