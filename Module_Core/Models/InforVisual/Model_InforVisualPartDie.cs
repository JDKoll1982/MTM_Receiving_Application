namespace MTM_Receiving_Application.Module_Core.Models.InforVisual;

/// <summary>
/// A part's die assignment in Infor Visual: the die part ID (FGT#) held in the part's USER_1 field
/// and the location held on the die row's USER_2 field.
/// </summary>
public class Model_InforVisualPartDie
{
    /// <summary>The part number that was looked up.</summary>
    public string PartNumber { get; set; } = string.Empty;

    /// <summary>The die number stored on the part, or empty when the part has none.</summary>
    public string DieNumber { get; set; } = string.Empty;

    /// <summary>True when the die number resolves to a real die row (TOOL_OR_FIXTURE = 'Y').</summary>
    public bool DieFound { get; set; }

    /// <summary>The die location stored on the die row, or empty when it has none.</summary>
    public string DieLocation { get; set; } = string.Empty;

    /// <summary>The die's description.</summary>
    public string DieDescription { get; set; } = string.Empty;
}
