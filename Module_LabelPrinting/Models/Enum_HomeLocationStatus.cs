namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>How ready a home location label row is to print.</summary>
public enum Enum_HomeLocationStatus
{
    /// <summary>No location has been entered for the part yet.</summary>
    NeedsLocation,

    /// <summary>A location was entered but Infor Visual does not have it.</summary>
    InvalidLocation,

    /// <summary>The part and its location are both valid and ready to print.</summary>
    Ready,
}
