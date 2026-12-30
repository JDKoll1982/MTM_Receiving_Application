using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Settings;

/// <summary>
/// The per-label lifecycle: which print type a label prints as, which template revision is in force,
/// whether its native layout is ready, and whether the LABELVIEW fallback is still offered. A surface
/// asks this catalogue, so the print control can never offer a hard-coded list.
/// </summary>
/// <remarks>
/// A label's fallback stays offered, named by its own file, until that label has a physical acceptance
/// record and the owner's sign-off. Retirement is therefore per label and never a global switch, and the
/// assumptions each layout had to make are recorded against the label they belong to.
/// </remarks>
public static class LabelCatalog
{
    /// <summary>The normal receiving label, already drawn by <c>Label_ReceivingTemplate</c>.</summary>
    public const string ReceivingKey = "Receiving";

    /// <summary>The mini receiving label.</summary>
    public const string ReceivingMiniKey = "ReceivingMini";

    /// <summary>The master receiving label.</summary>
    public const string MasterKey = "Master";

    /// <summary>The dunnage label.</summary>
    public const string DunnageKey = "Dunnage";

    /// <summary>The mini dunnage label.</summary>
    public const string DunnageMiniKey = "DunnageMini";

    /// <summary>The Volvo label.</summary>
    public const string VolvoKey = "Volvo";

    /// <summary>
    /// The cut-apart miniature part label sheets printed by the non-inventoried workflow: four 3 x 2
    /// inch cut labels on the 6 x 4 inch mini label stock, each carrying the company logo and a part id.
    /// </summary>
    public const string MiniPartLabelKey = "MiniPartLabel";

    /// <summary>
    /// The cut-out lot code cards a receiving lot with a marking prints, on the same sheet and setup as the
    /// normal receiving label.
    /// </summary>
    public const string LotCodeCardsKey = "LotCodeCards";

    /// <summary>The rack location label reached from the Print Labels page.</summary>
    public const string RackLabelKey = "RackLabel";

    /// <summary>The home location label reached from the Print Labels page.</summary>
    public const string HomeLocationLabelKey = "HomeLocation";

    /// <summary>The die location label reached from the Print Labels page's Home Location Label page.</summary>
    public const string DieLocationLabelKey = "DieLocation";

    /// <summary>The message label reached from the Print Labels page's Utilities panel.</summary>
    public const string MessageLabelKey = "Message";

    /// <summary>Every label the application can print.</summary>
    public static IReadOnlyList<Model_LabelDefinition> All { get; } =
        new List<Model_LabelDefinition>
        {
            new()
            {
                LabelKey = ReceivingKey,
                LabelName = "Expo - Receiving Label App ver 1.1",
                PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
                TemplateRevision = "1.1",
                IsNativeReady = true,
                OffersLabelViewFallback = false,
                VerificationFixture = "LabelReceivingTemplateTests",
            },
            new()
            {
                LabelKey = ReceivingMiniKey,
                LabelName = "Expo - Mini RECV Label - App ver. 1.0",
                PrintTypeKey = PrintTypeCatalog.MiniLabelsKey,
                TemplateRevision = "1.0",
                IsNativeReady = true,
                OffersLabelViewFallback = true,
                VerificationFixture = "LabelReceivingMiniTemplateTests",
                Assumptions =
                (string[])[
                    "Text9's binding is not decoded; it prints the part number, which the label's own preview prints in that band (GENFOAM3).",
                    "The RCK25 transfer warning is drawn in its red box, carried over from this application's earlier rendering; the decoder states no border.",
                ],
            },
            new()
            {
                LabelKey = MasterKey,
                LabelName = "Expo - Receiving Master Label App ver 1.0",
                PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
                TemplateRevision = "1.0",
                IsNativeReady = true,
                OffersLabelViewFallback = true,
                VerificationFixture = "LabelMasterTemplateTests",
                Assumptions =
                (string[])[
                    "The table prints one line per distinct part and PO pair, rounding each quantity and the grand total up.",
                    "Up to ten lines share the table height; any more continue on further sheets carrying the same total.",
                    "The vendor line is omitted when no vendor is known, rather than printing a bare caption.",
                ],
            },
            new()
            {
                LabelKey = DunnageKey,
                LabelName = "Expo - Dunnage Label App ver 1.0",
                PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
                TemplateRevision = "1.0",
                IsNativeReady = true,
                OffersLabelViewFallback = true,
                VerificationFixture = "LabelDunnageTemplateTests",
                Assumptions =
                (string[])[
                    "ODC3 binds a slot the label never defines, so it prints the third user field.",
                    "Three alignments follow the designer's rendering over the decode's alignment flags.",
                ],
            },
            new()
            {
                LabelKey = DunnageMiniKey,
                LabelName = "Expo - Mini Dunnage Label App ver 1.0",
                PrintTypeKey = PrintTypeCatalog.MiniLabelsKey,
                TemplateRevision = "1.0",
                IsNativeReady = true,
                OffersLabelViewFallback = true,
                VerificationFixture = "LabelDunnageMiniTemplateTests",
                Assumptions =
                (string[])[
                    "ODC3 binds a slot the label never defines, so it prints the third user field.",
                    "The two status controls decoded below the sheet's edge are not drawn.",
                ],
            },
            new()
            {
                LabelKey = VolvoKey,
                LabelName = "Expo - Volvo Label App ver 1.1",
                PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
                TemplateRevision = "1.1",
                IsNativeReady = true,
                OffersLabelViewFallback = true,
                VerificationFixture = "LabelVolvoTemplateTests",
                Assumptions =
                (string[])[
                    "NormalLabel has no decoded binding; the label's own preview prints the company name in that band.",
                    "Seven text controls are centred as the designer's preview draws them where the decode records left or right alignment: the company line, the tag caption, both captions and their values, and the label number line.",
                    "The two bar codes are drawn as Code 128; the decode does not record the symbology.",
                ],
            },
            new()
            {
                LabelKey = MiniPartLabelKey,
                LabelName = "Mini Part Labels",
                PrintTypeKey = PrintTypeCatalog.MiniLabelsKey,
                TemplateRevision = "1.0",
                IsNativeReady = true,
                OffersLabelViewFallback = false,
                VerificationFixture = "LabelMiniPartLabelTemplateTests",
                Assumptions =
                (string[])[
                    "Drawn by this application for the non-inventoried workflow rather than decoded from a label file: four 3 x 2 inch cut labels fill the 6 x 4 inch mini label, with dashed guides along both dividers.",
                ],
            },
            new()
            {
                LabelKey = LotCodeCardsKey,
                LabelName = "Lot Code Cards",
                PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
                TemplateRevision = "1.0",
                IsNativeReady = true,
                OffersLabelViewFallback = false,
                VerificationFixture = "LabelLotCodeCardTemplateTests",
                Assumptions =
                (string[])[
                    "The card sheet is drawn by this application rather than decoded from a label file: the cut-out sheet was removed with the overlay pass, so its geometry is the note in the change log.",
                ],
            },
            new()
            {
                LabelKey = RackLabelKey,
                LabelName = "MTM Rack Label Ver. 1.1",
                PrintTypeKey = PrintTypeCatalog.MiniLabelsKey,
                TemplateRevision = "1.1",
                IsNativeReady = true,
                OffersLabelViewFallback = false,
                VerificationFixture = "LabelRackLabelTemplateTests",
                Assumptions =
                (string[])[
                    "The source label stores both 6 x 4 inch and 2 x 3 inch sizes; the 6 x 4 inch landscape preview and the label's folder are used.",
                    "Bar Code 1 is drawn as Code 39, the symbology its own barcode record names.",
                    "The MTM logo is added above the barcode; the source label file carries no logo object.",
                ],
            },
            new()
            {
                LabelKey = HomeLocationLabelKey,
                LabelName = "MTM Home Location Label",
                PrintTypeKey = PrintTypeCatalog.MiniLabelsKey,
                TemplateRevision = "1.0",
                IsNativeReady = true,
                OffersLabelViewFallback = false,
                VerificationFixture = "LabelHomeLocationTemplateTests",
                Assumptions =
                (string[])[
                    "Drawn by this application from the operator's mockup rather than decoded from a label file.",
                    "The label carries no barcodes, as the operator asked.",
                    "The arrow follows the MTM Rack Label's rack-height rule and its box is omitted when the location gives no arrow.",
                    "It prints on the shared mini-labels print type so it uses the same 6 x 4 inch label printer as the other 6 x 4 inch labels.",
                ],
            },
            new()
            {
                LabelKey = DieLocationLabelKey,
                LabelName = "MTM Die Location Label",
                PrintTypeKey = PrintTypeCatalog.MiniLabelsKey,
                TemplateRevision = "1.0",
                IsNativeReady = true,
                OffersLabelViewFallback = false,
                VerificationFixture = "LabelDieLocationTemplateTests",
                Assumptions =
                (string[])[
                    "Drawn by this application from the operator's mockups rather than decoded from a label file.",
                    "The label carries no barcodes, as the operator asked.",
                    "The part-to-die mapping is Infor Visual PART.USER_1 joined to the die's PART row (TOOL_OR_FIXTURE = 'Y'); the die location is the die row's USER_2 field.",
                    "One die prints on the single-die layout; two to four dies sharing a location print on the multi-die grid, splitting onto additional labels when a location holds more than four entries.",
                    "It prints on the shared mini-labels print type so it uses the same 6 x 4 inch label printer as the other 6 x 4 inch labels.",
                ],
            },
            new()
            {
                LabelKey = MessageLabelKey,
                LabelName = "MTM Message Label",
                PrintTypeKey = PrintTypeCatalog.MiniLabelsKey,
                TemplateRevision = "1.0",
                IsNativeReady = true,
                OffersLabelViewFallback = false,
                VerificationFixture = "LabelMessageTemplateTests",
                Assumptions =
                (string[])[
                    "Redesigned from the LABELVIEW 6 x 9 Message label with the MTM logo header, bold message type and a footer inside the printable area; the header reads MATERIAL TAG, the CO-/WO- caption detection matches the source, and the bottom line is either Attention or a validated PO Number with its vendor name.",
                    "It prints on the shared mini-labels print type so it uses the same 6 x 4 inch label printer as the other 6 x 4 inch labels.",
                ],
            },
        }.AsReadOnly();

    /// <summary>Reads one label by its stable key.</summary>
    /// <param name="labelKey">The key the surface names.</param>
    /// <returns>The label's catalogue entry.</returns>
    /// <exception cref="ArgumentException">The key is not a label this application prints.</exception>
    public static Model_LabelDefinition Get(string labelKey)
    {
        if (TryGet(labelKey, out var definition))
        {
            return definition;
        }

        throw new ArgumentException(
            $"'{labelKey}' is not a label this application prints.",
            nameof(labelKey)
        );
    }

    /// <summary>The print type a label prints as.</summary>
    /// <param name="labelKey">The label's stable key.</param>
    /// <returns>The print type's catalogue entry.</returns>
    public static Model_PrintTypeDefinition PrintTypeFor(string labelKey) =>
        PrintTypeCatalog.Get(Get(labelKey).PrintTypeKey);

    /// <summary>Reads one label by its stable key without throwing.</summary>
    /// <param name="labelKey">The key to look for.</param>
    /// <param name="definition">The label entry, or <c>null</c> when the key is unknown.</param>
    /// <returns><c>true</c> when the key names a label.</returns>
    public static bool TryGet(
        string labelKey,
        [NotNullWhen(true)] out Model_LabelDefinition? definition
    )
    {
        definition = null;

        if (string.IsNullOrWhiteSpace(labelKey))
        {
            return false;
        }

        foreach (var candidate in All)
        {
            if (string.Equals(candidate.LabelKey, labelKey, StringComparison.Ordinal))
            {
                definition = candidate;
                return true;
            }
        }

        return false;
    }
}
