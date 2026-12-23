using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.Text;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Finds the paper and the tray a saved setup names among what a printer actually offers.
/// </summary>
/// <remarks>
/// A driver rarely spells media the way a person does: the same Letter sheet arrives as "Letter" on one
/// driver and "8 1/2x11" on another, and a tray is "Tray1" or "Tray 1" depending on who wrote it. A setup is
/// matched as written, then as the standard size the name refers to, then by the page dimensions it carries,
/// so a saved choice is honoured rather than being refused as unavailable.
/// </remarks>
public static class Helper_PrinterMediaMatch
{
    /// <summary>
    /// Hundredths of an inch, as a driver reports page sizes. A sixteenth of an inch absorbs the rounding a
    /// driver applies, while still keeping A4 (8.27" x 11.69") apart from Letter (8.5" x 11").
    /// </summary>
    private const int SizeToleranceHundredths = 6;

    /// <summary>
    /// The paper a setup names, or <c>null</c> when the printer offers nothing that fits it.
    /// </summary>
    /// <param name="offered">The paper sizes the printer reports.</param>
    /// <param name="setup">The setup naming the paper and the page it describes.</param>
    /// <returns>The printer's own paper, or <c>null</c>.</returns>
    public static PaperSize? FindPaper(IEnumerable<PaperSize> offered, Model_PrintSetup setup)
    {
        ArgumentNullException.ThrowIfNull(offered);
        ArgumentNullException.ThrowIfNull(setup);

        var wanted = setup.PaperName;

        if (!string.IsNullOrWhiteSpace(wanted))
        {
            foreach (var candidate in offered)
            {
                if (NameMatches(candidate.PaperName, wanted))
                {
                    return candidate;
                }
            }

            var kind = KindFor(wanted);

            if (kind is not null)
            {
                foreach (var candidate in offered)
                {
                    if (candidate.Kind == kind)
                    {
                        return candidate;
                    }
                }
            }
        }

        return FindBySize(offered, setup);
    }

    /// <summary>
    /// The paper type a setup names, by its name or by the driver's own <c>dmMediaType</c> value, or
    /// <c>null</c> when the printer offers neither.
    /// </summary>
    /// <param name="offered">The paper types the printer reports.</param>
    /// <param name="setup">The setup naming the paper type.</param>
    /// <returns>The printer's own paper type, or <c>null</c>.</returns>
    public static Model_PrinterPaperType? FindPaperType(
        IEnumerable<Model_PrinterPaperType> offered,
        Model_PrintSetup setup
    )
    {
        ArgumentNullException.ThrowIfNull(offered);
        ArgumentNullException.ThrowIfNull(setup);

        var wanted = setup.PaperTypeName;

        if (!string.IsNullOrWhiteSpace(wanted))
        {
            foreach (var candidate in offered)
            {
                if (NameMatches(candidate.Name, wanted))
                {
                    return candidate;
                }
            }
        }

        if (setup.PaperTypeRawKind > 0)
        {
            foreach (var candidate in offered)
            {
                if (candidate.RawKind == setup.PaperTypeRawKind)
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The tray a setup names, by its name or by the driver's own number for it, or <c>null</c> when the
    /// printer offers neither.
    /// </summary>
    /// <param name="offered">The paper sources the printer reports.</param>
    /// <param name="setup">The setup naming the tray.</param>
    /// <returns>The printer's own tray, or <c>null</c>.</returns>
    public static PaperSource? FindSource(IEnumerable<PaperSource> offered, Model_PrintSetup setup)
    {
        ArgumentNullException.ThrowIfNull(offered);
        ArgumentNullException.ThrowIfNull(setup);

        var wanted = setup.PaperSourceName;

        if (!string.IsNullOrWhiteSpace(wanted))
        {
            foreach (var candidate in offered)
            {
                if (NameMatches(candidate.SourceName, wanted))
                {
                    return candidate;
                }
            }
        }

        if (setup.PaperSourceRawKind > 0)
        {
            foreach (var candidate in offered)
            {
                if ((short)candidate.Kind == setup.PaperSourceRawKind)
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    /// <summary>The paper the printer offers whose dimensions are the page the setup describes.</summary>
    private static PaperSize? FindBySize(IEnumerable<PaperSize> offered, Model_PrintSetup setup)
    {
        var width = (int)Math.Round(setup.PaperWidthInches * 100f);
        var height = (int)Math.Round(setup.PaperHeightInches * 100f);

        if (width <= 0 || height <= 0)
        {
            return null;
        }

        foreach (var candidate in offered)
        {
            // Drivers pad their list with unnamed, zero-sized entries; those are not a paper.
            if (string.IsNullOrWhiteSpace(candidate.PaperName))
            {
                continue;
            }

            if (SameSize(candidate.Width, candidate.Height, width, height))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool SameSize(int width, int height, int wantedWidth, int wantedHeight)
    {
        var asNamed =
            Math.Abs(width - wantedWidth) <= SizeToleranceHundredths
            && Math.Abs(height - wantedHeight) <= SizeToleranceHundredths;

        var rotated =
            Math.Abs(width - wantedHeight) <= SizeToleranceHundredths
            && Math.Abs(height - wantedWidth) <= SizeToleranceHundredths;

        return asNamed || rotated;
    }

    /// <summary>
    /// Whether two names from a driver mean the same thing: the same words, or the same words once spacing
    /// and punctuation are ignored.
    /// </summary>
    private static bool NameMatches(string? candidate, string? wanted)
    {
        if (string.IsNullOrWhiteSpace(candidate) || string.IsNullOrWhiteSpace(wanted))
        {
            return false;
        }

        if (string.Equals(candidate.Trim(), wanted.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(Compact(candidate), Compact(wanted), StringComparison.OrdinalIgnoreCase);
    }

    private static string Compact(string name)
    {
        var compact = new StringBuilder(name.Length);

        foreach (var character in name)
        {
            if (!char.IsWhiteSpace(character) && character is not ('.' or '-' or '_'))
            {
                compact.Append(character);
            }
        }

        return compact.ToString();
    }

    /// <summary>
    /// The standard paper a name refers to, when the name is one every driver knows: "Letter" is
    /// <see cref="PaperKind.Letter"/> whatever the driver calls it.
    /// </summary>
    private static PaperKind? KindFor(string paperName)
    {
        var compact = paperName.Trim();

        // A name that starts with a digit ("8 1/2x11") is a measurement, never a PaperKind name.
        if (compact.Length == 0 || char.IsDigit(compact[0]))
        {
            return null;
        }

        return Enum.TryParse<PaperKind>(compact.Replace(" ", string.Empty), true, out var kind)
            && kind != PaperKind.Custom
            ? kind
            : null;
    }
}
