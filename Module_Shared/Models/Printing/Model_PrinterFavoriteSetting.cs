using System;
using System.Linq;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One Favorite Setting a printer driver offers, together with the settings it stands for.
/// </summary>
/// <param name="Name">The Favorite Setting name the driver lists.</param>
/// <param name="Comment">The driver's description of the favorite, for example its tray, paper type and orientation.</param>
/// <param name="Orientation">The favorite's DEVMODE orientation (1 portrait, 2 landscape), when it names one.</param>
/// <param name="PaperSize">The favorite's paper-size number, when it names one.</param>
/// <param name="PaperSource">The favorite's paper-source (tray) number, when it names one.</param>
/// <param name="MediaType">The favorite's media-type number, when it names one.</param>
/// <param name="Duplex">The favorite's duplex setting, when it names one.</param>
public sealed record Model_PrinterFavoriteSetting(
    string Name,
    string Comment = "",
    short? Orientation = null,
    short? PaperSize = null,
    short? PaperSource = null,
    uint? MediaType = null,
    short? Duplex = null
)
{
    /// <summary>The name the driver gives the entry that uses the printer's own defaults.</summary>
    public const string DefaultSettingName = "Default Setting";

    /// <summary>The entry every printer offers for its own defaults.</summary>
    public static Model_PrinterFavoriteSetting Default { get; } =
        new(DefaultSettingName) { IsDefault = true };

    /// <summary>True when this entry means the printer's own defaults.</summary>
    public bool IsDefault { get; init; }

    /// <summary>The favorite's comment on one line, or empty when the driver gave none.</summary>
    public string Summary =>
        string.Join(
            " · ",
            (Comment ?? string.Empty)
                .Replace("\\r\\n", "\n", StringComparison.Ordinal)
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Replace('\r', '\n')
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(part => part.Length > 0)
        );
}
