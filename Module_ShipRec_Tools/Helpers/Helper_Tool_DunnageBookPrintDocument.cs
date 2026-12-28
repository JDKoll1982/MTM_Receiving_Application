using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;

/// <summary>
/// Builds the dunnage book as an immutable reference-book document snapshot. Layout and physical page
/// numbering belong to the shared renderer, which can only know them once the printer's printable area is
/// known.
/// </summary>
public static class Helper_Tool_DunnageBookPrintDocument
{
    /// <summary>
    /// Builds the book's document.
    /// </summary>
    /// <param name="sections">The selected nonempty sections, in the order they print.</param>
    /// <param name="config">The cover title and whether the cover and contents are printed.</param>
    /// <param name="logo">The cover logo's bytes, when there is one.</param>
    /// <param name="fallbackPhoto">The photo bytes drawn for a part that has none of its own.</param>
    /// <param name="photoReader">
    /// How to read a part's photo from the path it names, so the caller's image-root policy stays with the
    /// caller.
    /// </param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument Create(
        IReadOnlyList<(string TypeName, IReadOnlyList<Model_Tool_DunnageBook_Entry> Entries)> sections,
        Model_Tool_DunnageBook_Config config,
        byte[]? logo,
        byte[]? fallbackPhoto,
        Func<string?, byte[]?>? photoReader = null
    )
    {
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(config);

        var title = string.IsNullOrWhiteSpace(config.CoverTitle)
            ? Model_Tool_DunnageBook_Config.DefaultCoverTitle
            : config.CoverTitle.Trim();

        var bookSections = sections
            .Select(section => new Model_PrintReferenceSection(
                section.TypeName,
                section
                    .Entries.Select(entry => new Model_PrintReferenceCard(
                        entry.PartId,
                        entry.HomeLocation,
                        entry.QuantityType,
                        entry
                            .CustomFieldValues.Select(value => new Model_PrintReferenceField(
                                value.Label,
                                value.Value
                            ))
                            .ToList(),
                        photoReader?.Invoke(entry.ImagePath),
                        !string.IsNullOrWhiteSpace(entry.ImagePath)
                    ))
                    .ToList()
            ))
            .ToList();

        var book = new Model_PrintReferenceBook(
            title,
            DateTime.Now.ToString("MMMM d, yyyy"),
            Environment.UserName,
            config.IncludeCoverPage,
            config.IncludeTableOfContents,
            logo,
            fallbackPhoto,
            bookSections
        );

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            title,
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: (Model_PrintBlock[])[new Model_PrintBlock(Enum_PrintBlockKind.ReferenceBook, ReferenceBook: book)]
        );
    }
}
