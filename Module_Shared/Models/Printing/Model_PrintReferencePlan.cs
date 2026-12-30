using System.Collections.Generic;
using System.Drawing;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>Which kind of reference-book sheet a planned page is.</summary>
public enum Enum_PrintReferencePageKind
{
    /// <summary>The branded cover sheet.</summary>
    Cover = 0,

    /// <summary>A table-of-contents sheet.</summary>
    Contents = 1,

    /// <summary>A section sheet holding one or more part cards.</summary>
    Section = 2,
}

/// <summary>The drawing primitive a planned reference-book element describes.</summary>
public enum Enum_PrintReferenceElementKind
{
    /// <summary>A filled and/or stroked rectangle.</summary>
    Rectangle = 0,

    /// <summary>A straight rule from the frame's left/top corner to its right/bottom corner.</summary>
    Line = 1,

    /// <summary>Measured text line runs, drawn top to bottom inside the frame.</summary>
    Text = 2,

    /// <summary>A photo or logo contained proportionally inside the frame.</summary>
    Image = 3,
}

/// <summary>Horizontal alignment of a text element inside its frame.</summary>
public enum Enum_PrintReferenceTextAlign
{
    /// <summary>Text starts at the frame's left edge.</summary>
    Left = 0,

    /// <summary>Text is centred in the frame.</summary>
    Center = 1,

    /// <summary>Text ends at the frame's right edge.</summary>
    Right = 2,
}

/// <summary>
/// One reference-book page ready to draw. The planner owns every line break, font size and millimetre
/// frame; the drawer only paints these elements.
/// </summary>
/// <param name="Kind">Whether this is the cover, a contents page or a section page.</param>
/// <param name="PageNumber">The physical one-based page number.</param>
/// <param name="PageCount">The logical document page count.</param>
/// <param name="Elements">The elements in drawing order.</param>
public sealed record Model_PrintReferencePage(
    Enum_PrintReferencePageKind Kind,
    int PageNumber,
    int PageCount,
    IReadOnlyList<Model_PrintReferenceElement> Elements
);

/// <summary>One planned drawing primitive on a reference-book page.</summary>
/// <param name="Kind">Which primitive it is.</param>
/// <param name="Bounds">The frame in millimetres from the page's top-left corner.</param>
/// <param name="Lines">Text lines for a text element; breaks are already measured.</param>
/// <param name="FontSizePt">Text size in points.</param>
/// <param name="Bold">True for bold text.</param>
/// <param name="ColorHex">Text colour as a print-palette hex value.</param>
/// <param name="FillHex">Rectangle fill colour as a print-palette hex value.</param>
/// <param name="StrokeHex">Rectangle or line stroke colour as a print-palette hex value.</param>
/// <param name="StrokeWidthMm">Stroke width in millimetres.</param>
/// <param name="Align">Horizontal text alignment.</param>
/// <param name="LineHeightMm">The line-box height for each text line.</param>
/// <param name="Image">Image bytes for an image element.</param>
public sealed record Model_PrintReferenceElement(
    Enum_PrintReferenceElementKind Kind,
    RectangleF Bounds,
    IReadOnlyList<string>? Lines = null,
    float FontSizePt = 0f,
    bool Bold = false,
    string? ColorHex = null,
    string? FillHex = null,
    string? StrokeHex = null,
    float StrokeWidthMm = 0f,
    Enum_PrintReferenceTextAlign Align = Enum_PrintReferenceTextAlign.Left,
    float LineHeightMm = 0f,
    byte[]? Image = null
);
