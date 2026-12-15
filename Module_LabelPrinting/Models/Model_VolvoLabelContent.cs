using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// The values one Volvo tag prints, already read from the label row.
/// </summary>
/// <remarks>
/// The label reads six columns of <c>volvo_generated_label_data</c> and nothing else: the part, its quantity,
/// which skid of how many, the description, the operator who received it and when the row was written.
/// </remarks>
public sealed record Model_VolvoLabelContent
{
    /// <summary>The part the tag describes, which the label prints as "Empty" when it is blank.</summary>
    public required string PartNumber { get; init; }

    /// <summary>The pieces on this skid.</summary>
    public int Quantity { get; init; }

    /// <summary>Which skid of the shipment this tag is for, counting from 1.</summary>
    public int SkidNumber { get; init; }

    /// <summary>How many skids the shipment holds.</summary>
    public int TotalSkids { get; init; }

    /// <summary>The part description the tag prints under the rule.</summary>
    public string PartDescription { get; init; } = string.Empty;

    /// <summary>The operator who received the shipment, or 0 when the row records none.</summary>
    public int EmployeeNumber { get; init; }

    /// <summary>
    /// When the row was written, which the tag prints as its date line, or <c>null</c> when the row
    /// records no timestamp and the label's date formula falls back to today's date.
    /// </summary>
    public DateTime? CreatedAt { get; init; }
}
