using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// Answers whether every print type has a printer saved for the signed-in operator, which is what the shell
/// asks once at startup before the operator discovers it on the first print (FR-006, FR-041).
/// </summary>
public interface IService_SharedPrintSetupReadiness
{
    /// <summary>
    /// The print types that have no printer saved yet, in the catalogue's order.
    /// </summary>
    /// <param name="cancellationToken">Abandons the check when the caller no longer needs it.</param>
    /// <returns>The print types still to configure; empty when every one has a printer.</returns>
    Task<IReadOnlyList<Model_PrintTypeDefinition>> FindUnconfiguredPrintTypesAsync(
        CancellationToken cancellationToken = default
    );
}
