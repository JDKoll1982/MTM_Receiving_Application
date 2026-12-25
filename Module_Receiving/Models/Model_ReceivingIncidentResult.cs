namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// One safe failure description: the short code that links the operator message to the restricted log
/// entry, the operator text that carries no provider detail, and whether the operation can be retried.
/// </summary>
public sealed class Model_ReceivingIncidentResult
{
    /// <summary>The short unique code printed in the operator text as <c>Reference {incident}</c>.</summary>
    public string IncidentCode { get; init; } = string.Empty;

    /// <summary>The operator-facing message. Safe by construction: it never carries provider, procedure, server or exception text.</summary>
    public string OperatorMessage { get; init; } = string.Empty;

    /// <summary>True when retrying the operation can succeed; false when the operator must change something first.</summary>
    public bool CanRetry { get; init; }
}
