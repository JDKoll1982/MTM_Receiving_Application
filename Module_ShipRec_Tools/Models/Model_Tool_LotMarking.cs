using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Models;

/// <summary>
/// One lot's permanent marking, as stored in the lot_markings table.
/// A lot is the pair (normalized heat number, supplier group).
/// </summary>
public partial class Model_Tool_LotMarking : ObservableObject
{
    [ObservableProperty]
    public partial int Id { get; set; }

    /// <summary>
    /// The heat number exactly as it was first captured. Never rewritten by normalization.
    /// </summary>
    [ObservableProperty]
    public partial string HeatNumber { get; set; } = string.Empty;

    /// <summary>
    /// The matching key. Two heat values that normalize to the same key share one marking.
    /// </summary>
    [ObservableProperty]
    public partial string HeatNumberNormalized { get; set; } = string.Empty;

    /// <summary>
    /// The supplier group. The official supplier id when it could be resolved, otherwise the
    /// normalized supplier name, or the shared group used when a receipt has no supplier.
    /// Never empty, because a unique key cannot treat one null as equal to another.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SupplierText))]
    public partial string SupplierId { get; set; } = string.Empty;

    /// <summary>
    /// The supplier name as it appeared on the receipt, kept for display and audit.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SupplierText))]
    public partial string SupplierName { get; set; } = string.Empty;

    /// <summary>
    /// The supplier as a person reads it: the name the receipt carried, and the group key only when the
    /// receipt named none. A lot whose supplier resolved to its Infor Visual id still shows the vendor's
    /// name, which is what every other screen and every receiving line calls it.
    /// </summary>
    public string SupplierText =>
        string.IsNullOrWhiteSpace(SupplierName) ? SupplierId : SupplierName;

    /// <summary>
    /// The shape emoji stored in shape_code. The glyph itself is the persisted value, so a
    /// marking recorded today keeps its exact appearance no matter how the palette list changes.
    /// </summary>
    [ObservableProperty]
    public partial string ShapeCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ColorCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MarkingSource { get; set; } = string.Empty;

    /// <summary>
    /// When set, the resolver returns this marking untouched and probes nothing.
    /// </summary>
    [ObservableProperty]
    public partial bool IsLocked { get; set; }

    [ObservableProperty]
    public partial string FirstSeenPartNumber { get; set; } = string.Empty;

    /// <summary>
    /// Why the marking was replaced by hand. Required on a manual change.
    /// </summary>
    [ObservableProperty]
    public partial string ChangeReason { get; set; } = string.Empty;

    /// <summary>
    /// The user who last resolved or changed the marking.
    /// </summary>
    [ObservableProperty]
    public partial string ResolvedBy { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? ResolvedAt { get; set; }

    [ObservableProperty]
    public partial string Notes { get; set; } = string.Empty;

    /// <summary>
    /// How many receiving lines carry this lot, across the queue and history. Filled in when the list
    /// is read and never stored, so it cannot go stale and reading it writes nothing.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LineCountText))]
    public partial int LineCount { get; set; }

    /// <summary>
    /// When this lot was last seen on a receiving line. Null when no line carries the lot, which is
    /// the honest answer for a lot whose number has been corrected away.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastLineText))]
    public partial DateTime? LastLineDate { get; set; }

    /// <summary>The line count as it is shown in the list, using a dash when the lot has no lines.</summary>
    public string LineCountText =>
        LineCount == 0 ? "-" : LineCount.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// The part numbers that carry this lot, comma separated and in a stable order, or a dash when
    /// none does. Read from the receiving rows rather than stored on the marking, so it is right for
    /// the lots recorded before the enabled part list was consulted.
    /// </summary>
    [ObservableProperty]
    public partial string PartsText { get; set; } = "-";

    /// <summary>The most recent line's date as it is shown in the list, using a dash when there is none.</summary>
    public string LastLineText =>
        LastLineDate is null
            ? "-"
            : LastLineDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
