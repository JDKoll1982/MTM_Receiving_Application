using System;
using System.Text.Json;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// How one printed output on this machine is set up: which printer it goes to, which way round the
/// media goes, which paper and tray, and how many copies.
/// </summary>
/// <remarks>
/// One of these is kept per print type — normal labels, mini labels, normal print paper — and per
/// operator, so the receiving tag and the mini receiving tag can be sent to different printers or
/// different trays by the same person. The values describe a printer, so they are only ever applied to a
/// job; the printer's own saved defaults are never written.
/// </remarks>
public sealed class Model_PrintSetup
{
    /// <summary>The short edge of a US Letter sheet, in inches.</summary>
    public const float DefaultPaperWidthInches = 8.5f;

    /// <summary>The long edge of a US Letter sheet, in inches.</summary>
    public const float DefaultPaperHeightInches = 11f;

    /// <summary>One copy unless the operator asks for more.</summary>
    public const int DefaultCopies = 1;

    /// <summary>The most copies a single run will ask for.</summary>
    public const int MaximumCopies = 50;

    /// <summary>The printer this output was last sent to.</summary>
    public string PrinterName { get; set; } = string.Empty;

    /// <summary>True to lay the media out a quarter turn.</summary>
    public bool Landscape { get; set; } = true;

    /// <summary>Whether the job prints in greyscale rather than colour.</summary>
    public bool Grayscale { get; set; }

    /// <summary>The paper name as the driver reported it, so a familiar label can be shown back.</summary>
    public string PaperName { get; set; } = "Letter";

    /// <summary>The paper's short edge, in inches, as the driver reports it.</summary>
    public float PaperWidthInches { get; set; } = DefaultPaperWidthInches;

    /// <summary>The paper's long edge, in inches, as the driver reports it.</summary>
    public float PaperHeightInches { get; set; } = DefaultPaperHeightInches;

    /// <summary>The tray this output feeds from, as the driver names it.</summary>
    public string PaperSourceName { get; set; } = string.Empty;

    /// <summary>The driver's number for <see cref="PaperSourceName"/>, or 0 when no tray is named.</summary>
    public short PaperSourceRawKind { get; set; }

    /// <summary>The paper type as the driver reports it, such as "Thick 3", or empty for the printer's own.</summary>
    public string PaperTypeName { get; set; } = string.Empty;

    /// <summary>The driver's <c>dmMediaType</c> value for <see cref="PaperTypeName"/>, or 0 when none is named.</summary>
    public uint PaperTypeRawKind { get; set; }

    /// <summary>How many times the output is repeated.</summary>
    public int Copies { get; set; } = DefaultCopies;

    /// <summary>
    /// The printer's own settings for this output — tray, media, duplex, quality — as a <c>DEVMODE</c>
    /// block, base64 encoded, or empty when the printer's defaults are used.
    /// </summary>
    public string DevModeBase64 { get; set; } = string.Empty;

    /// <summary>
    /// When this setup was last saved, as UTC, or <c>null</c> when nothing has been saved yet. Written
    /// on every save, so a newer value wins when two stores are merged.
    /// </summary>
    public DateTimeOffset? SavedAt { get; set; }

    /// <summary>Whether anything has been saved for this output yet.</summary>
    public bool HasStoredSetup =>
        !string.IsNullOrWhiteSpace(PrinterName) || !string.IsNullOrWhiteSpace(DevModeBase64);

    /// <summary>The saved driver settings, or <c>null</c> when this output uses the printer's own.</summary>
    public byte[]? GetDevMode()
    {
        if (string.IsNullOrWhiteSpace(DevModeBase64))
        {
            return null;
        }

        try
        {
            return Convert.FromBase64String(DevModeBase64);
        }
        catch (FormatException)
        {
            // A stored block that is no longer readable is treated as no block at all.
            DevModeBase64 = string.Empty;
            return null;
        }
    }

    /// <summary>Keeps a driver settings block, or clears it when given nothing.</summary>
    public void SetDevMode(byte[]? devMode) =>
        DevModeBase64 = devMode is { Length: > 0 } ? Convert.ToBase64String(devMode) : string.Empty;

    /// <summary>The copies to ask the printer for, held to the range the screen allows.</summary>
    public int ResolveCopies() => Math.Clamp(Copies, 1, MaximumCopies);

    /// <summary>
    /// The page as the printer will lay it out, in inches. The media is described by its short and long
    /// edges, and a landscape setting turns it a quarter turn.
    /// </summary>
    /// <returns>The page width and height in inches.</returns>
    public (float Width, float Height) ResolvePageSize()
    {
        var shortEdge = Math.Min(PaperWidthInches, PaperHeightInches);
        var longEdge = Math.Max(PaperWidthInches, PaperHeightInches);

        if (shortEdge <= 0f || longEdge <= 0f)
        {
            shortEdge = DefaultPaperWidthInches;
            longEdge = DefaultPaperHeightInches;
        }

        return Landscape ? (longEdge, shortEdge) : (shortEdge, longEdge);
    }

    /// <summary>A plain reading of the setup, so a screen can show it without being opened.</summary>
    /// <returns>The page, its orientation and its tray.</returns>
    public string Describe()
    {
        var page = ResolvePageSize();
        var paperType = string.IsNullOrWhiteSpace(PaperTypeName) ? string.Empty : $" · {PaperTypeName}";
        var tray = string.IsNullOrWhiteSpace(PaperSourceName) ? string.Empty : $" · {PaperSourceName}";

        return $"{PaperName} · {(Landscape ? "Landscape" : "Portrait")} · "
            + $"{page.Width:0.##}\" x {page.Height:0.##}\"{paperType}{tray}";
    }

    /// <summary>Takes a copy, so a caller cannot change the setup another screen is holding.</summary>
    /// <returns>A copy of this setup.</returns>
    public Model_PrintSetup Clone() => (Model_PrintSetup)MemberwiseClone();

    /// <summary>Reads a setup back from the text a settings store holds.</summary>
    /// <param name="json">The stored text, or <c>null</c> when nothing was saved.</param>
    /// <returns>The setup, or a fresh default when the text is missing or unreadable.</returns>
    public static Model_PrintSetup FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Model_PrintSetup();
        }

        try
        {
            return JsonSerializer.Deserialize<Model_PrintSetup>(json) ?? new Model_PrintSetup();
        }
        catch (JsonException)
        {
            // A hand-edited or half-written row is treated as no setup rather than failing the print.
            return new Model_PrintSetup();
        }
    }

    /// <summary>Writes the setup as the text a settings store keeps.</summary>
    /// <returns>The setup as JSON.</returns>
    public string ToJson() => JsonSerializer.Serialize(this);
}
