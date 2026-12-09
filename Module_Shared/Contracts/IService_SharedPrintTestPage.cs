using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// Prints one page to a print type's printer, so an administrator can prove the device, the media and
/// the pipeline an ordinary job takes, without spending a real job on it (FR-042, SC-010).
/// </summary>
public interface IService_SharedPrintTestPage
{
    /// <summary>
    /// Builds the document the test prints: a title and the facts that identify the sheet, flowed as a
    /// table-shaped document so it goes through the same renderer every report uses.
    /// </summary>
    /// <param name="printType">The entry the page is for.</param>
    /// <param name="setup">The setup the page will go out with.</param>
    /// <param name="operatorName">Who asked, printed on the page so a stray sheet can be traced.</param>
    /// <returns>The document, which lays out as exactly one page.</returns>
    Model_PrintDocument BuildDocument(
        Model_PrintTypeDefinition printType,
        Model_PrintSetup setup,
        string operatorName
    );

    /// <summary>
    /// Sends exactly one page to the printer the row is showing, using the setup as the row holds it, so
    /// a printer the operator has just chosen is the one the test page proves (FR-042, US7/AC2).
    /// </summary>
    /// <param name="printTypeKey">The print type to prove.</param>
    /// <param name="setup">The setup to prove, saved or not.</param>
    /// <param name="operatorName">Who asked.</param>
    /// <param name="cancellationToken">Abandons the job before it is spooled.</param>
    /// <returns>What became of the job.</returns>
    Task<Model_PrintJobResult> PrintOnePageAsync(
        string printTypeKey,
        Model_PrintSetup setup,
        string operatorName,
        CancellationToken cancellationToken = default
    );
}
