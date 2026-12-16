using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Contracts;

/// <summary>
/// Builds the estimated number of coils/skids still expected on a PO from the per-part average
/// weight/quantity of one completed load/skid.
/// </summary>
public interface IService_ReceivingPackageEstimate
{
    /// <summary>
    /// Reads per-part average load/skid weights from receiving history and the active label queue.
    /// Returns an empty map when the read fails, so the estimate surfaces stay quiet rather than
    /// showing invented values.
    /// </summary>
    public Task<IReadOnlyDictionary<string, Model_ReceivingPackageAverage>> GetAveragesByPartAsync();

    /// <summary>
    /// Builds an estimate for one part using prior history only, as shown before the current
    /// transaction is generated.
    /// </summary>
    public Model_ReceivingPackageEstimate BuildHistoryEstimate(
        string partID,
        decimal remainingQuantity,
        string? unitOfMeasure,
        IReadOnlyDictionary<string, Model_ReceivingPackageAverage> averages
    );

    /// <summary>
    /// Builds one estimate per part on the transaction. The average includes the transaction's own
    /// loads, and their quantity is subtracted from the PO remaining before counting what is left.
    /// </summary>
    public IReadOnlyList<Model_ReceivingPackageEstimate> BuildTransactionEstimates(
        IEnumerable<Model_ReceivingLoad> loads,
        IReadOnlyDictionary<string, Model_ReceivingPackageAverage> averages
    );
}
