namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>How the Stock &amp; Supply Report modal searches for material cards.</summary>
public enum Enum_PrintLabels_PartDossierSearchMode
{
    /// <summary>One location.</summary>
    Location,

    /// <summary>One part number.</summary>
    Part,

    /// <summary>A start/stop location range.</summary>
    LocationRange,
}
