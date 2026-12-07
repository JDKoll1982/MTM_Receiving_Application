namespace MTM_Receiving_Application.Module_Core.Models.Enums;

/// <summary>
/// What the master label dialog's status line is saying, so the view can pick its mark and colour.
/// </summary>
public enum Enum_MasterLabelStatus
{
    /// <summary>A hint about what to do next, such as "select rows to create a master label".</summary>
    Guidance,

    /// <summary>A save is in flight.</summary>
    Working,

    /// <summary>The last action finished as asked.</summary>
    Success,

    /// <summary>The action was refused but the dialog is still usable.</summary>
    Warning,

    /// <summary>The action failed and the operator has to act on it.</summary>
    Failure,
}
