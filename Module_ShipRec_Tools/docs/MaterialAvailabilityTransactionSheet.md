# Material Availability Transaction Sheet

Last Updated: 2026-12-15

## What this sheet is

The transaction sheet is the handwritten move sheet for one warehouse location. Open
**Material Availability Board**, search by **Warehouse Location**, then choose **Print** and pick
**Transaction Sheet**. Each part found in that location gets its own block on the sheet, so the
operator can write where material was physically moved to.

## Sheet layout

The sheet is **grouped by location**: every part is printed under the location it was found in,
and a location's data always ends before the next location starts. The page subtitle repeats that
page's location and the receipt window used for the skid count.

Each part occupies one card, and the cards are printed in **two columns by four rows — eight parts
per page**:

| Area        | Contents                                                                                                                                                                                              |
| ----------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Part card   | **Part Number**, **Description**, **Quantity** (quantity on hand in the searched location), and **Skids / Pkgs** across the top                                                                      |
| Entry table | **Location** and **Qty** columns with six blank write-in rows, then a **Total** row underneath                                                                                                        |

- The skid count is the number of receiving labels recorded for the part; one label is one skid or
  package.
- The receipt window comes from the **Date Range** flyout on the board. Leaving both dates empty
  counts the current date only. A single date counts that day. Reversed dates are swapped so the
  range always runs start to finish.
- When the receipt lookup fails, that row prints `n/a` instead of blocking the sheet.
- Eight card slots are always present on a page; unused slots print blank so the remaining cards
  keep their column and row positions.
- The card's entry table is two columns — destination location and quantity — so a destination bin
  has room for handwriting.
- Cards are ordered by **Part Number** within the page set.
- The sheet title block repeats the location, and each page shows `Page N of M` across the whole
  sheet.

## Why it looks like this

- The two-column card grid fits eight parts on one page while keeping each card wide enough for a
  handwritten destination and quantity.
- The part card includes the **Description**, so the operator can confirm the material without
  going back to the screen.
- The **Skids / Pkgs** column tells the operator how many skids or packages of that part arrived in
  the receipt window, so the expected move count is known before any quantity is written.
- Parts with no description on file print `—` instead of leaving a blank line.

## Where the skid count comes from

- Data source: MySQL `receiving_history`, read through `sp_Receiving_History_Get`
  (`p_PartID = NULL`, `p_StartDate = p_EndDate` for a single day).
- The count is the number of receiving rows (labels) whose `transaction_date` falls inside the
  window, grouped per part.
- Infor Visual remains the source of the part card itself (quantity on hand).

## Related code

- `Module_ShipRec_Tools/Services/Service_Tool_MaterialAvailabilityBoard.cs` -
  `FormatTransactionSheetForPrintAsync` reads the skid counts for the receipt window and hands the
  cards to the print helper.
- `Module_ShipRec_Tools/Helpers/Helper_Tool_MaterialAvailabilityPrintDocument.cs` -
  `CreateTransactionSheet` builds the sheet itself: the part, description, quantity and
  **Skids / pkgs** columns, the eight `Qty` entry columns, and the total column.
- `Module_ShipRec_Tools/Data/Dao_Tool_MaterialAvailabilityReceipts.cs` - the read-only receipt
  count query.
- `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_MaterialAvailabilityBoard.cs` - the receipt date
  window (`ReceiptsFromDate`, `ReceiptsToDate`, `ResolveReceiptDateRange`) and the
  `Transaction Sheet` print choice.

## Notes

- Sheet size is Letter portrait with 0.30in padding.
- Cards are laid out with CSS grid: `repeat(2, minmax(0, 1fr))` columns and `repeat(4, minmax(0, 1fr))`
  rows, with eight card slots per page.
- Changing the number of write-in rows means editing `WriteInRows` in
  `Helper_Tool_MaterialAvailabilityTransactionSheet` and the expectations in
  `Helper_Tool_MaterialAvailabilityReportDocumentTests`.
- The sheet groups by each card's `SearchLocationId`, falling back to the searched location when a
  card has none (for example after a part-number search).

