using System;
using System.Text.Json;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// How one printed output is set up: the printer it goes to and that printer's Favorite Setting.
/// </summary>
/// <remarks>
/// Only the printer and the favorite are kept. The driver's Favorite Setting carries the tray, paper
/// type, orientation and every other device choice, so the application never has to parse or repeat
/// those driver settings. One setup is kept per print type and operator.
/// </remarks>
public sealed class Model_PrintSetup
{
    /// <summary>One copy unless a caller asks for more.</summary>
    public const int DefaultCopies = 1;

    /// <summary>The most copies a single run will ask for.</summary>
    public const int MaximumCopies = 50;

    /// <summary>The printer this output is sent to.</summary>
    public string PrinterName { get; set; } = string.Empty;

    /// <summary>The printer driver's Favorite Setting to apply, or Default Setting for its own defaults.</summary>
    public string FavoriteSettingName { get; set; } =
        Model_PrinterFavoriteSetting.DefaultSettingName;

    /// <summary>How many times the output is repeated.</summary>
    public int Copies { get; set; } = DefaultCopies;

    /// <summary>
    /// When this setup was last saved, as UTC, or <c>null</c> when nothing has been saved yet. Written
    /// on every save, so a newer value wins when two stores are merged.
    /// </summary>
    public DateTimeOffset? SavedAt { get; set; }

    /// <summary>Whether a printer has been saved for this output.</summary>
    public bool HasStoredSetup => !string.IsNullOrWhiteSpace(PrinterName);

    /// <summary>The copies to ask the printer for, held to the range the application allows.</summary>
    public int ResolveCopies() => Math.Clamp(Copies, 1, MaximumCopies);

    /// <summary>A plain reading of the setup for a screen that shows it without opening the driver.</summary>
    public string Describe() =>
        $"{PrinterName} · {FavoriteSettingName}";

    /// <summary>Takes a copy, so a caller cannot change the setup another screen is holding.</summary>
    public Model_PrintSetup Clone() => (Model_PrintSetup)MemberwiseClone();

    /// <summary>Reads a setup back from the text a settings store holds.</summary>
    public static Model_PrintSetup FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Model_PrintSetup();
        }

        try
        {
            var setup = JsonSerializer.Deserialize<Model_PrintSetup>(json) ?? new Model_PrintSetup();

            if (string.IsNullOrWhiteSpace(setup.FavoriteSettingName))
            {
                setup.FavoriteSettingName = Model_PrinterFavoriteSetting.DefaultSettingName;
            }

            return setup;
        }
        catch (JsonException)
        {
            return new Model_PrintSetup();
        }
    }

    /// <summary>Writes the setup as the text a settings store keeps.</summary>
    public string ToJson() => JsonSerializer.Serialize(this);
}