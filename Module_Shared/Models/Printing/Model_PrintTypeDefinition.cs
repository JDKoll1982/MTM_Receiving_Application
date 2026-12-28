using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One entry in the print-type catalogue: what a print type is called, whether it is label-shaped
/// or table-shaped, and how many copies a job may ask for.
/// </summary>
public sealed class Model_PrintTypeDefinition
{
    /// <summary>Stable identifier, for example <c>normal-labels</c>. Settings keys are built from it.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>The name the operator sees, for example <c>normal labels</c>.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Whether the type prints labels or a table document; never inferred from content.</summary>
    public Enum_PrintTypeShape Shape { get; set; } = Enum_PrintTypeShape.Table;

    /// <summary>One copy unless the operator asks for more.</summary>
    public int DefaultCopies { get; set; } = 1;

    /// <summary>The most copies a single run will ask for.</summary>
    public int MaximumCopies { get; set; } = 50;
}