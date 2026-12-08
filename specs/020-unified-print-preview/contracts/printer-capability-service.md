# Contract: printer capability service

`IService_SharedPrinterCapabilities`, in `Module_Shared/Contracts`, implemented by `Service_SharedPrinterCapabilities`. One owner for printer discovery, validity, offered media, saved-selection resolution and applying a setup to one job (FR-061).

## Shape

```csharp
public interface IService_SharedPrinterCapabilities
{
    IReadOnlyList<string> GetInstalledPrinters();
    string? GetDefaultPrinter();
    Model_PrinterCapabilities GetCapabilities(string printerName);
    Model_PrintResolution Resolve(string printTypeKey, Model_PrintSetup setup);
    bool ApplyToJob(System.Drawing.Printing.PrintDocument document, Model_PrintSetup setup);
}
```

The DEVMODE interop is `Helper_PrinterDevMode`, reused, not duplicated: `TryApply` and `ReadDevMode` stay the only place that talks to `DocumentProperties` and the `DEVMODE` structure.

## What the service decides

- **Discovery.** Installed printer names and the machine default, for the preview's printer list and the `Printing` page.
- **Validity.** Whether a saved printer still exists, through `PrinterSettings.IsValid` (FR-006, FR-062).
- **Offered media.** The paper sizes and paper sources a printer reports, which is the only authority on whether a saved paper or tray is usable.
- **Resolution.** `Resolve` answers whether the saved setup applies to the printer as it is now, and names every setting that does not. A print type whose `UsesTray` is false never resolves a tray.
- **Application.** `ApplyToJob` sets the printer, copies, paper, orientation and the DEVMODE block on the job's own settings and nothing else, so the printer's saved defaults are untouched (FR-040).

## Whole or nothing

A setup applies whole or not at all (FR-063). When the printer is missing, the DEVMODE block no longer applies, the paper or tray is not offered, or the orientation is unsupported, the resolution reports failure with the failing settings named, the saved values are kept as a recoverable backup, and the operator is offered `Reconfigure` or `Use printer defaults` (FR-062). No other printer is chosen on the operator's behalf, ever.

One inherited trap is closed here: the current code skips paper selection entirely when a DEVMODE block exists, so a stale paper name can survive inside a saved setup. The service checks the saved paper and tray against the offered media every time and reports a mismatch rather than letting the DEVMODE win silently.

## What the tests code against

A saved printer that no longer exists resolving as not applicable with the printer named; a saved tray absent from the printer's sources failing the resolution; `mini-labels` resolving without a tray even from a setup that carries one; a DEVMODE that fails to apply failing the whole resolution; the default printer being selected when no setup exists (FR-006 edge case).
