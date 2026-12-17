namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One label waiting to print on the MTM Home Location Label page: the part number, its home location
/// and whether the pair is ready.
/// </summary>
/// <param name="PartNumber">The part id the label prints.</param>
/// <param name="Location">The canonical home location, or empty while none is entered.</param>
/// <param name="Status">Whether the row is ready to print.</param>
/// <param name="IsNonInventoried">
/// True when the part came from the receiving app's non-inventoried parts list, whose home location is
/// stored back to the database; false for a part that only exists in Infor Visual.
/// </param>
public sealed record Model_HomeLocationLabelRow(
    string PartNumber,
    string Location,
    Enum_HomeLocationStatus Status,
    bool IsNonInventoried
)
{
    /// <summary>The word the table's Status column shows.</summary>
    public string StatusText =>
        Status switch
        {
            Enum_HomeLocationStatus.Ready => "Ready",
            Enum_HomeLocationStatus.InvalidLocation => "Invalid location",
            _ => "Needs location",
        };

    /// <summary>True when the row is ready to print.</summary>
    public bool IsReady => Status == Enum_HomeLocationStatus.Ready;

    /// <summary>True when the row has no location yet.</summary>
    public bool IsNeedsLocation => Status == Enum_HomeLocationStatus.NeedsLocation;

    /// <summary>True when the row's location is not in Infor Visual.</summary>
    public bool IsInvalidLocation => Status == Enum_HomeLocationStatus.InvalidLocation;
}
