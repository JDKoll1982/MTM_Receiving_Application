using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Core.Contracts.Services;

/// <summary>
/// Service contract for persisting, reading, and clearing master label rows.
/// </summary>
public interface IService_MasterLabelData
{
    /// <summary>
    /// Persists every label in <paramref name="labels"/> for <paramref name="module"/>
    /// in a single transactional write.
    /// </summary>
    Task<Model_Dao_Result> SaveAsync(string module, IReadOnlyList<Model_MasterLabel> labels);

    /// <summary>
    /// Returns the saved labels for <paramref name="module"/> belonging to
    /// <paramref name="operatorEmployeeNumber"/>, ordered by label index.
    /// </summary>
    Task<Model_Dao_Result<List<Model_MasterLabel>>> GetByOperatorAsync(
        string module,
        int operatorEmployeeNumber
    );

    /// <summary>
    /// Clears saved labels for <paramref name="module"/>. When <paramref name="clearAll"/>
    /// is false, only <paramref name="employeeNumber"/>'s own rows are removed.
    /// </summary>
    Task<Model_Dao_Result> ClearAsync(string module, int employeeNumber, bool clearAll);
}
