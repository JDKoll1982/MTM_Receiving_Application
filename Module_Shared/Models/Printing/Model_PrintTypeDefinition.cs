using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One entry in the print-type catalogue: what a print type is called, whether it is label-shaped
/// or table-shaped, and the page defaults a job starts from.
/// </summary>
public sealed class Model_PrintTypeDefinition
{
    /// <summary>Stable identifier, for example <c>normal-labels</c>. Settings keys are built from it.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>The name the operator sees, for example <c>normal labels</c>.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Whether the type prints labels or a table document; never inferred from content.</summary>
    public Enum_PrintTypeShape Shape { get; set; } = Enum_PrintTypeShape.Table;

    /// <summary>The paper applied when nothing is saved for the type.</summary>
    public string DefaultPaperName { get; set; } = string.Empty;

    /// <summary>The orientation applied when nothing is saved for the type.</summary>
    public bool DefaultLandscape { get; set; }

    /// <summary>False for types that ignore a saved tray, such as the Zebra mini labels.</summary>
    public bool UsesTray { get; set; } = true;

    /// <summary>Whether the type may offer the colour choice.</summary>
    public bool OffersColour { get; set; } = true;

    /// <summary>One copy unless the operator asks for more.</summary>
    public int DefaultCopies { get; set; } = 1;

    /// <summary>The most copies a single run will ask for.</summary>
    public int MaximumCopies { get; set; } = 50;
}
