using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Contracts;

/// <summary>
/// Prints labels from the application itself instead of handing a label file to LABELVIEW.
/// </summary>
/// <remarks>
/// Each label is its own sub-module under <c>Labels\</c>; this contract is the seam a caller uses, so
/// a workflow never needs to know how a label is laid out or which printer it goes to.
/// </remarks>
public interface IService_LabelPrinting
{
    /// <summary>
    /// Shows the tags in a print preview and, if the operator confirms, prints them. The printer,
    /// its own settings, the tray and the copies chosen there are kept for this operator and this
    /// label, so the next run opens on the same setup.
    /// </summary>
    /// <param name="tags">The tags to preview, in the order they should come off the printer.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <returns>Whether anything printed, and how many tags went to the printer.</returns>
    public Task<Model_LabelPrintResult> PreviewReceivingLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        IntPtr ownerHandle
    );

    /// <summary>
    /// Prints one page per tag on the receiving label, without showing a preview.
    /// </summary>
    /// <param name="tags">The tags to print, in the order they should come off the printer.</param>
    /// <param name="printerName">The printer to send to; the Windows default when omitted.</param>
    /// <returns>The outcome, with the reason when the job cannot be built or sent.</returns>
    public Task<Model_Dao_Result> PrintReceivingLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        string? printerName = null
    );

    /// <summary>
    /// Renders one tag to an image without printing it, so the layout can be checked.
    /// </summary>
    /// <param name="tag">The tag to render.</param>
    /// <param name="dotsPerInch">The resolution to render at.</param>
    /// <returns>The rendered label.</returns>
    public Bitmap RenderReceivingLabel(Model_ReceivingLabelContent tag, float dotsPerInch = 150f);

    /// <summary>
    /// The printers installed on this machine, for a caller that lets the operator choose one.
    /// </summary>
    /// <returns>The printer names.</returns>
    public IReadOnlyList<string> GetInstalledPrinters();
}
