namespace MTM_Receiving_Application.Module_Shared.Enums;

/// <summary>
/// The role of a text block, which picks the type ramp rung the renderer draws it at. Sizes come
/// from <c>TypeRamp.xaml</c> values expressed in millimetres.
/// </summary>
public enum Enum_PrintTextStyle
{
    /// <summary>A heading for the whole document.</summary>
    Title = 0,

    /// <summary>A heading for one section.</summary>
    Subtitle = 1,

    /// <summary>Ordinary body text.</summary>
    Body = 2,
}
