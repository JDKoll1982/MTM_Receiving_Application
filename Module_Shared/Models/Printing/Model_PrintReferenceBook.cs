using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// A reference book's immutable content snapshot: the cover metadata, the selected sections in order and
/// the photo bytes each part showed when the book was generated.
/// </summary>
/// <param name="Title">The cover and running title.</param>
/// <param name="GeneratedOn">The captured generation date, already formatted for the page.</param>
/// <param name="GeneratedBy">The captured operator name.</param>
/// <param name="IncludeCover">Whether the cover sheet is printed.</param>
/// <param name="IncludeContents">Whether the contents sheet is printed.</param>
/// <param name="Logo">The cover logo's bytes, when there is one.</param>
/// <param name="FallbackPhoto">The image drawn when a part photo is missing or unreadable.</param>
/// <param name="Sections">The nonempty selected sections, in the order they print.</param>
public sealed record Model_PrintReferenceBook(
    string Title,
    string GeneratedOn,
    string GeneratedBy,
    bool IncludeCover,
    bool IncludeContents,
    byte[]? Logo,
    byte[]? FallbackPhoto,
    IReadOnlyList<Model_PrintReferenceSection> Sections
);

/// <summary>One selected dunnage type and the parts it contributes to the book.</summary>
/// <param name="TypeName">The dunnage type name printed in the heading and contents.</param>
/// <param name="Cards">The selected cards, in the order they print.</param>
public sealed record Model_PrintReferenceSection(
    string TypeName,
    IReadOnlyList<Model_PrintReferenceCard> Cards
);

/// <summary>One part's composite card: identity, standard rows, resolved custom rows and current photo.</summary>
/// <param name="PartId">The part identifier, preserved exactly as supplied.</param>
/// <param name="HomeLocation">The part's home location.</param>
/// <param name="QuantityType">The part's quantity description.</param>
/// <param name="Fields">The resolved custom fields, in their service order.</param>
/// <param name="Photo">The current photo bytes read from the shared root, when one was read.</param>
/// <param name="PhotoAttached">True when the part has a photo path, even if its bytes could not be read.</param>
public sealed record Model_PrintReferenceCard(
    string PartId,
    string? HomeLocation,
    string? QuantityType,
    IReadOnlyList<Model_PrintReferenceField> Fields,
    byte[]? Photo,
    bool PhotoAttached
);

/// <summary>One custom field label and value, kept in the order the service returned it.</summary>
/// <param name="Label">The field label.</param>
/// <param name="Value">The field value, or <c>null</c>/blank when the part has none.</param>
public sealed record Model_PrintReferenceField(string Label, string? Value);
