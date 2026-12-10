using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// The one way a surface reaches the print preview. Every print surface hands over a
/// <see cref="Model_PrintPreviewRequest"/> and reads back the job's result; nothing else opens a window.
/// </summary>
public interface IService_SharedPrintPreviewLauncher
{
    /// <summary>Shows the document in the one preview window and reports what happened.</summary>
    /// <param name="request">The document, its print type, the owner window and the cancellation token.</param>
    /// <returns>The job's result, including the identifier that the job log carries.</returns>
    Task<Model_PrintJobResult> ShowAsync(Model_PrintPreviewRequest request);
}
