namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One paper type a printer driver reports, pairing the name the operator sees with the driver's own
/// <c>dmMediaType</c> value so a saved choice can be applied to a job.
/// </summary>
/// <param name="Name">The paper type name the driver reports, such as "Thick 3".</param>
/// <param name="RawKind">The driver's <c>dmMediaType</c> value for this paper type.</param>
public sealed record Model_PrinterPaperType(string Name, uint RawKind);
