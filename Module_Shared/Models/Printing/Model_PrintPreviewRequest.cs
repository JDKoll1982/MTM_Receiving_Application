using System;
using System.Threading;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// What a surface hands the launcher to open the one preview window: the document to show, the print
/// type it belongs to, the window to centre on, the data a <c>Print again</c> needs, and the token
/// that cancels preparation and spooling.
/// </summary>
/// <param name="Document">The document to preview and print.</param>
/// <param name="PrintTypeKey">The catalogue key of the print type the document prints as.</param>
/// <param name="OwnerWindowHandle">The window the preview is centred on.</param>
/// <param name="RetainedJob">The retained job data a <c>Print again</c> needs, or <c>null</c> for a first run.</param>
/// <param name="CancellationToken">Cancels preparation and spooling when the window is closed.</param>
/// <param name="Progress">
/// Where the job reports what it is doing while the preview is prepared, or <c>null</c> when nobody is
/// watching. This is what the shared status window shows while the pages are built.
/// </param>
/// <param name="PreviewWindowShown">
/// Invoked once the preview window is on screen, so a caller can close the status window it opened
/// without waiting for the operator to finish with the preview.
/// </param>
public sealed record Model_PrintPreviewRequest(
    Model_PrintDocument Document,
    string PrintTypeKey,
    IntPtr OwnerWindowHandle,
    object? RetainedJob = null,
    CancellationToken CancellationToken = default,
    IProgress<Model_SharedProgressStatus>? Progress = null,
    Action? PreviewWindowShown = null
);
