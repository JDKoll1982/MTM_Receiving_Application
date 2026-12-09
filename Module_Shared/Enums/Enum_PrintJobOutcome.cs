namespace MTM_Receiving_Application.Module_Shared.Enums;

/// <summary>
/// What the application can honestly report about a submitted print job.
/// </summary>
public enum Enum_PrintJobOutcome
{
    /// <summary>The spooler accepted the job; it does not claim paper came out.</summary>
    Sent = 0,

    /// <summary>The operator closed the preview or cancelled preparation; nothing was sent.</summary>
    Cancelled = 1,

    /// <summary>A pre-print check or profile check refused the job; nothing was sent.</summary>
    Refused = 2,

    /// <summary>The spooler or printer rejected the job.</summary>
    Failed = 3,

    /// <summary>
    /// The job left the application for another program, such as a label file opened in LABELVIEW. It says
    /// nothing about paper: this application did not spool it and cannot report what happened next.
    /// </summary>
    HandedOff = 4,
}
