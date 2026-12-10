using System;
using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// What happened to one submitted print job, whether it reached the spooler or not. One shape is
/// returned by the preview and by the direct-print path, so every surface reports the same thing.
/// </summary>
public sealed class Model_PrintJobResult
{
    /// <summary>One identifier per submitted job, also written to the structured log.</summary>
    public string JobId { get; set; } = string.Empty;

    /// <summary>The outcome, never claiming more than the application can know.</summary>
    public Enum_PrintJobOutcome Outcome { get; set; } = Enum_PrintJobOutcome.Cancelled;

    /// <summary>Which print type printed.</summary>
    public string PrintTypeKey { get; set; } = string.Empty;

    /// <summary>The label that printed, or empty for a table document.</summary>
    public string LabelKey { get; set; } = string.Empty;

    /// <summary>The label's template revision, or <c>null</c> for a table document.</summary>
    public string? TemplateRevision { get; set; }

    /// <summary>The printer the job was handed to.</summary>
    public string PrinterName { get; set; } = string.Empty;

    /// <summary>How many times each page is repeated.</summary>
    public int Copies { get; set; } = 1;

    /// <summary>How many pages the job holds.</summary>
    public int PageCount { get; set; }

    /// <summary>The signed-in operator from the session.</summary>
    public int OperatorId { get; set; }

    /// <summary>
    /// The reason on <see cref="Enum_PrintJobOutcome.Refused"/> and
    /// <see cref="Enum_PrintJobOutcome.Failed"/>; the diagnostic text behind <c>Details</c>.
    /// </summary>
    public string? Message { get; set; }

    /// <summary>Set only when the spooler accepted the job.</summary>
    public DateTimeOffset? SentAt { get; set; }

    /// <summary>
    /// True when the job was refused because the saved setup no longer applies to its printer, which is
    /// the one refusal the operator can answer by reconfiguring or by taking the printer's own defaults
    /// (FR-062). Every other refusal is about the document and cannot be fixed from the result strip.
    /// </summary>
    public bool RecommendsReconfigure { get; set; }
}
