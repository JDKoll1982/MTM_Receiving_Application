namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// The compact job summary shown before a job is sent: count, printer, paper, orientation and
/// copies, rendered as one line.
/// </summary>
public sealed class Model_PrintJobSummary
{
    /// <summary>The count of pages or labels in the job.</summary>
    public int Count { get; set; }

    /// <summary>The printer the job is going to.</summary>
    public string PrinterName { get; set; } = string.Empty;

    /// <summary>The paper the job is laid out on.</summary>
    public string PaperName { get; set; } = string.Empty;

    /// <summary>True for landscape, false for portrait.</summary>
    public bool Landscape { get; set; }

    /// <summary>How many copies will be asked for.</summary>
    public int Copies { get; set; } = 1;
}
