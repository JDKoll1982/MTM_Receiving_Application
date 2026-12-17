using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Settings;

/// <summary>
/// The one definition of what a print type is, read by every print surface, the Printing settings page
/// and the tests. A surface that names a key which is not here is a defect, so nothing falls back to a
/// guessed default.
/// </summary>
public static class PrintTypeCatalog
{
    /// <summary>The key for the normal label stock, printed landscape.</summary>
    public const string NormalLabelsKey = "normal-labels";

    /// <summary>The key for the Zebra mini labels, which never use a tray.</summary>
    public const string MiniLabelsKey = "mini-labels";

    /// <summary>The key for the 6 x 4 inch rack location labels.</summary>
    public const string RackLabelsKey = "rack-labels";

    /// <summary>The key for ordinary paper documents, printed portrait.</summary>
    public const string NormalPrintPaperKey = "normal-print-paper";

    /// <summary>Every print type the application prints.</summary>
    public static IReadOnlyList<Model_PrintTypeDefinition> All { get; } =
        new List<Model_PrintTypeDefinition>
        {
            new()
            {
                Key = NormalLabelsKey,
                DisplayName = "normal labels",
                Shape = Enum_PrintTypeShape.Label,
                DefaultPaperName = "Letter",
                DefaultLandscape = true,
                UsesTray = true,
                OffersColour = true,
            },
            new()
            {
                Key = MiniLabelsKey,
                DisplayName = "mini labels",
                Shape = Enum_PrintTypeShape.Label,

                // The Zebra's own stock is the only media it has, so nothing is named and a saved tray
                // is ignored rather than checked (FR-035).
                DefaultPaperName = string.Empty,
                DefaultLandscape = false,
                UsesTray = false,
                OffersColour = true,
            },
            new()
            {
                Key = RackLabelsKey,
                DisplayName = "rack labels",
                Shape = Enum_PrintTypeShape.Label,
                DefaultPaperName = string.Empty,
                DefaultLandscape = false,
                UsesTray = false,
                OffersColour = true,
            },
            new()
            {
                Key = NormalPrintPaperKey,
                DisplayName = "normal print paper",
                Shape = Enum_PrintTypeShape.Table,
                DefaultPaperName = "Letter",
                DefaultLandscape = false,
                UsesTray = true,
                OffersColour = true,
            },
        }.AsReadOnly();

    /// <summary>Reads one print type by its stable key.</summary>
    /// <param name="printTypeKey">The key the surface names.</param>
    /// <returns>The catalogue entry.</returns>
    /// <exception cref="ArgumentException">The key is not a print type this application prints.</exception>
    public static Model_PrintTypeDefinition Get(string printTypeKey)
    {
        if (TryGet(printTypeKey, out var definition))
        {
            return definition;
        }

        throw new ArgumentException(
            $"'{printTypeKey}' is not a print type this application prints.",
            nameof(printTypeKey)
        );
    }

    /// <summary>Reads one print type by its stable key without throwing.</summary>
    /// <param name="printTypeKey">The key to look for.</param>
    /// <param name="definition">The catalogue entry, or <c>null</c> when the key is unknown.</param>
    /// <returns><c>true</c> when the key names a print type.</returns>
    public static bool TryGet(
        string printTypeKey,
        [NotNullWhen(true)] out Model_PrintTypeDefinition? definition
    )
    {
        definition = null;

        if (string.IsNullOrWhiteSpace(printTypeKey))
        {
            return false;
        }

        foreach (var candidate in All)
        {
            if (string.Equals(candidate.Key, printTypeKey, StringComparison.Ordinal))
            {
                definition = candidate;
                return true;
            }
        }

        return false;
    }
}
