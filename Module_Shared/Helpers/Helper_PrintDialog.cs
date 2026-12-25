using System;
using System.Linq;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// The print dialog a screen opens when Print is clicked, seeded with the settings that output was last
/// set up with.
/// </summary>
/// <remarks>
/// The dialog is the printer's own, so it starts on the tray, media, duplex and quality this output was
/// last set up for, and the operator can change any of them — or pick another printer — without leaving
/// the screen. Whatever comes back is kept with this output and re-applied to later jobs; the printer's
/// stored defaults are never written, so a choice made here cannot leak into another program.
/// </remarks>
public static class Helper_PrintDialog
{
    /// <summary>
    /// Shows the dialog for this output.
    /// </summary>
    /// <param name="ownerHandle">The window the dialog belongs to; <see cref="IntPtr.Zero"/> for none.</param>
    /// <param name="setup">The setup the dialog opens on.</param>
    /// <returns>The choice, or <c>null</c> when the operator cancelled or no printer is installed.</returns>
    public static Model_PrintDialogChoice? Show(IntPtr ownerHandle, Model_PrintSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        if (!AnyPrinterInstalled())
        {
            return null;
        }

        var printerSettings = new System.Drawing.Printing.PrinterSettings();

        if (!string.IsNullOrWhiteSpace(setup.PrinterName))
        {
            printerSettings.PrinterName = setup.PrinterName.Trim();
        }

        if (!printerSettings.IsValid)
        {
            return null;
        }

        // The dialog opens on this output's own settings, not on whatever the printer last printed.
        Helper_PrinterDevMode.TryApply(printerSettings, setup.GetDevMode());

        // The saved driver block carries whatever tray it was captured with; the tray chosen later in
        // this application outranks the block and is what the dialog opens on.
        if (!string.IsNullOrWhiteSpace(setup.PaperSourceName))
        {
            var source = Helper_PrinterMediaMatch.FindSource(
                printerSettings.PaperSources.Cast<System.Drawing.Printing.PaperSource>(),
                setup
            );

            if (source is not null)
            {
                printerSettings.DefaultPageSettings.PaperSource = source;
            }
        }

        if (setup.PaperTypeRawKind > 0)
        {
            Helper_PrinterDevMode.TrySetMediaType(printerSettings, setup.PaperTypeRawKind);
        }

        printerSettings.Copies = (short)setup.ResolveCopies();

        using var dialog = new System.Windows.Forms.PrintDialog
        {
            PrinterSettings = printerSettings,
            UseEXDialog = true,
            AllowCurrentPage = false,
            AllowSelection = false,
            AllowPrintToFile = false,

            // Every page the job builds is printed, so a page range has nothing to choose between.
            AllowSomePages = false,
            ShowHelp = false,
            ShowNetwork = true,
        };

        var owner = ownerHandle == IntPtr.Zero ? null : new Win32Window(ownerHandle);
        var result = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);

        if (result != System.Windows.Forms.DialogResult.OK)
        {
            return null;
        }

        var chosen = dialog.PrinterSettings;
        var page = chosen.DefaultPageSettings;

        return new Model_PrintDialogChoice(
            chosen.PrinterName ?? string.Empty,
            Helper_PrinterDevMode.ReadDevMode(chosen),
            Math.Clamp((int)chosen.Copies, 1, Model_PrintSetup.MaximumCopies),
            page.PaperSize?.PaperName ?? string.Empty,
            page.PaperSource?.SourceName ?? string.Empty,
            page.Landscape
        );
    }

    private static bool AnyPrinterInstalled()
    {
        try
        {
            return System.Drawing.Printing.PrinterSettings
                .InstalledPrinters.Cast<string>()
                .Any(name => !string.IsNullOrWhiteSpace(name));
        }
        catch (Exception ex)
            when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // A print spooler that is stopped reports no printers rather than a list.
            return false;
        }
    }

    private sealed class Win32Window : System.Windows.Forms.IWin32Window
    {
        public Win32Window(IntPtr handle)
        {
            Handle = handle;
        }

        public IntPtr Handle { get; }
    }
}
