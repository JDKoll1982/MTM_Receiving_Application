using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Core.Contracts.Services;

/// <summary>
/// Persistence contract for the master label queue that LabelView 2022 reads directly over ODBC.
/// </summary>
public interface IDao_MasterLabelData
{
    /// <summary>
    /// Writes one master label row and returns its new id.
    /// </summary>
    Task<Model_Dao_Result<int>> InsertAsync(Model_MasterLabel label);

    /// <summary>
    /// Writes every label in one connection and transaction, rolling back on the first failure.
    /// </summary>
    Task<Model_Dao_Result<int>> InsertManyAsync(IReadOnlyList<Model_MasterLabel> labels);

    /// <summary>
    /// Returns one module's master labels for one operator, ordered by label index then id.
    /// </summary>
    Task<Model_Dao_Result<List<Model_MasterLabel>>> GetByOperatorAsync(
        string module,
        int operatorEmployeeNumber
    );

    /// <summary>
    /// Deletes one module's master labels, the caller's own rows or every operator's.
    /// </summary>
    Task<Model_Dao_Result<int>> ClearByOperatorAsync(
        string module,
        int employeeNumber,
        bool clearAll
    );
}
