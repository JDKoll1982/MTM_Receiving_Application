using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Settings;

/// <summary>
/// The one table of pre-print rules, one entry per print type, applied by
/// <c>Service_SharedPrintJobValidator</c>. Nothing else carries a copy of these rules, so a surface
/// cannot refuse a job for a reason another surface allows (FR-064, FR-065).
/// </summary>
/// <remarks>
/// Optional label fields are never refused: a tag without a description, vendor, PO number, lot number,
/// scrap type, lot mark or user variable prints the rest of itself and is still a valid tag. The checks
/// here are the ones that would spend paper on something wrong.
/// </remarks>
public static class PrintValidationRules
{
    /// <summary>The most copies one run asks for, matching the catalogue and the screen.</summary>
    public const int MaximumCopies = 50;

    /// <summary>
    /// One value every tag must carry: the name the refusal uses for it, and every element name the
    /// label templates print it in. Each template keeps the label file's own control name, so the same
    /// value sits in differently named controls: the 11 x 8.5 receiving and Volvo tags print the
    /// part number in an element named "Part ID", the multi-line master label prints one part id per
    /// table row ("Row1PartId" … "Row10PartId"), the dunnage tag prints it in "HeaderText", the miniature
    /// receiving tag keeps the label file's "Text9", and the miniature dunnage tag also uses "HeaderText".
    /// </summary>
    /// <param name="DisplayName">What the operator sees in the refusal.</param>
    /// <param name="ElementNames">The element names that satisfy it; any one carrying a value passes.</param>
    private sealed record RequiredLabelValue(string DisplayName, params string[] ElementNames);

    /// <summary>
    /// The values that must be present on every tag, per print type. A tag whose part number is missing
    /// would print a blank Standard ID line, so it is refused rather than printed.
    /// </summary>
    private static readonly Dictionary<string, RequiredLabelValue[]> s_requiredLabelElements = new(
        StringComparer.Ordinal
    )
    {
        [PrintTypeCatalog.NormalLabelsKey] =
        [
            new RequiredLabelValue(
                "Part ID",
                ["Part ID", "HeaderText", .. MasterLabelPartIdElementNames()]
            ),
        ],
        [PrintTypeCatalog.MiniLabelsKey] = [new RequiredLabelValue("Part ID", "Text9", "HeaderText")],
    };

    private static IEnumerable<string> MasterLabelPartIdElementNames() =>
        Enumerable.Range(1, Label_MasterTemplate.MaxRowsPerSheet).Select(row => $"Row{row}PartId");

    /// <summary>
    /// Applies the rules for one print type to one document.
    /// </summary>
    /// <param name="printTypeKey">The print type whose rules apply.</param>
    /// <param name="document">The document about to be sent.</param>
    /// <param name="copies">The copies the setup asks for, before clamping.</param>
    /// <returns><c>null</c> when the job may be prepared; otherwise the rule that refused it, named.</returns>
    public static string? Check(string printTypeKey, Model_PrintDocument document, int copies)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (!PrintTypeCatalog.TryGet(printTypeKey, out var printType))
        {
            return $"'{printTypeKey}' is not a print type this application prints.";
        }

        if (copies < 1 || copies > MaximumCopies)
        {
            return $"Copies must be between 1 and {MaximumCopies}; this print type asks for {copies}.";
        }

        return printType.Shape == Enum_PrintTypeShape.Label
            ? CheckLabels(printTypeKey, document)
            : CheckTable(document);
    }

    private static string? CheckLabels(string printTypeKey, Model_PrintDocument document)
    {
        if (document.Pages is not { Count: > 0 } pages)
        {
            return "There are no labels to print.";
        }

        var requiredValues = document.IsBlankLabel
            ? []
            : s_requiredLabelElements.GetValueOrDefault(printTypeKey) ?? [];

        for (var tagIndex = 0; tagIndex < pages.Count; tagIndex++)
        {
            var page = pages[tagIndex];

            foreach (var required in requiredValues)
            {
                if (required.ElementNames.Any(elementName => CarriesValue(page, elementName)))
                {
                    continue;
                }

                return $"Tag {tagIndex + 1} has no value for '{required.DisplayName}', so the tag would print blank. Correct the row and print again.";
            }

            var barcodeRefusal = CheckBarcodes(page, tagIndex);

            if (barcodeRefusal is not null)
            {
                return barcodeRefusal;
            }
        }

        return null;
    }

    private static string? CheckBarcodes(Model_LabelLayout page, int tagIndex)
    {
        foreach (var element in page.Elements)
        {
            if (element is not Model_LabelBarcodeElement barcode)
            {
                continue;
            }

            if (string.IsNullOrEmpty(barcode.Value))
            {
                return $"Tag {tagIndex + 1} has an empty '{barcode.Name}' barcode, so the barcode could not be encoded.";
            }

            var isCode39 = barcode.Symbology == Enum_LabelBarcodeSymbology.Code39;

            foreach (var character in barcode.Value)
            {
                var encodable = isCode39
                    ? Helper_Code39.IsSupported(character)
                    : character is >= ' ' and <= '~';

                if (!encodable)
                {
                    var symbologyName = isCode39 ? "Code 39" : "Code 128";
                    return $"Tag {tagIndex + 1} has a '{barcode.Name}' barcode holding a character that {symbologyName} cannot encode. Correct the value and print again.";
                }
            }
        }

        return null;
    }

    private static bool CarriesValue(Model_LabelLayout page, string elementName)
    {
        foreach (var element in page.Elements)
        {
            if (
                element is Model_LabelTextElement text
                && string.Equals(text.Name, elementName, StringComparison.Ordinal)
            )
            {
                return !string.IsNullOrWhiteSpace(text.Text);
            }
        }

        return false;
    }

    private static string? CheckTable(Model_PrintDocument document)
    {
        if (document.Blocks is not { Count: > 0 } blocks)
        {
            return "There are no pages to print.";
        }

        if (string.IsNullOrWhiteSpace(document.Title))
        {
            return "The report has no title, so the document cannot be identified.";
        }

        if (blocks.Any(block => block.Kind == Enum_PrintBlockKind.ReferenceBook))
        {
            if (blocks.Count != 1)
            {
                return "A reference book must be the only content of its document.";
            }

            return CheckReferenceBook(blocks[0]);
        }

        for (var blockIndex = 0; blockIndex < blocks.Count; blockIndex++)
        {
            var block = blocks[blockIndex];

            if (block.Kind != Enum_PrintBlockKind.Table)
            {
                continue;
            }

            if (block.Columns is not { Count: > 0 })
            {
                return $"Table {blockIndex + 1} has no columns, so there is nothing to print.";
            }

            if (block.Rows is not { Count: > 0 })
            {
                return $"Table {blockIndex + 1} has no rows, so there is nothing to print.";
            }
        }

        return null;
    }

    private static string? CheckReferenceBook(Model_PrintBlock block)
    {
        var book = block.ReferenceBook;

        if (book is null)
        {
            return "The reference book has no content, so there is nothing to print.";
        }

        if (string.IsNullOrWhiteSpace(book.Title))
        {
            return "The reference book has no title, so the document cannot be identified.";
        }

        if (book.Sections is not { Count: > 0 } sections)
        {
            return "The reference book has no selected dunnage types.";
        }

        for (var sectionIndex = 0; sectionIndex < sections.Count; sectionIndex++)
        {
            var section = sections[sectionIndex];

            if (section is null || string.IsNullOrWhiteSpace(section.TypeName))
            {
                return $"Section {sectionIndex + 1} has no dunnage type name.";
            }

            if (section.Cards is not { Count: > 0 })
            {
                return $"Section {sectionIndex + 1} has no selected parts.";
            }

            for (var cardIndex = 0; cardIndex < section.Cards.Count; cardIndex++)
            {
                var card = section.Cards[cardIndex];

                if (card is null || string.IsNullOrWhiteSpace(card.PartId))
                {
                    return $"Section {sectionIndex + 1}, card {cardIndex + 1} has no part identifier.";
                }
            }
        }

        return null;
    }
}
