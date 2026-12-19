using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// The Receiving and Reconciliation read-shape keys shared with the Waitlist refresh service's
/// <c>mtm_mock</c> catalog. Each shape's mirror procedure is derived from its key.
/// </summary>
public static class InforVisualCacheShapeCatalog
{
    /// <summary>The shipped shape keys (the same keys the Waitlist shape catalog registers).</summary>
    public static readonly IReadOnlyList<string> ShapeKeys =
    (string[])[
        "receiving_po_with_parts",
        "receiving_po_exists",
        "receiving_part_by_number",
        "receiving_part_description_search",
        "receiving_po_unique_parts_on_hand",
        "receiving_part_id_search",
        "receiving_vendor_search",
        "receiving_customer_search",
        "receiving_location_search",
        "receiving_locations_in_range",
        "receiving_part_exists",
        "receiving_location_exists",
        "receiving_purchase_orders_by_part",
        "receiving_outside_service_by_part",
        "receiving_outside_service_by_vendor",
        "receiving_outside_service_by_vendor_part",
        "receiving_vendor_parts",
        "receiving_part_die",
        "receiving_dies_in_location_range",
        "receiving_material_current_stock",
        "receiving_material_incoming_supply",
        "receiving_material_associated_part_runs",
        "receiving_recent_receivers",
        "receiving_location_evidence",
        "receiving_delivery_schedule_lines",
        "receiving_analytics_history",
        "receiving_analytics_forecast",
        "receiving_analytics_coverage",
        "receiving_po_line_spec_matches",
        "reconciliation_transfer_movements",
        "reconciliation_location_balances",
        "reconciliation_receiving_receipts",
    ];

    /// <summary>Derives the shape's get procedure name: <c>sp_visual_&lt;key&gt;_get</c>.</summary>
    public static string GetProcedureName(string shapeKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(shapeKey);
        return $"sp_visual_{shapeKey}_get";
    }
}
