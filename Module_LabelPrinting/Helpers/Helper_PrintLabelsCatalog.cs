using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Helpers;

/// <summary>
/// Owns the Print Labels directory: the eight category panels and the stable keys of each button.
/// </summary>
public static class Helper_PrintLabelsCatalog
{
    /// <summary>Button key: the Receiving workflow page.</summary>
    public const string ReceivingLabelKey = "receiving-label";

    /// <summary>Button key: the Receiving workflow page, miniature label.</summary>
    public const string MiniReceivingLabelKey = "mini-receiving-label";

    /// <summary>Button key: shared Master Label dialog for Receiving.</summary>
    public const string MasterReceivingLabelKey = "master-receiving-label";

    /// <summary>Button key: lot code cards window.</summary>
    public const string LotCodeCardsKey = "lot-code-cards";

    /// <summary>Button key: blank label dialog and print.</summary>
    public const string BlankLabelsKey = "blank-labels";

    /// <summary>Button key: the Non-Inventoried workflow page.</summary>
    public const string NonInventoriedLabelKey = "non-inventoried-label";

    /// <summary>Button key: the Non-Inventoried workflow page, miniature label.</summary>
    public const string MiniNonInventoriedLabelKey = "mini-non-inventoried-label";

    /// <summary>Button key: shared Master Label dialog for Dunnage.</summary>
    public const string MasterNonInventoriedLabelKey = "master-non-inventoried-label";

    /// <summary>Button key: the Mini Part Labels window.</summary>
    public const string MiniPartLabelsKey = "mini-part-labels";

    /// <summary>Button key: the Volvo shipment entry page.</summary>
    public const string VolvoLabelKey = "volvo-label";

    /// <summary>Button key: shared Master Label dialog for Volvo.</summary>
    public const string MasterVolvoLabelKey = "master-volvo-label";

    /// <summary>Button key: hosted Rack Label page.</summary>
    public const string RackLabelKey = "rack-label";

    /// <summary>Button key: hosted Home Location page, Home tab.</summary>
    public const string HomeLocationLabelKey = "home-location-label";

    /// <summary>Button key: hosted Home Location page, Die tab.</summary>
    public const string DieLocationLabelKey = "die-location-label";

    /// <summary>Button key: saved labels window for Receiving.</summary>
    public const string PrintSavedLabelsReceivingKey = "print-saved-labels-receiving";

    /// <summary>Button key: saved labels window for Dunnage.</summary>
    public const string PrintSavedLabelsDunnageKey = "print-saved-labels-dunnage";

    /// <summary>Button key: the Reprint Labels page.</summary>
    public const string ReprintLabelsKey = "reprint-labels";

    /// <summary>Button key: the End of Day Report modal.</summary>
    public const string EndOfDayReportKey = "end-of-day-report";

    /// <summary>Button key: the Delivery Schedule modal.</summary>
    public const string DeliveryScheduleKey = "delivery-schedule";

    /// <summary>Button key: the Receiving Analytics modal.</summary>
    public const string ReceivingAnalyticsKey = "receiving-analytics";

    /// <summary>Button key: the Stock &amp; Supply Report (Part Dossier) modal.</summary>
    public const string PartDossierKey = "part-dossier";

    /// <summary>Button key: the Stock &amp; Supply Transaction Sheet modal.</summary>
    public const string TransactionSheetKey = "transaction-sheet";

    /// <summary>Button key: the Heat / Lot Management Report modal.</summary>
    public const string HeatLotReportKey = "heat-lot-report";

    /// <summary>Button key: the Non-Inventoried Book modal.</summary>
    public const string NonInventoriedBookKey = "non-inventoried-book";

    /// <summary>Creates the eight panels with fresh item instances for one page load.</summary>
    /// <returns>The panels in display order.</returns>
    public static IReadOnlyList<Model_PrintLabelsPanel> CreatePanels() =>
        (Model_PrintLabelsPanel[])[
            Panel(
                "Receiving Labels",
                new Model_PrintLabelsItem(
                    ReceivingLabelKey,
                    "Receiving Label",
                    "Open the receiving workflow and print the full receiving label."
                ),
                new Model_PrintLabelsItem(
                    MiniReceivingLabelKey,
                    "Mini Receiving Label",
                    "Open the receiving workflow and print the miniature receiving label."
                ),
                new Model_PrintLabelsItem(
                    MasterReceivingLabelKey,
                    "Master Receiving Label",
                    "Print the shared master label for receiving rows."
                ),
                new Model_PrintLabelsItem(
                    LotCodeCardsKey,
                    "Lot Code Cards",
                    "Cut out lot code cards for the saved receiving rows that carry a marking."
                ),
                new Model_PrintLabelsItem(
                    BlankLabelsKey,
                    "Blank Labels",
                    "Print writable blank labels when the system is down."
                )
            ),
            Panel(
                "Non-Inventoried Labels",
                new Model_PrintLabelsItem(
                    NonInventoriedLabelKey,
                    "Non-Inventoried Label",
                    "Open the non-inventoried workflow and print dunnage labels."
                ),
                new Model_PrintLabelsItem(
                    MiniNonInventoriedLabelKey,
                    "Mini Non-Inventoried Label",
                    "Open the non-inventoried workflow and print mini dunnage labels."
                ),
                new Model_PrintLabelsItem(
                    MasterNonInventoriedLabelKey,
                    "Master Non-Inventoried Label",
                    "Print the shared master label for non-inventoried rows."
                ),
                new Model_PrintLabelsItem(
                    MiniPartLabelsKey,
                    "Mini Part Labels",
                    "Print cut-apart miniature part labels."
                )
            ),
            Panel(
                "Volvo Labels",
                new Model_PrintLabelsItem(
                    VolvoLabelKey,
                    "Volvo Label",
                    "Open the Volvo dunnage requisition page."
                ),
                new Model_PrintLabelsItem(
                    MasterVolvoLabelKey,
                    "Master Volvo Label",
                    "Print the shared master label for Volvo rows."
                )
            ),
            Panel(
                "Location Labels",
                new Model_PrintLabelsItem(RackLabelKey, "Rack Label", "Print rack location labels."),
                new Model_PrintLabelsItem(
                    HomeLocationLabelKey,
                    "Home Location Label",
                    "Print home location labels."
                ),
                new Model_PrintLabelsItem(
                    DieLocationLabelKey,
                    "Die Location Label",
                    "Print die location labels."
                )
            ),
            Panel(
                "Saved & Reprint",
                new Model_PrintLabelsItem(
                    PrintSavedLabelsReceivingKey,
                    "Print Saved Labels (Receiving)",
                    "Reprint saved receiving labels."
                ),
                new Model_PrintLabelsItem(
                    PrintSavedLabelsDunnageKey,
                    "Print Saved Labels (Non-Inventoried)",
                    "Reprint saved non-inventoried labels."
                ),
                new Model_PrintLabelsItem(ReprintLabelsKey, "Reprint Labels", "Open the reprint page.")
            ),
            Panel(
                "Reporting",
                new Model_PrintLabelsItem(
                    EndOfDayReportKey,
                    "End of Day Report",
                    "Pick a date range and areas, then preview the report."
                )
            ),
            Panel(
                "Analysis",
                new Model_PrintLabelsItem(
                    DeliveryScheduleKey,
                    "Delivery Schedule",
                    "Filter the receiving schedule and preview the schedule document."
                ),
                new Model_PrintLabelsItem(
                    ReceivingAnalyticsKey,
                    "Receiving Analytics",
                    "Pick dates and categories, then preview the analytics report."
                ),
                new Model_PrintLabelsItem(
                    PartDossierKey,
                    "Stock & Supply Report (Part Dossier)",
                    "Load material cards and preview the part dossier."
                ),
                new Model_PrintLabelsItem(
                    TransactionSheetKey,
                    "Stock & Supply Transaction Sheet",
                    "Pick a location range and receipts, then preview the write-in sheet."
                )
            ),
            Panel(
                "Utilities",
                new Model_PrintLabelsItem(
                    HeatLotReportKey,
                    "Heat / Lot Management Report",
                    "Filter lots and preview the lot marking report."
                ),
                new Model_PrintLabelsItem(
                    NonInventoriedBookKey,
                    "Non-Inventoried Book",
                    "Tick parts and preview the non-inventoried reference book."
                )
            ),
        ];

    private static Model_PrintLabelsPanel Panel(
        string title,
        params Model_PrintLabelsItem[] items
    ) => new(title, new ObservableCollection<Model_PrintLabelsItem>(items));
}
