using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Remembers which confirmation findings the operator has acknowledged for one batch.
/// </summary>
/// <remarks>
/// One acknowledgement covers every Confirm finding in the batch, because the operator is answering
/// one question about one batch. A Block finding is never covered: it is a correction, not a
/// judgement call, so acknowledging it would only hide it. The whole set is discarded whenever the
/// selection or the expected total changes, because the acknowledgment was given for the batch the
/// operator was looking at, not for the one that replaced it.
/// </remarks>
public sealed class Helper_ReceivingBatchAcknowledgement
{
    private readonly HashSet<string> _acknowledged = new(StringComparer.Ordinal);

    /// <summary>True when nothing has been acknowledged yet.</summary>
    public bool IsEmpty => _acknowledged.Count == 0;

    /// <summary>
    /// Acknowledges every Confirm finding in <paramref name="findings"/>. Block findings are left
    /// alone and still block.
    /// </summary>
    public void AcknowledgeAll(IEnumerable<Model_ReceivingBatchFinding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);

        foreach (var finding in findings.Where(finding => finding.RequiresAcknowledgement))
        {
            _acknowledged.Add(KeyOf(finding));
            finding.IsAcknowledged = true;
        }
    }

    /// <summary>
    /// True when every Confirm finding has been acknowledged. A batch that is already blocked is
    /// not satisfied by any acknowledgement.
    /// </summary>
    public bool IsSatisfied(IEnumerable<Model_ReceivingBatchFinding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);

        var materialised = findings.ToList();

        return !HasBlocking(materialised)
            && materialised
                .Where(finding => finding.RequiresAcknowledgement)
                .All(finding => _acknowledged.Contains(KeyOf(finding)));
    }

    /// <summary>True when any finding blocks the batch, acknowledged or not.</summary>
    public static bool HasBlocking(IEnumerable<Model_ReceivingBatchFinding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);

        return findings.Any(finding => finding.IsBlocking);
    }

    /// <summary>Discards every acknowledgement held for the batch.</summary>
    public void Invalidate()
    {
        _acknowledged.Clear();
    }

    private static string KeyOf(Model_ReceivingBatchFinding finding) =>
        $"{finding.FieldKey}|{finding.MessageKey}";
}
