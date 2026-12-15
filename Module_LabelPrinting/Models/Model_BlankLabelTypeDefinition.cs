namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One resolved blank label type: the layout to draw and the print setup it follows.
/// </summary>
public sealed record Model_BlankLabelTypeDefinition(
    Enum_BlankLabelType Kind,
    string DisplayName,
    string LabelKey,
    bool IsCustom
);
