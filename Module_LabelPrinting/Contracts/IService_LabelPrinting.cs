using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_LabelPrinting.Contracts;

/// <summary>
/// Prints labels from the application itself instead of handing a label file to LABELVIEW.
/// </summary>
/// <remarks>
/// Each label is its own sub-module under <c>Labels\</c>; this contract is the seam a caller uses, so
/// a workflow never needs to know how a label is laid out or which printer it goes to. Both paths return
/// the one job result, so every surface reports the same thing (FR-056).
/// </remarks>
public interface IService_LabelPrinting
{
    /// <summary>
    /// Shows the tags in the print preview and, if the operator confirms, prints them. The printer, its
    /// own settings, the tray and the copies chosen there are kept for this operator and this print type,
    /// so the next run opens on the same setup.
    /// </summary>
    /// <param name="tags">The tags to preview, in the order they should come off the printer.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <param name="progress">Where the preparation reports what it is doing, or <c>null</c> when nobody is watching.</param>
    /// <param name="previewWindowShown">Invoked once the preview window is on screen.</param>
    /// <returns>The job's result, including its identifier; <see cref="Enum_PrintJobOutcome.Cancelled"/> when nothing was sent.</returns>
    public Task<Model_PrintJobResult> PreviewReceivingLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default,
        IProgress<Model_SharedProgressStatus>? progress = null,
        Action? previewWindowShown = null
    );

    /// <summary>
    /// Shows the tags in the print preview on the miniature receiving label and, if the operator
    /// confirms, prints them.
    /// </summary>
    /// <param name="tags">The tags to preview, in the order they should come off the printer.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <param name="progress">Where the preparation reports what it is doing, or <c>null</c> when nobody is watching.</param>
    /// <param name="previewWindowShown">Invoked once the preview window is on screen.</param>
    /// <returns>The job's result, including its identifier; <see cref="Enum_PrintJobOutcome.Cancelled"/> when nothing was sent.</returns>
    public Task<Model_PrintJobResult> PreviewReceivingMiniLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default,
        IProgress<Model_SharedProgressStatus>? progress = null,
        Action? previewWindowShown = null
    );

    /// <summary>
    /// Shows blank writable labels on the selected label layout in the print preview and, if the operator
    /// confirms, prints them. A type the application does not recognise prints on the Receiving layout.
    /// </summary>
    /// <param name="blankLabelType">The label type selected or typed by the operator.</param>
    /// <param name="labelCount">How many blank labels to print.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <param name="progress">Where the preparation reports what it is doing, or <c>null</c> when nobody is watching.</param>
    /// <param name="previewWindowShown">Invoked once the preview window is on screen.</param>
    /// <returns>The job's result, including its identifier; <see cref="Enum_PrintJobOutcome.Cancelled"/> when nothing was sent.</returns>
    public Task<Model_PrintJobResult> PreviewBlankLabelsAsync(
        string blankLabelType,
        int labelCount,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default,
        IProgress<Model_SharedProgressStatus>? progress = null,
        Action? previewWindowShown = null
    );

    /// <summary>
    /// Shows the tags in the print preview on the dunnage tag and, if the operator confirms, prints them.
    /// </summary>
    /// <param name="tags">The loads to preview, in the order they should come off the printer.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result, including its identifier; <see cref="Enum_PrintJobOutcome.Cancelled"/> when nothing was sent.</returns>
    public Task<Model_PrintJobResult> PreviewDunnageLabelsAsync(
        IReadOnlyList<Model_DunnageLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Shows the tags in the print preview on the miniature dunnage tag and, if the operator confirms,
    /// prints them.
    /// </summary>
    /// <param name="tags">The loads to preview, in the order they should come off the printer.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result, including its identifier; <see cref="Enum_PrintJobOutcome.Cancelled"/> when nothing was sent.</returns>
    public Task<Model_PrintJobResult> PreviewDunnageMiniLabelsAsync(
        IReadOnlyList<Model_DunnageLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Shows the tags in the print preview on the Volvo tag and, if the operator confirms, prints them.
    /// </summary>
    /// <param name="tags">The tags to preview, in the order they should come off the printer.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result, including its identifier; <see cref="Enum_PrintJobOutcome.Cancelled"/> when nothing was sent.</returns>
    public Task<Model_PrintJobResult> PreviewVolvoLabelsAsync(
        IReadOnlyList<Model_VolvoLabelContent> tags,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Shows the rack location labels in the print preview and, if the operator confirms, prints them.
    /// </summary>
    /// <param name="locations">The rack locations to print, one label each, in print order.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result; a refused or cancelled job sent nothing.</returns>
    public Task<Model_PrintJobResult> PreviewRackLabelsAsync(
        IReadOnlyList<string> locations,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Shows the home location labels in the print preview and, if the operator confirms, prints them.
    /// Each label carries one part number and its home location.
    /// </summary>
    /// <param name="labels">The part number and location pairs to print, one label each, in print order.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result; a refused or cancelled job sent nothing.</returns>
    public Task<Model_PrintJobResult> PreviewHomeLocationLabelsAsync(
        IReadOnlyList<Model_HomeLocationContent> labels,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Shows the die location labels in the print preview and, if the operator confirms, prints them.
    /// Each label carries one die location and one to four part/die entries.
    /// </summary>
    /// <param name="labels">The die location labels to print, in print order.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result; a refused or cancelled job sent nothing.</returns>
    public Task<Model_PrintJobResult> PreviewDieLocationLabelsAsync(
        IReadOnlyList<Model_DieLocationLabel> labels,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Shows the message labels in the print preview and, if the operator confirms, prints them.
    /// Each label carries the message lines, the optional box count and the optional attention line.
    /// </summary>
    /// <param name="labels">The labels to print, in print order.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result; a refused or cancelled job sent nothing.</returns>
    public Task<Model_PrintJobResult> PreviewMessageLabelsAsync(
        IReadOnlyList<Model_MessageLabelContent> labels,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Shows the cut-out lot code card sheets in the print preview and, if the operator confirms, prints
    /// them. Cards print on the normal label's own setup, so no second printer has to be configured.
    /// </summary>
    /// <param name="sheets">One entry per printed sheet, in the order they should come off the printer.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result; a refused or cancelled job sent nothing.</returns>
    public Task<Model_PrintJobResult> PreviewLotCodeCardSheetsAsync(
        IReadOnlyList<Model_LotCodeCardContent> sheets,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Shows the cut-apart miniature part label sheets in the print preview and, if the operator
    /// confirms, prints them. Each line's quantity is the number of cut labels it makes; the cut labels
    /// are packed four to a 6 x 4 inch sheet.
    /// </summary>
    /// <param name="lines">The lines to preview, in the order they should come off the printer.</param>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result; a refused or cancelled job sent nothing.</returns>
    public Task<Model_PrintJobResult> PreviewMiniPartLabelSheetsAsync(
        IReadOnlyList<Model_MiniPartLabelContent> lines,
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Prints one page per tag on the receiving label, without showing a preview, using the complete
    /// saved setup for the label's print type.
    /// </summary>    /// <param name="printerName">A printer to use for this run only; the saved one when omitted.</param>
    /// <param name="cancellationToken">Abandons the job between pages when cancelled.</param>
    /// <returns>The job's result; a refused or cancelled job sent nothing.</returns>
    public Task<Model_PrintJobResult> PrintReceivingLabelsAsync(
        IReadOnlyList<Model_ReceivingLabelContent> tags,
        string? printerName = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Renders one tag to an image without printing it, so the layout can be checked.
    /// </summary>
    /// <param name="tag">The tag to render.</param>
    /// <param name="dotsPerInch">The resolution to render at.</param>
    /// <returns>The rendered label.</returns>
    public Bitmap RenderReceivingLabel(Model_ReceivingLabelContent tag, float dotsPerInch = 150f);

    /// <summary>
    /// Renders one rack label to an image without printing it, for the page's selected-row thumbnail.
    /// </summary>
    /// <param name="location">The canonical rack location to render.</param>
    /// <param name="dotsPerInch">The resolution to render at.</param>
    /// <returns>The rendered label.</returns>
    public Bitmap RenderRackLabel(string location, float dotsPerInch = 150f);

    /// <summary>
    /// Renders one home location label to an image without printing it, for the page's selected-row
    /// thumbnail.
    /// </summary>
    /// <param name="partNumber">The part number the label prints.</param>
    /// <param name="location">The canonical home location the label prints.</param>
    /// <param name="dotsPerInch">The resolution to render at.</param>
    /// <returns>The rendered label.</returns>
    public Bitmap RenderHomeLocationLabel(
        string partNumber,
        string location,
        float dotsPerInch = 150f
    );

    /// <summary>
    /// Renders one die location label to an image without printing it, for the page's selected-row
    /// thumbnail.
    /// </summary>
    /// <param name="content">The die location label to render.</param>
    /// <param name="dotsPerInch">The resolution to render at.</param>
    /// <returns>The rendered label.</returns>
    public Bitmap RenderDieLocationLabel(Model_DieLocationLabel content, float dotsPerInch = 150f);

    /// <summary>
    /// Renders one message label to an image without printing it, for the dialog's live preview.
    /// </summary>
    /// <param name="content">The message label to render.</param>
    /// <param name="dotsPerInch">The resolution to render at.</param>
    /// <returns>The rendered label.</returns>
    public Bitmap RenderMessageLabel(Model_MessageLabelContent content, float dotsPerInch = 150f);

    /// <summary>
    /// Repeats the job that was previewed last, from the snapshot the service kept, so <c>Print again</c>
    /// sends exactly the tags and setup of that job instead of reading a queue that may have moved on
    /// (FR-057, FR-058).
    /// </summary>
    /// <param name="ownerHandle">The window the preview belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="cancellationToken">Abandons the preparation, and with it the job, when cancelled.</param>
    /// <returns>The job's result; a refused job names the reason and sent nothing.</returns>
    public Task<Model_PrintJobResult> PrintRetainedJobAsync(
        IntPtr ownerHandle,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// The printers installed on this machine, for a caller that lets the operator choose one.
    /// </summary>
    /// <returns>The printer names.</returns>
    public IReadOnlyList<string> GetInstalledPrinters();
}
