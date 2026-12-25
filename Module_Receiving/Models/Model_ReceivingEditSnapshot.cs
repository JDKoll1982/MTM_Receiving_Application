using System;
using System.Globalization;

namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// The field values one edit row held when it was loaded, stored under the row's persisted identity.
/// The pending edit diff compares the live row against this snapshot, so an untouched row is never written.
/// </summary>
/// <remarks>
/// The identity is fixed by the save contract: the history record number first, then the label queue
/// row number, then the application load identifier. A row with none of the three has no identity and
/// is refused rather than sharing an empty key with another row.
/// </remarks>
public sealed class Model_ReceivingEditSnapshot
{
    private const string HistoryKeyPrefix = "history:";
    private const string QueueKeyPrefix = "queue:";
    private const string LoadKeyPrefix = "load:";

    /// <summary>The persisted identity of the row, one of <c>history:{id}</c>, <c>queue:{id}</c>, <c>load:{guid}</c>.</summary>
    public string Key { get; init; } = string.Empty;

    /// <summary>The part identifier the row was loaded with.</summary>
    public string PartID { get; init; } = string.Empty;

    /// <summary>The PO number the row was loaded with; null for a non-PO item.</summary>
    public string? PoNumber { get; init; }

    /// <summary>The PO line number the row was loaded with.</summary>
    public string PoLineNumber { get; init; } = string.Empty;

    /// <summary>The load number the row was loaded with.</summary>
    public int LoadNumber { get; init; }

    /// <summary>The recorded weight the row was loaded with.</summary>
    public decimal WeightQuantity { get; init; }

    /// <summary>
    /// The stored quantity column. Not exposed by <see cref="Model_ReceivingLoad"/>, so it is recorded only
    /// when the caller that captured the snapshot held the stored value.
    /// </summary>
    public decimal? Quantity { get; init; }

    /// <summary>The receipt date the row was loaded with.</summary>
    public DateTime ReceivedDate { get; init; }

    /// <summary>
    /// The stored transaction date. Not exposed by <see cref="Model_ReceivingLoad"/>, so it is recorded only
    /// when the caller that captured the snapshot held the stored value.
    /// </summary>
    public DateTime? TransactionDate { get; init; }

    /// <summary>The part type the row was loaded with; a blank part type stays blank.</summary>
    public string PartType { get; init; } = string.Empty;

    /// <summary>The location the row was loaded with.</summary>
    public string InitialLocation { get; init; } = string.Empty;

    /// <summary>The heat or lot number the row was loaded with; blank stays blank.</summary>
    public string Heat { get; init; } = string.Empty;

    /// <summary>The package count the row was loaded with.</summary>
    public int PackagesPerLoad { get; init; }

    /// <summary>The package type name the row was loaded with.</summary>
    public string PackageTypeName { get; init; } = string.Empty;

    /// <summary>The per-package weight the row was loaded with.</summary>
    public decimal WeightPerPackage { get; init; }

    /// <summary>True when the row was loaded as a non-PO item.</summary>
    public bool IsNonPoItem { get; init; }

    /// <summary>
    /// The row's persisted identity, or null when the row carries no history record number, no queue row
    /// number and no application identifier.
    /// </summary>
    public static string? TryCreateKey(Model_ReceivingLoad? load)
    {
        if (load is null)
        {
            return null;
        }

        if (load.HistoryRecordID is int historyRecordId && historyRecordId > 0)
        {
            return HistoryKeyPrefix + historyRecordId.ToString(CultureInfo.InvariantCulture);
        }

        if (load.LabelDataRecordID is int queueRowId && queueRowId > 0)
        {
            return QueueKeyPrefix + queueRowId.ToString(CultureInfo.InvariantCulture);
        }

        if (load.LoadID != Guid.Empty)
        {
            return LoadKeyPrefix + load.LoadID.ToString("D");
        }

        return null;
    }

    /// <summary>
    /// The row's persisted identity, or <see cref="InvalidOperationException"/> when the row has none.
    /// </summary>
    public static string CreateKey(Model_ReceivingLoad load)
    {
        ArgumentNullException.ThrowIfNull(load);

        return TryCreateKey(load)
            ?? throw new InvalidOperationException(
                "A row with no history record number, queue row number or load identifier cannot be tracked for edits."
            );
    }

    /// <summary>
    /// Captures the loaded values of <paramref name="load"/> under its persisted identity.
    /// </summary>
    /// <param name="load">The row as storage returned it.</param>
    /// <param name="quantity">The stored quantity column, when the caller holds it.</param>
    /// <param name="transactionDate">The stored transaction date, when the caller holds it.</param>
    public static Model_ReceivingEditSnapshot Capture(
        Model_ReceivingLoad load,
        decimal? quantity = null,
        DateTime? transactionDate = null
    )
    {
        ArgumentNullException.ThrowIfNull(load);

        return new Model_ReceivingEditSnapshot
        {
            Key = CreateKey(load),
            PartID = load.PartID,
            PoNumber = load.PoNumber,
            PoLineNumber = load.PoLineNumber,
            LoadNumber = load.LoadNumber,
            WeightQuantity = load.WeightQuantity,
            Quantity = quantity,
            ReceivedDate = load.ReceivedDate,
            TransactionDate = transactionDate,
            PartType = load.PartType,
            InitialLocation = load.InitialLocation,
            Heat = load.HeatLotNumber,
            PackagesPerLoad = load.PackagesPerLoad,
            PackageTypeName = load.PackageTypeName,
            WeightPerPackage = load.WeightPerPackage,
            IsNonPoItem = load.IsNonPOItem,
        };
    }
}
