using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// Writes a table-shaped document to a PDF from the same layout the preview shows and the printer
/// receives, so a saved copy cannot disagree with the paper (FR-032, FR-051).
/// </summary>
public interface IService_SharedPrintPdf
{
    /// <summary>
    /// Writes the document to a PDF at the given page size.
    /// </summary>
    /// <param name="path">Where to write the file.</param>
    /// <param name="document">The document to write.</param>
    /// <param name="options">The operator's columns, order, sort and corrections.</param>
    /// <param name="pageWidthMm">The page width, in millimetres.</param>
    /// <param name="pageHeightMm">The page height, in millimetres.</param>
    /// <param name="cancellationToken">Abandons the write.</param>
    /// <returns>The outcome, with the page count written on success.</returns>
    Task<Model_Dao_Result<int>> WriteAsync(
        string path,
        Model_PrintDocument document,
        Model_PrintOptions options,
        float pageWidthMm,
        float pageHeightMm,
        CancellationToken cancellationToken = default
    );
}
