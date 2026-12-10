using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// Hands a document that is already laid out as HTML to the browser the machine uses, so the operator
/// gets the browser's own print dialog over the page the design produced.
/// </summary>
/// <remarks>
/// This is the older, simpler route a report takes when its layout lives in CSS: the browser is the
/// renderer and the pager, so nothing has to be rasterised, sliced or re-flowed on the way to the paper.
/// </remarks>
public interface IService_SharedHtmlPrinter
{
    /// <summary>
    /// Writes the document to a temporary file, opens it in the default browser and asks the browser to
    /// print it.
    /// </summary>
    /// <param name="html">The whole document, ready for a browser.</param>
    /// <param name="documentTitle">The document's name, used to name the file and the job.</param>
    /// <param name="printTypeKey">Which print type the document belongs to.</param>
    /// <param name="cancellationToken">Abandons the hand-off.</param>
    /// <returns>What happened, in the same shape the print window reports.</returns>
    Task<Model_PrintJobResult> PrintAsync(
        string html,
        string documentTitle,
        string printTypeKey,
        CancellationToken cancellationToken = default
    );
}
