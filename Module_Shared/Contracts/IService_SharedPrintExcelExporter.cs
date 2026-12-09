using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// Writes a table-shaped document's visible columns and rows to a workbook, so what the operator shaped
/// on screen is what the file holds (FR-029, FR-032).
/// </summary>
public interface IService_SharedPrintExcelExporter
{
    /// <summary>
    /// Exports the document's table as the options leave it.
    /// </summary>
    /// <param name="path">Where to write the workbook.</param>
    /// <param name="document">The document being exported.</param>
    /// <param name="options">The visible columns, their order, the sort and the corrections column.</param>
    /// <returns>The outcome; a document with nothing to write is refused rather than written empty.</returns>
    Task<Model_Dao_Result> ExportAsync(
        string path,
        Model_PrintDocument document,
        Model_PrintOptions options
    );
}
