using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_LabelPrinting.Contracts;

/// <summary>
/// Keeps one output's print setup — printer, media, tray and copies — for the operator using the
/// machine and for the label being printed.
/// </summary>
/// <remarks>
/// The setup is stored per label and per operator, so the receiving tag and the mini receiving tag can
/// each be sent to their own printer or tray by the same person. Nothing here changes a printer's own
/// defaults: the saved values are applied to a single job.
/// </remarks>
public interface IService_LabelPrintSettings
{
    /// <summary>
    /// The saved setup for one label, or a default setup when nothing has been stored yet.
    /// </summary>
    /// <param name="labelKey">The label's stable key, such as <c>Receiving</c>.</param>
    /// <returns>The setup to open the print screen on.</returns>
    public Task<Model_PrintSetup> GetAsync(string labelKey);

    /// <summary>
    /// Keeps the setup the operator printed with, replacing whatever was stored for that label.
    /// </summary>
    /// <param name="labelKey">The label's stable key, such as <c>Receiving</c>.</param>
    /// <param name="setup">The setup to remember.</param>
    /// <returns>The outcome, with the reason when the setup could not be stored.</returns>
    public Task<Module_Core.Models.Core.Model_Dao_Result> SaveAsync(
        string labelKey,
        Model_PrintSetup setup
    );
}
