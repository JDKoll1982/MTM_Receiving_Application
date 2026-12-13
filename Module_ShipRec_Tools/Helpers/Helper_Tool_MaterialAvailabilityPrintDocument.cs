using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;

/// <summary>
/// The two detail dialogs' pages as table documents: the incoming-material page and the work-order page.
/// </summary>
/// <remarks>
/// The board's own two reports left this class when they moved to HTML and the browser, so what remains is
/// only what a dialog prints through the application's print preview.
/// </remarks>
public static class Helper_Tool_MaterialAvailabilityPrintDocument
{
    private static Model_PrintBlock Section(string title) =>
        new(
            Enum_PrintBlockKind.Text,
            Text: title,
            Style: Enum_PrintTextStyle.Body
        );

    /// <summary>
    /// The incoming-material dialog's page: the same part section the board prints, without the lists the
    /// dialog does not show.
    /// </summary>
    /// <param name="card">The part the dialog is about.</param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument CreateIncomingMaterialDetails(
        Model_Tool_MaterialAvailabilityCard card
    )
    {
        ArgumentNullException.ThrowIfNull(card);

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Incoming Material - {card.PartId}",
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"{card.PartId} - {card.PartDescription}",
                Style: Enum_PrintTextStyle.Subtitle
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"Received {card.IncomingRollup.ReceivedQtyDisplay}"
                    + $" · Ordered {card.IncomingRollup.OrderedQtyDisplay}"
                    + $" · Remaining {card.IncomingRollup.RemainingQtyDisplay}"
            ),
        };

        if (!card.HasIncomingDetails)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: "No inbound material found for this part."
                )
            );
        }
        else
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Table,
                    Columns:
                    (Model_PrintColumn[])[
                        new Model_PrintColumn("po", "PO", 28f, false),
                        new Model_PrintColumn("line", "Line", 16f, false),
                        new Model_PrintColumn("vendor", "Vendor", 0f, false),
                        new Model_PrintColumn("date", "Date", 26f, false),
                        new Model_PrintColumn("confidence", "Confidence", 26f, false),
                        new Model_PrintColumn("ordered", "Ordered", 20f, true),
                        new Model_PrintColumn("received", "Received", 20f, true),
                    ],
                    Rows: card
                        .IncomingLines.Select(line => (string[])[
                                line.PONumber,
                                line.POLineNumber,
                                line.VendorName,
                                line.DateLabel,
                                line.DeliveryConfidence,
                                Number(line.OrderedQty),
                                Number(line.ReceivedQty),
                            ])
                        .ToList()
                )
            );
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            $"Incoming Material - {card.PartId}",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    /// <summary>
    /// The work-order details dialog's page: the heading, the two summaries, then one two-column table per
    /// section the dialog shows.
    /// </summary>
    /// <param name="associatedRun">The run the dialog is about.</param>
    /// <param name="sections">The sections, in the order the dialog shows them.</param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument CreateWorkOrderDetails(
        Model_Tool_MaterialAvailabilityAssociatedPartRun associatedRun,
        IReadOnlyList<Model_Tool_MaterialAvailabilityDetailSection> sections
    )
    {
        ArgumentNullException.ThrowIfNull(associatedRun);

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Work Order Details - {associatedRun.WorkOrderDisplay}",
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"{associatedRun.AssociatedPartNumber} - {associatedRun.AssociatedPartDescription}",
                Style: Enum_PrintTextStyle.Subtitle
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Required parts: {associatedRun.RequiredPartsQuantityDisplay}"
            ),
        };

        foreach (var section in sections ?? (Model_Tool_MaterialAvailabilityDetailSection[])[])
        {
            blocks.Add(Section(section.Title));

            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Table,
                    Columns:
                    (Model_PrintColumn[])[
                        new Model_PrintColumn("label", "Field", 60f, false),
                        new Model_PrintColumn("value", "Value", 0f, false),
                    ],
                    Rows: section
                        .Fields.Select(field => (string[])[field.Label, field.Value])
                        .ToList()
                )
            );
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            $"Work Order Details - {associatedRun.WorkOrderDisplay}",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    private static string Number(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}

