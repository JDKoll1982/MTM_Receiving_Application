using System.Collections.Generic;
using System.Drawing.Printing;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// The one owner of printer discovery, Favorite Setting discovery, validity and applying a setup to one
/// job.
/// </summary>
public interface IService_SharedPrinterCapabilities
{
    /// <summary>The printers installed on this machine.</summary>
    /// <returns>The installable printer names, in the order the driver reports them.</returns>
    IReadOnlyList<string> GetInstalledPrinters();

    /// <summary>The machine's default printer, or <c>null</c> when it has none.</summary>
    /// <returns>The default printer's name, or <c>null</c>.</returns>
    string? GetDefaultPrinter();

    /// <summary>Reads what a printer reports about itself: validity and the printable area.</summary>
    /// <param name="printerName">The printer to ask.</param>
    /// <returns>What the printer offered; an unknown printer reports itself invalid.</returns>
    Model_PrinterCapabilities GetCapabilities(string printerName);

    /// <summary>Reads the Favorite Settings the printer driver offers for one queue.</summary>
    /// <param name="printerName">The installed printer name.</param>
    /// <returns>The favorites with Default Setting first; never empty.</returns>
    IReadOnlyList<Model_PrinterFavoriteSetting> GetFavoriteSettings(string printerName);

    /// <summary>
    /// Answers whether a saved setup still applies to its printer and names every setting that does not.
    /// </summary>
    /// <param name="printTypeKey">The print type's stable key.</param>
    /// <param name="setup">The saved setup.</param>
    /// <returns>What the resolution concluded.</returns>
    Model_PrintResolution Resolve(string printTypeKey, Model_PrintSetup setup);

    /// <summary>
    /// Applies a setup to one job's own settings and nothing else, so the printer's saved defaults are
    /// never written.
    /// </summary>
    /// <param name="document">The document about to be printed.</param>
    /// <param name="setup">The setup to apply.</param>
    /// <returns><c>true</c> when the printer can take the job; <c>false</c> when it cannot prepare it.</returns>
    bool ApplyToJob(PrintDocument document, Model_PrintSetup setup);
}