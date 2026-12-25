# MTM Receiving Application - What's new in version 7.0.1

Changes since version 6.0.0
**Draft for review | December 23, 2026**

A guide to the new printing tools, changes to daily receiving, Dunnage and reporting, and other improvements. Review the two removed features before using the updated application.

**12 new | 16 updated | 2 removed**

## Important workflow changes

- **Receiving Label Overlay window removed:** Use the receiving Print action or Print Saved Labels instead of Label Overlay. Select a printer and tray if prompted.
- **Scanner History tab removed:** Use Workbench for current transactions. For prior-session information, follow your approved supervisor or support process.

Changes are based on source and test evidence. Visuals are cropped, annotated captures from the running 6.0.0 and 7.0.0 applications. Publication approval is pending.

## New features (12)

### Print labels directly in the application

Label Printing / Receiving / Dunnage / Volvo / Reprint | Receiving operators, Material handlers, Supervisors | NEW-001

- **Before:** Printing opened LABELVIEW or separate print windows. Label Overlay handled cut-out lot-code cards and its own printer setup.
- **Now:** Receiving, Non-Inventoried Labels, Volvo, Reprint and master-label actions use a shared print preview. Each workflow groups its print actions in a Print menu. Printer and tray choices are saved by print type. Cut-out cards print for marked lots; receiving tags for welded coils include the weld notice.
- **Benefit:** Preview the label and complete printing without switching applications.
- **Find it:** Print menus in the affected workflows; Settings > Printing.
- **What to do:** Choose a printer and tray if prompted.
- **Note:** Use the updated label layouts after the matching updates are deployed.

![Three cropped actual application captures: the Receiving Print menu, Print Saved Labels window and shared Print Preview.](images/illustration-label-printing.png)

The workflow Print menu, Print Saved Labels and the shared Print Preview in version 7.0.0. Actual application capture, cropped and annotated.

### Print blank labels for handwritten entries

Receiving | Receiving operators, Supervisors | NEW-003

- **Before:** There was no dedicated button to print labels with blank writing lines.
- **Now:** Print Blank Label opens a selection dialog. Choose a label type or enter a custom name, then preview and print 1 to 50 labels with writing lines.
- **Benefit:** Prepare blank labels while the application and a printer are available, for later handwritten entries.
- **Find it:** Receiving action bar > Print Blank Label.
- **What to do:** Select the type and quantity, then review the preview before printing.

### Find labels and documents in Print Labels

Label Printing | Receiving operators, Material handlers, Supervisors | NEW-002

- **Before:** Other Labels offered a smaller selection of label tools.
- **Now:** Print Labels organizes its searchable tools into five expandable panels: Location Labels, Saved & Reprint, Reporting, Analysis and Utilities. Location tools include Rack and Home / Die Location labels with range searches and clear-list actions; rack labels use Code 39 barcodes. Message labels include a live preview and Send To drive presets. Raffle labels, Mini Part Labels and printable documents are also available.
- **Benefit:** Find related labels and documents from a single page.
- **Find it:** Main navigation > Print Labels.
- **What to do:** Open Print Labels instead of Other Labels.
- **Note:** Some options are unavailable until you sign in or saved label rows exist. The application explains why.

![Cropped Print Labels page showing Location Labels, Saved & Reprint, Reporting, Analysis and Utilities, with Reporting expanded.](images/illustration-print-labels-hub.png)

Print Labels with its five expandable groups and Reporting open in version 7.0.0. Actual application capture, cropped and annotated.

### Open Print Master Label from multiple workflows

Shared | Receiving operators, Dunnage operators, Volvo operators | NEW-004

- **Before:** Master-label printing did not use one common action across workflows.
- **Now:** Print Master Label is available beside Clear Label Data in Receiving, Non-Inventoried Labels and Volvo. Filter by part and date range; suggestions include parts from current and archived labels. The layout centers the label fields and includes a package summary. Opening it again starts a fresh dialog, so part and date choices are ready for the next label.
- **Benefit:** Find and print a master label using the part and date information you already have.
- **Find it:** Receiving, Non-Inventoried Labels or Volvo action bar > Print Master Label.
- **What to do:** Select the relevant part and date range.

### Mark Dunnage parts as waitlist items

Dunnage / Settings | Dunnage operators, Supervisors | NEW-010

- **Before:** Dunnage parts had no waitlist flag or waitlist-name choices.
- **Now:** The part editor includes a Waitlist Item flag. Manage names in Waitlist Names settings; quick filters display waitlist parts and their assigned names.
- **Benefit:** Separate waitlist-related items from routine Dunnage items.
- **Find it:** Non-Inventoried Labels > part editor; Settings > Dunnage > Waitlist Names.
- **What to do:** Mark a part as a Waitlist Item when appropriate.

### Select multiple receiving loads and find saved batches

Receiving / Reprint | Receiving leads, Supervisors | NEW-005

- **Before:** Edit Mode changed selected rows individually and had no running total for a selection; Reprint offered fewer history filters.
- **Now:** Select several loads in Receiving Edit Mode to see the combined weight and the actions available for the selection. Edit rows directly in the grid: Save & Finish writes only the rows and cells you changed, in one save that either stores the whole batch or changes nothing, and reports how many updates and deletions were stored. Blank heat or lot entries show a fallback label while staying blank in storage. Switching the edit source asks before discarding pending edits. Saving publishes a printable batch report. Reprint can find saved batches by how recently they were saved, filter rows, display their owner and show each load's location.
- **Benefit:** Check selection totals before saving and use the printed record to trace saved batches.
- **Find it:** Receiving > Edit Mode; Reprint.
- **What to do:** Review the selected loads and edited cells before saving.

### Estimate remaining purchase order loads and fill blank rows

Receiving | Receiving operators, Supervisors | NEW-006

- **Before:** Operators calculated the loads remaining on a purchase order manually.
- **Now:** Guided Part Selection and By Receiver show historical averages and estimated remaining loads. The Success screen includes the loads just received and updates the PO remainder. Weight / Quantity, Heat / Lot and Package Type can fill blank rows when other rows are already entered. If a recommendation or part lookup finishes after you move to another step or change what you entered, it is ignored instead of overwriting your work. The Non-PO default applies only to a field you have not touched and waits until its part is known.
- **Benefit:** See an estimate of incoming loads and reduce repeated data entry.
- **Find it:** Receiving > Guided Part Selection, By Receiver, load-detail pages and Success.
- **What to do:** Choose No at the auto-fill prompt to enter the remaining rows yourself.
- **Note:** Load estimates depend on available part history and are not guaranteed quantities.

### See which source answers Infor Visual lookups

Shell / Infor Visual | All operators | NEW-007

- **Before:** Infor Visual lookups relied on the live database without a title-bar source indicator.
- **Now:** Lookups try the live Infor Visual database first, then a saved copy if needed. The title-bar indicator shows V (live), C (saved copy), ? (checking) or ! (unavailable). Hover over it for details; the saved-data notice shows the last available refresh information.
- **Benefit:** Identify when lookup results may be older than live data.
- **Find it:** Application title bar, beside Search; Infor Visual lookup pages.
- **What to do:** Check the indicator before relying on a lookup during an outage.
- **Note:** A saved copy is not live data. Follow your approved support process when C or ! is shown.

![Comparison of the 6.0.0 title bar with no source indicator and the 7.0.0 title bar with the green V source pill beside Search.](images/illustration-cache-source.png)

Version 6.0.0 versus 7.0.0 title bar, showing the new V lookup-source indicator beside Search. Actual application capture, cropped and annotated.

### Search using multiple terms

Shared / Settings | All operators | NEW-011

- **Before:** Search treated your entry as a single filter.
- **Now:** Choose a separator for entering multiple search terms. Supported lists use the terms to match several pieces of text.
- **Benefit:** Narrow long lists using more than one detail from a row.
- **Find it:** Settings > Search; title-bar search and list filters.
- **What to do:** Set the separator in Search settings if you want to use multiple terms.

### Finish Dunnage entries on a completion page

Dunnage | Dunnage operators, Supervisors | NEW-012

- **Before:** Saving finished on the Review page, which also hosted the print card. Printing after a save could include older rows waiting in the queue.
- **Now:** Saving Non-Inventoried Labels opens a completion page showing whether the save succeeded, the loads saved, the save details and a Start New Entry action. Parts on the no-label list hide the print card, show that no printed label is required, and are written straight to history. Print Dunnage Label(s), Print Mini Dunnage Label(s), Print Master Dunnage Label(s) and Open in LabelView stay on the completion page and print only the loads from the save that just finished.
- **Benefit:** Confirm what was saved and print labels for that entry only.
- **Find it:** Non-Inventoried Labels > Save > completion page.
- **What to do:** Review the completion details, then print the labels or select Start New Entry.
- **Note:** Older queued labels remain available from Print Saved Labels.

### See the running version in the title bar

Shell / Startup | All operators, Supervisors | NEW-008

- **Before:** A version mismatch stopped startup and displayed a dialog.
- **Now:** The version indicator shows the running version in green when it matches the required database version, or red when it differs. Hover for both versions. A mismatch now warns you rather than blocking startup.
- **Benefit:** Identify the running version when reporting a problem.
- **Find it:** Application title bar, beside the Infor Visual source indicator.
- **What to do:** If the version is red, report both versions to your approved support contact.
- **Note:** A mismatch still requires review; opening the application does not confirm that every workflow is compatible.

![Comparison of the 6.0.0 title bar with no version pill and the 7.0.0 title bar with a red v7.0.0 badge beside the source indicator.](images/illustration-titlebar-status.png)

Version 6.0.0 versus 7.0.0 title bar, showing the running version pill in red on a mismatch. Actual application capture, cropped and annotated.

### Save and print reports as PDF files

Reporting | Supervisors, Office staff | NEW-009

- **Before:** Report preview did not provide a PDF export with a folder choice, and report printing used a separate custom print layout.
- **Now:** Export the report to PDF in a configured folder, or select Save PDF and Print to save the report and open your PDF reader's print dialog. Saved and printed report PDFs order every row by part name in A to Z order, keeping rows for the same part together. Reports use a portrait layout with summary cards, detail rows and Dunnage image cards.
- **Benefit:** Share or archive the report and print the same PDF, without creating it again in another application.
- **Find it:** Reporting > report preview.
- **What to do:** Choose Save as PDF to save only, or Save PDF and Print to save and open the print dialog.
- **Note:** The saved and printed PDF always uses part-name order; the report screen keeps its own grouping and sort choices.

## Updated workflows (16)

### Review print previews before sending a job

Shared / Printing | All operators | UPD-014

- **Before:** Large previews could stall, print controls were usable while loading, saved rows could print out of order and some printer paper or tray names did not match.
- **Now:** The Print button and other controls remain unavailable until the preview is ready. Large pages render as a whole, retain margins and print saved rows in their original entry order. Paper and tray names are matched to the printer. Print Saved Labels closes after printing; printing help is available in preview.
- **Benefit:** Review the page before sending a job, with the expected page order and paper settings.
- **Find it:** Shared Print Preview; Print Saved Labels and Print Master Label.
- **What to do:** Wait for the preview to finish, then confirm the printer, paper and tray.

![Cropped Print Preview toolbar and ready print controls above a sample label page.](images/illustration-print-preview.png)

Shared Print Preview toolbar, ready print controls and a cropped preview page in version 7.0.0. Actual application capture, cropped and annotated.

### Review and select saved labels more easily

Shared / Receiving / Dunnage / Volvo | Receiving operators, Dunnage operators, Volvo operators | UPD-004

- **Before:** Saved labels used a simpler row layout, and cut-out lot-code cards had limited setup.
- **Now:** Print Saved Labels uses a sortable, grouped table with package summaries, row details, totals and vendor search. Select the group checkbox to select or clear every row in that group. The preview closes after printing. Master labels include the part/date filters and package breakdown available from the shared Print Master Label action; marked lot-code cards stay on one page per lot.
- **Benefit:** Check quantities and select a complete group without selecting every row individually.
- **Find it:** Print Saved Labels; Print Master Label; Receiving lot-code card printing.
- **What to do:** Review the selected labels and totals before printing.

### Review queued labels before clearing them

Shared | Receiving operators, Dunnage operators, Volvo operators, Supervisors | UPD-012

- **Before:** The Clear Label Data confirmation did not list the labels being archived.
- **Now:** The confirmation dialog lists each queued item, quantity, owner, entry date, time and age. Holding Shift while selecting Clear Label Data expands the scope only for Admin or Developer roles, with a red confirmation. Without that permission, only the current operator's rows are cleared. Volvo's print row shows its two working actions.
- **Benefit:** Check what will be archived before confirming, including the scope of the operation.
- **Find it:** Receiving, Non-Inventoried Labels and Volvo > Clear Label Data.
- **What to do:** Review every listed row and the clear scope before confirming.
- **Note:** The queue is archived; clearing labels does not erase historical records.

![Cropped Clear Label Data dialog listing queued rows above the Clear and Cancel actions.](images/illustration-clear-label.png)

Clear Label Data confirmation listing queued rows, quantities, owners and entry times. Actual application capture, cropped and annotated.

### Find familiar controls across the application

Shared / Settings | All operators | UPD-011

- **Before:** Date filters, help buttons, tooltips, step cards and settings used different layouts.
- **Now:** Date-range selectors and help buttons follow a consistent design, with printing help in preview. Tooltips and the page header use a shared style; Settings displays its cards in four columns. Printing settings save printer and tray choices by print type and explain missing printer setup. Receiving and Volvo include protected Label Files controls. Receiving and Non-Inventoried Labels step cards share metadata strips, pill badges and full-width tiles that Tab visits in order; page margins and footers match across workflows. The Edit Mode column chooser reflows at narrower widths, and status messages use the shared success, warning and critical styles.
- **Benefit:** Find recurring controls and printing settings in predictable places.
- **Find it:** Settings > Printing, Receiving and Volvo; title bar, headers, date filters, step cards, footers and help buttons.

### Find and reprint saved labels with more detail

Reprint / Label Printing | Receiving operators, Supervisors | UPD-005

- **Before:** Reprint used older print handling and fewer filters. Some saved rows lost quantities, and some text searches failed.
- **Now:** Receiving, Non-Inventoried Labels and Volvo Reprint use the shared printing layouts. Filter by date range, location or how recently labels were saved; reprint a batch and see the owner. Archived quantities and lot markings are retained, and history text-search errors addressed by the update are corrected.
- **Benefit:** Find the intended labels and preserve their stored quantities when reprinting.
- **Find it:** Reprint pages in Receiving, Non-Inventoried Labels and Volvo.

### Clearer startup messages and more reliable closing and saving

Shell / Startup / Data | All operators | UPD-015

- **Before:** An unavailable database could delay startup, closing could leave the application running, pages could continue refreshing or saving after being left, and a failed receipt save did not make clear what had been stored.
- **Now:** Startup tries the backup database connection and displays a clear message if neither host is reachable. Closing the window exits the application within its configured time limit; the taskbar icon stays consistent. Receiving, Dunnage and Scanner stop background page updates when you leave, and labels saved together retain one batch timestamp. Saving a receipt counts a row as saved only after it is stored in the label list; a duplicate receipt row is flagged instead of being saved twice. A failed or cancelled save keeps your entries on screen for retry, and leaving Receiving asks before discarding pending work.
- **Benefit:** Recognize connection problems, keep labels saved in the same batch together and know when entries still need saving.
- **Find it:** Application startup, closing, label-saving and Receiving save workflows.
- **What to do:** If the database cannot be reached or a save reports a problem, follow the message and your approved support process.

### See key receiving details together in Load Entry

Receiving | Receiving operators | UPD-002

- **Before:** Receipt details, remaining quantity and location recommendations were spread around the page.
- **Now:** Part, PO and description appear together at the top. Number of Labels and Location are aligned side by side; Qty Remaining appears on the right. Recommended locations are aligned and show the location, activity date and on-hand quantity.
- **Benefit:** Check the receipt identity and compare locations before entering label details.
- **Find it:** Receiving > Load Entry.
- **What to do:** Select a recommended location if it is appropriate for the receipt.

![Cropped Load Entry card with numbered callouts around part and PO metadata, Qty Remaining, Number of Labels and Location fields, and Recommended Locations.](images/illustration-load-entry.png)

Load Entry in version 7.0.0 with callouts for metadata, Qty Remaining, aligned inputs and Recommended Locations. Actual application capture, cropped and annotated.

### Find receipts in By Receiver and retain entry mode

Receiving | Receiving operators | UPD-001

- **Before:** By Receiver searched fewer columns, and Start New Entry did not always retain the receipt mode.
- **Now:** Search across the visible columns, including PO, vendor, location, quantity and received date. The redesigned table and centered search field are easier to scan. Start New Entry retains the receipt mode. Labels from one save share a timestamp to keep them grouped. A slow search that finishes after you move on is ignored, so a selection always applies to the result on screen.
- **Benefit:** Find the receipt and continue entering loads without reselecting the mode.
- **Find it:** Receiving > By Receiver.

### Reconcile receiving transactions more accurately

Receiving Validator / Reconciliation | Receiving leads, Supervisors | UPD-007

- **Before:** Direct receipts could be missed. Transfers unrelated to a receipt, earlier-day transfers or out-of-order transactions could produce misleading totals.
- **Now:** Needs Attention identifies an owner. Direct and forwarded receipts are matched to the location the material reached. Related transfers are limited to the group's received quantity for that day. The validator follows movement from the receipt location in time order and restores the page header.
- **Benefit:** Review more accurate receiving reconciliation results, particularly when material is transferred.
- **Find it:** Receiving Validator > reconciliation groups and Needs Attention.
- **What to do:** Review flagged receipts and confirm the destination before acting.

![Cropped Receiving Validator day view with outcome filter, grouped lines and the detail pane for an Unchanged line.](images/illustration-reconciliation.png)

Receiving Validator outcome filter and a reconciliation line showing Saved location and Visual says. Actual application capture, cropped and annotated.

### Share Heat / Lot presets while preserving capitalization

Receiving / Heat-Lot | Receiving operators, Supervisors | UPD-013

- **Before:** Presets could not be edited from the page, and custom capitalization could change.
- **Now:** Enter a preset name on the page; it becomes available to other terminals on their next visit. The saved capitalization is retained. Heat / Lot Management uses the common date-range selector and shows the supplier name instead of its Infor Visual identifier.
- **Benefit:** Use consistent preset names across terminals and identify the supplier in the lot list.
- **Find it:** Receiving > Heat / Lot Management; Receiving preset fields.

### Identify Dunnage parts using images

Dunnage | Dunnage operators | UPD-003

- **Before:** Cards did not show embedded pictures or enlarged previews with captions. Type sorting did not account for active labels.
- **Now:** Type, part and Search by Image cards show embedded pictures that fill their card. Hold Shift and select a card to enlarge its picture with the part and category caption inside the image card. Search by Image uses a four-by-two grid and a placeholder for missing photos. Type sorting includes active label rows; current inventory status determines label eligibility. Clear Label Data also displays entry time and age.
- **Benefit:** Recognize parts visually and find relevant Dunnage types more easily.
- **Find it:** Non-Inventoried Labels > type selection, part selection and Search by Image.
- **What to do:** Hold Shift while selecting a pictured card to inspect the larger image.

![Cropped Non-Inventoried Labels Search by Image grid beside the enlarged part photo card showing its part and category caption.](images/illustration-dunnage-cards.png)

Search by Image picture grid and the Shift+click enlarged card with its part and category caption. Actual application capture, cropped and annotated.

### Keep typed Dunnage quantities and PO numbers

Dunnage / Reporting | Dunnage operators, Supervisors | UPD-016

- **Before:** Advancing between Dunnage quantity boxes with a keyboard shortcut could save an earlier value such as 1 instead of the quantity just typed. The Dunnage history report could also show a blank PO number.
- **Now:** Whole-number quantities update as you type and are committed before Next or Previous runs. Returning to Quantity Entry shows the quantities you entered, and the Dunnage history report returns the saved PO number for each load.
- **Benefit:** Dunnage labels, totals and reports match the quantities and PO numbers you entered.
- **Find it:** Non-Inventoried Labels > Quantity Entry; Dunnage history report and reporting.
- **What to do:** Enter quantities as usual and use Next or the keyboard shortcut to continue.

### Edit Volvo discrepancies and review clearer previews

Volvo | Volvo operators, Supervisors | UPD-010

- **Before:** A filed discrepancy could not be edited. Shipment preview dialogs used an older layout.
- **Now:** Select Edit on a filed discrepancy to reopen it with the current expected count and note. Generated Label Data and Email Preview align numeric columns and shorten long descriptions and recipients on screen while preserving full values when copied. Shipment cards and the Add Part dialog use the updated layout.
- **Benefit:** Correct a discrepancy before sending and read previews when window space is limited.
- **Find it:** Volvo > Shipment Entry > File Discrepancy; Generated Label Data and Email Preview.
- **What to do:** Select Edit on the affected discrepancy to review or correct its details.

### Use clearer Scanner Workbench and Settings controls

Scanner | Receiving operators, Material handlers | UPD-009

- **Before:** Scanner used simpler cards and quantity entry. Select All and Select None did not consistently update the location-range checkboxes.
- **Now:** Workbench and Settings use grouped cards and profile controls. Location lookup has a pin icon; the active edit row is highlighted. Quantity entry accepts calculations. Select All and Select None update location checkboxes, date filters use the common selector and leaving a page stops its background updates.
- **Benefit:** Identify the active row and select locations with fewer entry mistakes.
- **Find it:** Scanner > Workbench and Settings.
- **Note:** The Scanner History tab was removed; see the Removed section.

![Cropped Scanner Workbench location controls beside the stock-location picker listing parts and quantities with Select All.](images/illustration-scanner-controls.png)

Scanner location mode and the Parts at RECV stock-location picker with Select All. Actual application capture, cropped and annotated.

### Read and print more detailed reports

Reporting | Supervisors, Office staff | UPD-008

- **Before:** Reports used an older preview dialog and layout, and the Options window clipped settings on narrower screens.
- **Now:** Portrait reports include summary cards, individual detail rows and Dunnage pictures. A common date-range selector stays open when a quick preset is selected, and the document title identifies the report rather than the preview. The Options window expands with the window so its area switches, row order, column choices and Select All / None fit without clipping. The report page shows its area count once in the header, and reporting preferences save once per change.
- **Benefit:** Compare totals with individual records in a print-friendly layout and reach every report option.
- **Find it:** Reporting > preview and PDF.

![Cropped Print Labels Reporting group beside the End of Day Reports page with its date range selector and report areas.](images/illustration-reporting.png)

Print Labels Reporting group and the End of Day Reports date range and area selection. Actual application capture, cropped and annotated.

### Find Stock & Supply and review Transaction Sheets

Stock & Supply / Transaction Sheet | Supervisors, Office staff | UPD-006

- **Before:** The page was called Material Availability Board. Transaction Sheets used one column without received-label counts.
- **Now:** The renamed Stock & Supply page defaults the receipt date to today, uses the common date-range selector and supports the Scanner-style search. Reports print as paginated documents. Transaction Sheets use two columns of parts, blank cards to complete a short last page and received-label counts.
- **Benefit:** Review the current day's supply information and compare receipt totals on printed sheets.
- **Find it:** Extra Tools > Stock & Supply; Print Labels > Reporting and Analysis.
- **What to do:** Use Stock & Supply instead of Material Availability Board. Adjust the date range for older receipts.

## Removed features (2)

### Receiving Label Overlay window removed

Receiving | Receiving operators, Supervisors | REM-002

- **Before:** Label Overlay listed tags and cut-out card sheets and had its own printer setup.
- **Now:** Label Overlay and its advanced settings are removed. Receiving Print Label, Print Saved Labels and lot-code cards use the shared Print Preview.
- **Impact:** Printing now uses the same preview and printer settings as other workflows.
- **Find it:** Receiving > Print menu / saved labels / lot-code card printing; Settings > Printing.
- **What to do:** Use the receiving Print action or Print Saved Labels instead of Label Overlay. Select a printer and tray if prompted.
- **Note:** Cut-out lot-code card printing remains available through the lot-code card print action.

![Cropped 6.0.0 Label Overlay tabs above the 7.0.0 Receiving Print menu and shared Print Preview.](images/illustration-label-overlay-removed.png)

The removed 6.0.0 Label Overlay window compared with the 7.0.0 Print menu and shared Print Preview. Actual application capture, cropped and annotated.

### Scanner History tab removed

Scanner | Receiving operators, Material handlers | REM-001

- **Before:** Scanner showed Workbench, History and Settings. History listed completed Scanner sessions.
- **Now:** Scanner shows Workbench and Settings only. The History tab and page are no longer available.
- **Impact:** Earlier sessions can no longer be looked up through that tab.
- **Find it:** Scanner > Workbench or Settings.
- **What to do:** Use Workbench for current transactions. For prior-session information, follow your approved supervisor or support process.
- **Note:** No replacement history view has been confirmed. Removing the view does not establish that records were deleted.

![Before and after crops of Scanner navigation; the 6.0.0 History tab is outlined and struck through, while 7.0.0 shows only Workbench and Settings.](images/illustration-scanner-nav-removed.png)

Scanner navigation in 6.0.0 with the History tab crossed out, compared with 7.0.0 Workbench and Settings only. Actual application capture, cropped and annotated.

