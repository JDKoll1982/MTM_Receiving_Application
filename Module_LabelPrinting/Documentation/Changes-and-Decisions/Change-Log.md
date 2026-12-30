# Change Log

Last Updated: 2026-12-29

## 2026-12-29 - Master label prints multiple part / PO lines

- **Multi-line master label.** The master label replaces its single giant Part ID and Quantity blocks with a `PART ID | QUANTITY | PO NUMBER` table plus a `TOTAL` line; each row prints one distinct part and PO pair with its quantity rounded up. Row text shrinks to fit up to ten lines; more lines continue on further balanced sheets carrying a `Sheet x of y` marker and the same total.
- **Divided footer.** A centre rule divides the footer: `Label Created on`, the package summary and `Vendor` share one text style on the left (spread to the bottom edge), and `Created By` with the operator number is centred in the right block. Barcodes are removed.
- Files: `Labels/Master/Label_MasterTemplate.cs`, `Models/Model_MasterLabelContent.cs`.
- Tests: `LabelMasterTemplateTests`.

## 2026-12-29 - Heat / Lot Management Report modal uses the shared date range control

- **Date range next to the part picker.** The Heat / Lot Management Report modal replaces the "Limit by dates" checkbox and inline date pickers with the shared date range flyout button placed to the right of the Part combo box. The range defaults to the last three months and is always sent with the report request.
- Files: `Dialogs/Dialog_LabelPrinting_HeatLotReport.xaml`, `Dialogs/Dialog_LabelPrinting_HeatLotReport.xaml.cs`, `ViewModels/ViewModel_LabelPrinting_HeatLotReportDialog.cs`.
- Tests: `ViewModel_LabelPrinting_DocumentDialogsTests` covers the default last-three-months range, range text, clearing dates, and backwards-range validation.

## 2026-12-28 - Print Labels card artwork restored to color

- **Color artwork restored.** The 14 Print Labels card illustrations under `Assets/Icons/PrintLabels/` are back to their full-color artwork.
- Files: `Assets/Icons/PrintLabels/*.png`.

## 2026-12-28 - Print Labels analysis cards open ShipRec Tools and monochrome card artwork

- **Analysis cards open their working pages.** Delivery Schedule and Receiving Analytics open their ShipRec Tools pages, while Stock & Supply Report (Part Dossier) and Stock & Supply Transaction Sheet open the Stock & Supply tool without a modal. The ShipRec Tools page activates the requested tool after its header is wired, so the tool's back action survives navigation.
- **Monochrome card artwork.** The 14 Print Labels card illustrations under `Assets/Icons/PrintLabels/` are black and white.
- Files: `Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs`, `Module_ShipRec_Tools/Contracts/IService_ShipRecTools_Navigation.cs`, `Module_ShipRec_Tools/Services/Service_ShipRecTools_Navigation.cs`, `Module_ShipRec_Tools/ViewModels/ViewModel_ShipRecTools_Main.cs`, `Module_ShipRec_Tools/Views/View_ShipRecTools_Main.xaml.cs`, `Assets/Icons/PrintLabels/*.png`.
- Tests: `ViewModel_LabelPrinting_OtherLabelsGateTests`, `ViewModel_ShipRecTools_MainTests`.

## 2026-12-28 - Print Labels directory becomes a graphical card dashboard

- **Graphical card dashboard.** The Print Labels hub replaces its collapsed expander panels with five always-visible groups of native button cards. The wide layout places Location Labels, Saved & Reprint, and Reporting in the left column and Analysis and Utilities in the right column; below 1,120 effective DIPs of hub content width the same cards stack in one column in catalog order (Location Labels → Saved & Reprint → Reporting → Analysis → Utilities). The page heading is now `Choose what to print` with `Select a card to print labels or generate a report.` beneath it.
- **Card artwork and states.** Each card uses a 96 × 96 packaged illustration from `Assets/Icons/PrintLabels/`, a bold title, a secondary description, and an enabled-only chevron. Disabled cards keep their existing `DisabledReason` tooltip and help text, are genuinely disabled, dim their artwork and text, and hide the chevron.
- **Catalog presentation.** Added a URI-to-image-source converter and presentation-only `PrimaryPanels`/`SecondaryPanels` projections over the existing catalog panels; gate application still updates the same panel and item instances. Updated catalog descriptions to the concise approved card copy.
- Files: `Module_LabelPrinting/Views/View_LabelPrinting_OtherLabels.xaml(.cs)`, `Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs`, `Module_LabelPrinting/Models/Model_PrintLabelsItem.cs`, `Module_LabelPrinting/Helpers/Helper_PrintLabelsCatalog.cs`, `Module_Core/Converters/Converter_UriToImageSource.cs`, `MTM_Receiving_Application.csproj`, `Assets/Icons/PrintLabels/*.png`.
- Tests: `Helper_PrintLabelsCatalogTests`, `ViewModel_LabelPrinting_OtherLabelsGateTests`, `Model_PrintLabelsItemTests`.

## 2026-12-28 - Non-Inventoried Book modal gains select-all toggle

- **Select all / Deselect all button.** The Non-Inventoried Book modal now has a button above the part list that selects every part currently shown by the type and search filters, or clears them when all are selected. The label switches between `Select all` and `Deselect all` and stays disabled when the filters show no parts.
- Files: `Dialogs/Dialog_LabelPrinting_NonInventoriedBook.xaml`, `ViewModels/ViewModel_LabelPrinting_NonInventoriedBookDialog.cs`.
- Tests: `ViewModel_LabelPrinting_DocumentDialogsTests` covers toggling all visible parts, filtered selection, and label state after individual ticks.

## 2026-12-28 - Dunnage tag walled notice fills the lower-left card

- **Walled notice is now two centred lines.** The dunnage tag's `ODC4 Textbox` fills the entire lower-left card beneath the status band and prints `Double` / `Walled` (or `Single` / `Walled`) on two centred lines at 14 mm cap height instead of a small flush-left bottom line.
- Files: `Labels/Dunnage/Label_DunnageTemplate.cs`.
- Tests: `LabelDunnageTemplateTests` pins the full-card frame, centre alignment, cap height and two-line text.

## 2026-12-18 - Main window search covers print features

- **Print feature aliases.** The title-bar search now finds every Print Labels panel item and the print actions on the Receiving, Non-Inventoried, Volvo, Reprint, Reporting, and Extra Tools pages by name. Files: `MainWindow.Search.cs`.
- Tests: `SearchDestinationCatalogTests`.

## 2026-12-18 - Send To Vits Drive and Expo Drive presets on Message Label

- **Send To checkboxes.** Checking **Send To (Vits Drive)** or **Send To (Expo Drive)** fills Line 1 with `Send To` and Line 2 with the drive name, locks both lines and the bottom label ComboBox to `Attention`, and leaves the Attention text box open so the operator can still enter who it is for. The two drive options are mutually exclusive; unchecking restores the previous message lines, bottom label, and bottom text.
- **Message preview concurrency fix.** The cached label image is now drawn under a per-image lock and decoded from memory, so quick preview refreshes such as ticking a Send To checkbox no longer throw GDI+ `Object is currently in use elsewhere`.
- Files: `Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_MessageLabelDialog.cs`, `Module_LabelPrinting/Dialogs/Dialog_LabelPrinting_MessageLabel.xaml`, `Module_LabelPrinting/Services/Helper_LabelPageRenderer.cs`.
- Tests: `ViewModel_LabelPrinting_DocumentDialogsTests`, `Helper_LabelPageRendererImageCacheTests`.

## 2026-12-18 - Message Label preview, bottom-line choices and PO vendor

- **Live preview in the Message Label modal.** The dialog now shows a rendered preview of the tag, updating as the message, bottom line, quantity and box count change, using the same preview card style as the location label pages.
- **Bottom label is now a choice.** The bottom line selector is a ComboBox between `Attention` and `PO Number`. Attention prints `Attention: {text}`. PO Number validates the entered PO against Infor Visual before printing, prints `PO Number: {PO}` and adds `Vendor: {vendor}` on the label when the PO exists; a missing or invalid PO blocks printing with a message.
- **Clearer tag header.** The header caption changed from `MESSAGE` to `MATERIAL TAG`.
- Files: `Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_MessageLabelDialog.cs`, `Module_LabelPrinting/Dialogs/Dialog_LabelPrinting_MessageLabel.xaml(.cs)`, `Module_LabelPrinting/Labels/Message/Label_MessageTemplate.cs`, `Module_LabelPrinting/Models/Model_MessageLabelContent.cs`, `Module_LabelPrinting/Models/Model_PrintLabels_MessageLabelInput.cs`, `Module_LabelPrinting/Helpers/Helper_PrintLabelsDocumentInputs.cs`, `Module_LabelPrinting/Contracts/IService_LabelPrinting.cs`, `Module_LabelPrinting/Services/Service_LabelPrinting.cs`, `Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs`.
- Tests: `LabelMessageTemplateTests`, `Helper_PrintLabelsDocumentInputsTests`, `ViewModel_LabelPrinting_DocumentDialogsTests`, `Service_LabelPrintingTests`.

## 2026-12-18 - MTM Raffle Label for raffle dunnage loads

- **Raffle loads print a dedicated 6 x 4 label.** When a non-inventoried load's dunnage type is `Raffle`, `PreviewDunnageMiniLabelsAsync` routes it to `Label_RaffleTemplate` instead of the miniature dunnage tag, so it keeps printing from the Non-Inventoried Mini Dunnage workflow and uses the same `mini-labels` printer setup (including mixed runs with other dunnage loads).
- **Raffle tag contents.** The tag shows the MTM logo, a bold `RAFFLE PRIZE` header, the item, quantity, PO number, who received it, the date/time, and a `RAFFLE PRIZE - NO INVENTORY REQUIRED` footer. It no longer prints the dunnage UDC lines. The gift box graphic is `Assets/RaffleGift.png` (Apache-2.0 Android Emoji wrapped gift, Copyright © 2012 Google; license notice in `Assets/RaffleGift.LICENSE.txt`).
- **Empty synthetic UDC slots no longer print.** `Helper_DunnageLabelContent.ReadUdcs` now emits only the slots that hold a value when a dunnage type declares no custom fields, so a type without fields cannot print blank `UDC1:` lines.
- Files: `Module_LabelPrinting/Labels/Raffle/Label_RaffleTemplate.cs`, `Module_LabelPrinting/Services/Service_LabelPrinting.cs`, `Module_LabelPrinting/Services/Helper_LabelPurchaseOrderLine.cs`, `Module_Dunnage/Helpers/Helper_DunnageLabelContent.cs`, `Assets/RaffleGift.png`, `Assets/RaffleGift.LICENSE.txt`, `MTM_Receiving_Application.csproj`.
- Tests: `LabelRaffleTemplateTests`, `Service_LabelPrintingTests`, `Helper_DunnageLabelContentTests`.

## 2026-12-18 - MTM Message Label added to Print Labels

- **New MTM Message Label.** Redesigned from the LABELVIEW `Misc - 6 x 9 Message ver. 1.0` label with the MTM logo header, bold Arial message type and a footer inside safe margins. It reproduces the label's behavior: one large message line, two half-height lines, or a `CO-`/`WO-` Line 1 that prints `CO Number` / `Work Order Number` above the full number; the optional bottom-left box-count line `{BoxName}: {n} of {total}` and bottom-right `{BottomLabel}: {Attention}` line; and How Many labels numbered from 1. It prints on the shared `mini-labels` print type.
- **Message Label modal.** The Utilities panel on Print Labels has a new Message Label button that opens a modal for Line 1, optional Line 2, bottom label (default `Attention`), attention text, How Many, and the Box Count checkbox with box name. Validation requires a message line, a box name when box count is on, and a count from 1 to 50.
- Files: `Module_LabelPrinting/Labels/Message/Label_MessageTemplate.cs`, `Models/Model_MessageLabelContent.cs`, `Models/Model_PrintLabels_MessageLabelInput.cs`, `Dialogs/Dialog_LabelPrinting_MessageLabel.xaml(.cs)`, `ViewModels/ViewModel_LabelPrinting_MessageLabelDialog.cs`, `Contracts/IService_LabelPrinting.cs`, `Services/Service_LabelPrinting.cs`, `Helpers/Helper_PrintLabelsCatalog.cs`, `Helpers/Helper_PrintLabelsDocumentInputs.cs`, `ViewModels/ViewModel_LabelPrinting_OtherLabels.cs`, `Module_Shared/Settings/LabelCatalog.cs`, `MainWindow.Search.cs`.
- Tests: `LabelMessageTemplateTests`, `LabelCatalogTests`, `Helper_PrintLabelsCatalogTests`, `Helper_PrintLabelsDocumentInputsTests`, `ViewModel_LabelPrinting_DocumentDialogsTests`.

## 2026-12-18 - Print Labels page trimmed to five panels

- **Receiving Labels, Non-Inventoried Labels, and Volvo Labels panels removed from the Print Labels page.** The page now lists Location Labels, Saved & Reprint, Reporting, Analysis, and Utilities. The label buttons from the removed panels stay available from their own Receiving, Non-Inventoried, and Volvo workflow pages and shell print menus.
- Files: `Module_LabelPrinting/Helpers/Helper_PrintLabelsCatalog.cs`, `ViewModels/ViewModel_LabelPrinting_OtherLabels.cs`, `Views/View_LabelPrinting_OtherLabels.xaml.cs`.
- Tests: `Helper_PrintLabelsCatalogTests`, `Helper_PrintLabelsGateTests`, `ViewModel_LabelPrinting_OtherLabelsGateTests`.

## 2026-12-17 - Print Labels directory page and document modals

- **Other Labels is now Print Labels.** The main navigation button, page heading, header back tooltip (`Back to Print Labels`), and search catalog label/aliases now read `Print Labels`; the route tag `OtherLabelsPage` is unchanged.
- **Collapsible directory panels replace the square cards.** Eight collapsed Expander panels (Receiving Labels, Non-Inventoried Labels, Volvo Labels, Location Labels, Saved & Reprint, Reporting, Analysis, Utilities) hold one button per label or document. No Lookup panel; Outside Service History and PO Line Spec Search are excluded.
- **Label actions reuse the existing workflows.** Receiving/Non-Inventoried/Volvo/Reprint navigate through the main window route navigation; Master Label and Saved Labels open fresh per use; Lot Code Cards opens for saved receiving rows carrying a marking; Blank Labels prints the chosen type and count; Mini Part Labels opens its window. Rack, Home Location, and Die Location pages are hosted inside the page with the requested tab selected and a `Back to Print Labels` header action.
- **Gate evaluation mirrors the workflows.** Master Receiving, Master Non-Inventoried, Master Volvo, Mini Part Labels, and Volvo Label require a signed-in operator; Lot Code Cards requires a saved receiving row with a lot and shape code for an enabled lot-marking part; Print Saved Labels buttons require queue rows. Disabled buttons carry a tooltip with the reason, and failures disable only the affected buttons.
- **Seven document modals.** End of Day Report (saved Reporting row display mode, columns, and sort applied), Delivery Schedule, Receiving Analytics (with rendered chart), Stock & Supply Report (Part Dossier), Stock & Supply Transaction Sheet (per-part quantity and skids/packages received in the receipt window), Heat / Lot Management Report (saved ledger columns/sort), and Non-Inventoried Book. Each validates inputs and opens the shared print preview with `PrintTypeCatalog.NormalPrintPaperKey`; no Save PDF.
- **Safe route navigation seam.** `IService_Window.NavigateToRouteTagAsync` delegates to the main window's route navigation so scanner allow-list, draft clearing, nav selection, and leave confirmation stay in one place.
- Files: `Module_LabelPrinting/Helpers/Helper_PrintLabelsCatalog.cs`, `Helper_PrintLabelsGate.cs`, `Helper_PrintLabelsDocumentInputs.cs`, `Helper_PrintLabelsLabelRows.cs`, `Helper_PrintLabels_Documents.cs`, `Module_LabelPrinting/Models/Model_PrintLabels*.cs`, `Module_LabelPrinting/Contracts/IService_LabelPrinting_PrintDocuments.cs`, `Module_LabelPrinting/Services/Service_LabelPrinting_PrintDocuments.cs`, `Module_LabelPrinting/Dialogs/Dialog_LabelPrinting_*.xaml(.cs)`, `Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_*Dialog.cs`, `Module_LabelPrinting/ViewModels/ViewModel_LabelPrinting_OtherLabels.cs`, `Module_LabelPrinting/Views/View_LabelPrinting_OtherLabels.xaml(.cs)`, `Module_LabelPrinting/Views/View_LabelPrinting_HomeLocation.xaml(.cs)`, `Module_Core/Contracts/Services/IWindowService.cs`, `Module_Core/Services/Service_Window.cs`, `MainWindow.xaml`, `MainWindow.Search.cs`, `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`, `Module_ShipRec_Tools/Contracts/IService_Tool_MaterialAvailabilityBoard.cs`, `Module_ShipRec_Tools/Services/Service_Tool_MaterialAvailabilityBoard.cs`.
- Tests: `Helper_PrintLabelsCatalogTests`, `Helper_PrintLabelsGateTests`, `Helper_PrintLabelsDocumentInputsTests`, `Helper_PrintLabelsLabelRowsTests`, `Helper_PrintLabels_DocumentsTests`, `Service_LabelPrinting_PrintDocumentsTests`, `ViewModel_LabelPrinting_OtherLabelsGateTests`, `ViewModel_LabelPrinting_DocumentDialogsTests`.

## 2026-12-17 - Home Location range search and list actions

- **Hub card renamed.** The Other Labels hub card and its page header now read `MTM Home / Die Location Labels`, naming both tabs.
- **Show by Range on the Home Location tab.** A Start Location and Stop Location pair reuses the rack label's range rules (normalisation, same-prefix validation, reversed-bound swap, 99-location ceiling) and searches the receiving app's non-inventoried parts for saved home locations inside that range. Each distinct location is checked against Infor Visual; matches are added to the list sorted by location then part number, existing rows are skipped, and locations not found in Infor Visual are marked Invalid location with a message naming them.
- **Clear List on both tabs.** The Labels to print card on the Home Location and Die Location tabs now has a Clear List button that removes every row and the preview while leaving the typed inputs and range boxes as they are. The Clear button still resets the whole form.
- Files: `Contracts/IService_LabelHomeLocation.cs`, `Services/Service_LabelHomeLocation.cs`, `ViewModels/ViewModel_LabelPrinting_HomeLocation.cs`, `Views/View_LabelPrinting_HomeLocation.xaml`, `Views/View_LabelPrinting_HomeLocation.xaml.cs`, `ViewModels/ViewModel_LabelPrinting_DieLocation.cs`, `Views/View_LabelPrinting_DieLocation.xaml`.
- Tests: `Service_LabelHomeLocationTests`, `ViewModel_LabelPrinting_HomeLocationTests`, `ViewModel_LabelPrinting_DieLocationTests`.

## 2026-12-17 - MTM Die Location Label tab

- **New Die Location tab on the MTM Home Location Label page.** The page now has Home Location and Die Location tabs sharing the same dark-mode card layout, button styling, status badges and live Label Preview panel. The preview updates for one, two, three or four dies.
- **Infor Visual mapping.** Part numbers, dies and die locations come strictly from Infor Visual: `PART.USER_1` on the manufactured part names its die (`FGT#`), the die is a `PART` row with `TOOL_OR_FIXTURE = 'Y'`, and that die row's `USER_2` holds the die location. The mapping was verified against MTMFG. Sources: `Database/InforVisualScripts/Queries/36_GetPartDie.sql` and `37_GetDiesInLocationRange.sql`.
- **Blocked parts.** A part with no associated die, the placeholder die `FGT0001-01` ("Die still needs location"), a die with no location, or a die location that does not exist in warehouse `002` is refused before it reaches the list, with a clear message naming the reason.
- **Show by Range.** Reuses the rack label's location-range rules and Start/Stop fields, including normalization, same-prefix validation, reversed-bound swap and the 99-location ceiling, then returns every printable part/die whose die location falls inside the range.
- **Grouping and two label templates.** Entries sharing a die location are grouped onto one 6 x 4 label up to four dies per label and split onto an additional label beyond four. One die uses the single-die layout with a large right-hand arrow box; two dies use two full-width rows; three dies put the first two across the top row with the third spanning both columns along the bottom row; four dies use a 2 x 2 grid. A location holding more than four dies becomes a second label (and third, fourth and so on) carrying the remaining dies. The table's `# of Dies` column shows only the count, with the part numbers and FGT numbers on its tooltip. No barcodes; MTM logo, black `DIE LOCATION` banner, a divider under the header, and the rack-height arrow rule (0 = down, 1 = up, other = none). Prints on the shared `mini-labels` print type.
- Files: `Labels/DieLocation/Label_DieLocationTemplate.cs`, `Models/Model_DieLocationEntry.cs`, `Models/Model_DieLocationPartEntry.cs`, `Models/Model_DieLocationLabel.cs`, `Services/Helper_DieLocationGrouping.cs`, `Contracts/IService_LabelDieLocation.cs`, `Services/Service_LabelDieLocation.cs`, `Services/Service_LabelPrinting.cs`, `Contracts/IService_LabelPrinting.cs`, `ViewModels/ViewModel_LabelPrinting_DieLocation.cs`, `Views/View_LabelPrinting_DieLocation.xaml`, `Views/View_LabelPrinting_HomeLocation.xaml`, `Views/View_LabelPrinting_HomeLocation.xaml.cs`, `Module_Core/Models/InforVisual/Model_InforVisualPartDie.cs`, `Module_Core/Models/InforVisual/Model_InforVisualDieLocationRow.cs`, `Module_Core/Contracts/Services/IService_InforVisual.cs`, `Module_Core/Data/InforVisual/Dao_InforVisualConnection.cs`, `Module_Core/Services/Database/Service_InforVisualConnect.cs`, `Database/InforVisualScripts/Queries/36_GetPartDie.sql`, `Database/InforVisualScripts/Queries/37_GetDiesInLocationRange.sql`, `Module_Shared/Settings/LabelCatalog.cs`.
- Tests: `LabelDieLocationTemplateTests`, `Helper_DieLocationGroupingTests`, `Service_LabelDieLocationTests`, `ViewModel_LabelPrinting_DieLocationTests`, `LabelCatalogTests`.

## 2026-12-17 - MTM Home Location Label

- **New `MTM Home Location Label` card on the Other Labels hub.** The 6 x 4 inch page has a Part Number(s) autosuggest, a Home Location box, Add to List / Update, Preview & Print and Clear, plus a table of part number, location and status (Ready, Needs location, Invalid location) and a preview of the selected label.
- **Parts are resolved across both owning lists.** The autosuggest and Add to List check the receiving app's non-inventoried parts first and then Infor Visual; a part in both lists is treated as the non-inventoried part. A part in neither cannot be used, and a part added twice is skipped with a message.
- **Locations follow the rack label's rules and save back to non-inventoried parts.** Home locations auto-normalise on blur and must exist in Infor Visual (warehouse `002`), exactly like the rack label. A non-inventoried part's home location is saved as soon as a valid location is entered or changed; Infor Visual parts use the location on the label without writing back to the app database. Selecting a row loads it into the boxes to edit, and the button becomes Update.
- **Label layout from the operator's mockup.** `Label_HomeLocationTemplate` draws the MTM logo, the black HOME LOCATION banner, the part number, the location and a solid block arrow in its box when the location's rack-height digit asks for one (1 = up, 0 = down); when there is no arrow the box is left off entirely. There are no barcodes on this label. It prints on the shared `mini-labels` print type with the other 6 x 4 inch labels.
- Files: `Labels/HomeLocation/Label_HomeLocationTemplate.cs`, `Models/Model_HomeLocationContent.cs`, `Models/Model_HomeLocationLabelRow.cs`, `Models/Enum_HomeLocationStatus.cs`, `Models/Model_HomeLocationPartSuggestion.cs`, `Models/Model_HomeLocationPartResolution.cs`, `Models/Model_LabelElements.cs`, `Contracts/IService_LabelHomeLocation.cs`, `Services/Service_LabelHomeLocation.cs`, `Services/Helper_LabelPageRenderer.cs`, `Services/Service_LabelPrinting.cs`, `Contracts/IService_LabelPrinting.cs`, `ViewModels/ViewModel_LabelPrinting_HomeLocation.cs`, `ViewModels/ViewModel_LabelPrinting_OtherLabels.cs`, `Views/View_LabelPrinting_HomeLocation.xaml`, `Views/View_LabelPrinting_OtherLabels.xaml`, `Module_Shared/Settings/LabelCatalog.cs`.
- Tests: `LabelHomeLocationTemplateTests`, `Service_LabelHomeLocationTests`, `ViewModel_LabelPrinting_HomeLocationTests`, `LabelCatalogTests`.

## 2026-12-17 - MTM Rack Label and the Other Labels hub

- **New MTM Rack Label page and Other Labels hub.** A new `Other Labels` main-navigation item opens a square-card hub; its `MTM Rack Label` card opens a page with a Location Range / Single Location toggle, full-location entry with blur normalization and Infor Visual checks, a live table of generated labels and the selected row's label thumbnail.
- **Range rules match the decoded label.** Start and Stop must share the same rack, bay and height prefix; only the final number changes; reversed bounds swap; at most 99 labels print per run; missing Infor Visual locations block the preview and are named on screen.
- **Code 39 and the MTM logo.** `Helper_Code39` encodes the rack location as Code 39, and `Label_RackLabelTemplate` reproduces the 6 x 4 inch layout with the MTM logo added above the barcode and the arrows driven by the middle rack-height digit.
- **Shared 6 x 4 printer setup.** The rack label uses the `mini-labels` print type, so it prints on the same configured printer as every other 6 x 4 inch label; printing goes through the shared preview with no reprint history or print-again action.
- **Page layout fits the window.** The generated-label table is a `ListView` with a matching header row instead of a star-sized `DataGrid`, so the form fields, status column and preview card stay inside the page width.
- Files: `Labels/RackLabel/Label_RackLabelTemplate.cs`, `Services/Helper_Code39.cs`, `Services/Helper_RackLabelLocation.cs`, `Services/Service_LabelRack.cs`, `ViewModels/ViewModel_LabelPrinting_OtherLabels.cs`, `ViewModels/ViewModel_LabelPrinting_RackLabel.cs`, `Views/View_LabelPrinting_OtherLabels.xaml`, `Views/View_LabelPrinting_RackLabel.xaml`, `Module_Shared/Settings/LabelCatalog.cs`, `MainWindow.xaml`, `MainWindow.Search.cs`.
- Tests: `Helper_Code39Tests`, `Helper_RackLabelLocationTests`, `LabelRackLabelTemplateTests`, `Service_LabelRackTests`, `ViewModel_LabelPrinting_RackLabelTests`, `LabelCatalogTests`, `PrintTypeCatalogTests`.

## 2026-12-17 - Cut-apart miniature part label sheets

- **New `MiniPart` label template prints four 3 x 2 inch cut labels on one 6 x 4 inch mini label.** Each cut label carries the MTM logo and the part ID, centred with a quarter-inch side margin, and dashed cut guides run down the vertical and horizontal dividers.
- **Quantities are cut label counts, packed four per sheet.** `CreateSheets` expands each line by its quantity (rounded up) and packs the labels in line order; a quantity of fifty produces twelve four-up sheets and one two-up sheet.
- **One service entry, one catalog entry.** `IService_LabelPrinting.PreviewMiniPartLabelSheetsAsync` prints through the normal mini-label setup and preview, and `LabelCatalog.MiniPartLabelKey` registers the label on the `mini-labels` print type.
- Files: `Labels/MiniPart/Label_MiniPartLabelTemplate.cs`, `Models/Model_MiniPartLabelContent.cs`, `Services/Service_LabelPrinting.cs`, `Contracts/IService_LabelPrinting.cs`, `Module_Shared/Settings/LabelCatalog.cs`.
- Tests: `LabelMiniPartLabelTemplateTests`, `LabelCatalogTests`.

## 2026-12-15 - Blank writable labels for system-down use

- **Blank label layouts replace data fields with writing lines.** `Label_BlankTemplate` draws Receiving, Mini Receiving, Master Receiving, Dunnage, Mini Dunnage and Volvo forms with static captions, logos and horizontal rules for handwriting. A free-hand type name uses the Receiving layout and prints that name in the header line, which names the type without a leading `Blank`.
- **The Receiving blank layout is pared to the fields that need handwriting.** With no barcodes, Material ID and Quantity span the label width. The lower half keeps Transaction Date, PO Number and Lot/Heat on the left, and Employee Number on the right with a larger writing line and the centered red italic note `Required: Enter the employee # completing this label.`; the divider spans the sheet, writing lines stop short of the vertical rule, and the left captions are bold. The removed Description, Scrap Type, Location, Created By, Packages, Label Number and Vendor sections are gone.
- **One blank-label print path.** `IService_LabelPrinting.PreviewBlankLabelsAsync` resolves the selected type through `Helper_BlankLabelCatalog`, builds the requested page count, follows the matched label's print setup, forces one saved copy so the selected count is not doubled, and passes the document through the normal preview and printer validation. `Model_PrintDocument.IsBlankLabel` lets the validator skip the required Part ID rule for deliberately blank forms.
- Files: `Labels/Blank/Label_BlankTemplate.cs`, `Models/Enum_BlankLabelType.cs`, `Models/Model_BlankLabelTypeDefinition.cs`, `Services/Helper_BlankLabelCatalog.cs`, `Services/Service_LabelPrinting.cs`, `Contracts/IService_LabelPrinting.cs`, `Module_Shared/Models/Printing/Model_PrintDocument.cs`, `Module_Shared/Settings/PrintValidationRules.cs`.
- Tests: `Label_BlankTemplateTests`, `Helper_BlankLabelCatalogTests`, `Service_LabelPrintingBlankLabelTests`.

## 2026-12-15 - Master label alignment and package breakdown line

- **The master label centres the part and quantity blocks.** The `Part ID` caption and value,
  `Quantity / Weight` caption and quantity value now share the centered column; `Created By:` is
  right justified with the operator number, and the `QF840-3-1 Rev. B.` stamp is right aligned.
- **A package breakdown prints under the PO line.** The receiving master label reads package details
  from its source rows and prints a line such as `Boxes: 6 (5 @ 60 EA, 1 @ 18 EA)` when they are
  available; labels without package details omit the line.
- Files: `Labels/Master/Label_MasterTemplate.cs`, `Models/Model_MasterLabelContent.cs`,
  `Module_Core/Models/Master/Model_MasterLabelSourceRow.cs`, `Model_MasterLabel.cs`,
  `Module_Core/Helpers/Master/Helper_MasterLabelPackageSummary.cs`,
  `Module_Shared/Models/Master/Model_MasterLabelPendingViewModel.cs`,
  `Module_Shared/ViewModels/ViewModel_Shared_MasterLabelDialog.cs`,
  `Module_Receiving/ViewModels/ViewModel_Receiving_Workflow.cs`.
- Tests: `LabelMasterTemplateTests` pins the alignment and package line;
  `Helper_MasterLabelPackageSummaryTests` covers grouping, size aggregation and multiple package
  types; `ViewModel_Shared_MasterLabelDialogMultiLabelTests` verifies the printed label.

## 2026-12-15 - Volvo tag re-derived against the corrected conversion process

- **The Volvo decode is validated and its notes no longer say "Not run".** Re-running
  `tools/labelview-parser --validate` on `Expo - Volvo Label App ver 1.1.lbl` reports 16 objects,
  0 errors and 0 warnings, and the notes under
  `docs/labelview/decryption_notes/Expo - Volvo Label App ver 1.1/` record that result.
- **Both `if` branches in the decoded expressions are implemented.** A blank part number still prints
  `Empty`, and a row with no timestamp now falls back to today's date in `MM/dd/yyyy` form, matching
  `DateFormula` and `TransactionDate`. The part number and description print exactly as stored rather
  than trimmed.
- **Every difference from the decode is recorded with its evidence.** `NormalLabel` has no decoded
  binding, so the designer's preview is the evidence for the company name it prints in that band. Seven
  text controls are centred as the preview draws them where the decode records left or right alignment,
  and the two bar codes use Code 128 because the decode records no symbology. These are recorded as
  `LabelCatalog` assumptions and stay owner sign-off items while the LABELVIEW fallback is offered.
- Files: `Labels/Volvo/Label_VolvoTemplate.cs`, `Models/Model_VolvoLabelContent.cs`,
  `Module_Volvo/Helpers/Helper_VolvoLabelContent.cs`, `Module_Shared/Settings/LabelCatalog.cs`,
  `docs/labelview/decryption_notes/Expo - Volvo Label App ver 1.1/`.
- Tests: `LabelVolvoTemplateTests` covers both date branches, the untrimmed part and description and
  every centred alignment; `ViewModel_Volvo_LabelPrintTests` pins the missing-operator guard and
  `View_Volvo_ShipmentEntryContractTests` pins the remaining Volvo print actions.

## 2026-12-14 - Non-PO references print without the PO caption and prefix

- **A non-PO reference no longer reads as a purchase order.** When the PO value is a free-text
  alternative such as `Customer Supplied`, `Return to Vendor` or `Stock Replenishment`, the label
  prints the value alone rather than `PO Number: PO-Customer Supplied`. A numeric purchase order still
  takes the `PO Number: PO-` caption and prefix.
- **The miniature dunnage tag carries the PO number.** A smaller centered PO line sits below the part
  number in the header band, using the same non-PO rule.
- Files: `Services/Helper_LabelPurchaseOrderLine.cs`,
  `Labels/Dunnage/Label_DunnageTemplate.cs`, `Labels/DunnageMini/Label_DunnageMiniTemplate.cs`,
  `Labels/Master/Label_MasterTemplate.cs`, `Labels/Receiving/Label_ReceivingTemplate.cs`,
  `Labels/ReceivingMini/Label_ReceivingMiniTemplate.cs`.
- Tests: `LabelDunnageTemplateTests`, `LabelDunnageMiniTemplateTests`,
  `Label_ReceivingTemplateTests`, `LabelReceivingMiniTemplateTests` and `LabelMasterTemplateTests` pin
  the numeric and non-PO cases and the miniature PO placement.

## 2026-12-14 - Dunnage tags center their titles and colour the inventory warning

- **The dunnage tag's company line, type title and part number are centred.** The company header and
  tag title share their frame centre, and the large part number is centred across the full tag width.
  The miniature tag's header and specification caption were already centred.
- **The inventory warning is red only when material must be inventoried.** `This MUST be Inventoried…`
  on both the full and miniature dunnage tags prints red; `This does NOT need to be Inventoried` stays
  black.
- Files: `Labels/Dunnage/Label_DunnageTemplate.cs`, `Labels/DunnageMini/Label_DunnageMiniTemplate.cs`.
- Tests: `LabelDunnageTemplateTests` and `LabelDunnageMiniTemplateTests` pin the alignments and colours.

## 2026-12-14 - Both dunnage tags reach the print preview

- **The full dunnage layout now passes the shared pre-print validator.** Its header/part element is named
  `HeaderText` rather than `Part ID`, so the normal-label required-value check refused it before the
  preview could open. The validator accepts `HeaderText` for normal labels too; mini dunnage already
  passed.
- Files: `Module_Shared/Settings/PrintValidationRules.cs`,
  `Module_Dunnage/ViewModels/ViewModel_Dunnage_WorkFlowViewModel.cs`.
- Tests: `Service_SharedPrintJobValidatorTests` covers the full and mini dunnage layouts.

## 2026-12-14 - The dunnage tags follow their own decoded expressions

- **The full dunnage tag's content lines were mapped to the wrong slots.** The decoded expressions print
  slots 1, 2 and 3 in the first three contents lines and the walled notice in the fourth; the rebuild was
  reading slots 2 and 4. A single-wall value no longer suppresses the slot lines (only a walled value
  does), the second line is left-aligned as the designer preview shows, the header stops at the first
  `Label Text` slot even when its value is blank, a blank PO prints `PO-`, and the two rules keep their
  decoded right edges.
- **The miniature dunnage tag was re-derived from its expressions.** The header and caption are dynamic:
  `Raffle` prints `Raffle Tag` and `Package Contents`, otherwise the first `Label Text` slot (or part id)
  and `<dunnage type> Specifications`. Its four contents lines are slots 1-4 in compact `Name:Value` form
  with no space after the colon, and its inventory warning carries the design's leading and trailing
  asterisks. The two contents lines with no ink in the embedded preview use the measured 5.16 mm bold style
  of the two inked lines.
- Files: `Labels/Dunnage/Label_DunnageTemplate.cs`,
  `Labels/DunnageMini/Label_DunnageMiniTemplate.cs`.
- Tests: `LabelDunnageTemplateTests` and `LabelDunnageMiniTemplateTests` now cover the slot mapping,
  walled/single branches, dynamic headers/captions and status strings; `LabelReferenceBandTests` passes
  against the designer preview bands.

## 2026-12-14 - The reprint banner is small and red

- **A reprint tag's banner matches LABELVIEW.** "Reprinted: Not Original Label" was printed at the
  full-size footer cap height in black. It now uses a 2.5 mm cap height and pure red, so it reads as
  the notice it is instead of competing with the part number.
- Files: `Labels/Receiving/Label_ReceivingTemplate.cs`.
- Tests: `Label_ReceivingTemplateTests` checks the banner is red and smaller than the footer text.

## 2026-12-11 - The saved-label and preview windows are modal

- **A window shown over the page now holds the page.** `Helper_ModalWindow.MakeModal(ownerHandle)` records
  the calling window as the new window's owner (Win32 `GWLP_HWNDPARENT`, so it stays in front and minimizes
  with it) and switches the owner off with `EnableWindow`, which is what actually refuses the input WinUI
  gives no modal flag for. It applies to Print Saved Labels and to the print preview, so a second print
  cannot be started behind the first.
- **The switch is counted, not toggled.** A preview opened from the saved-label window sits over the same
  main window that the saved-label window has already switched off, so `Helper_ModalOwnerLock` counts the
  holds per owner and only the last release switches it back on; a plain disable/enable pair would have let
  the main window come back to life when the preview closed. A hold on a zero or closed handle does
  nothing, so a caller with no window of its own keeps the window modeless instead of locking up a window
  nobody can reach.
- Files: `Module_Core/Helpers/UI/Helper_ModalWindow.cs`, `Module_Core/Helpers/UI/Helper_ModalOwnerLock.cs`,
  `Views/View_Shared_PrintSavedLabelsDialog.cs` (owner handle on `ShowAsync`),
  `Services/Service_SharedPrintPreviewLauncher.cs`, and the three module call sites that open the
  saved-label window (Receiving, Dunnage, Volvo).
- Tests: `Helper_ModalOwnerLockTests` covers the first hold switching the owner off, the last release
  switching it back on, nesting (a preview over the saved-label window), a double dispose, and no owner.

## 2026-12-11 - The miniature tag's captions line up in two columns

- **Location and vendor sat in from their column.** The decoded label file records `Text12` (location) and
  `Text14` (vendor) as centred while the other four captions are left-aligned; the label's own rendering
  puts their ink at the frame's left edge, so the two lines were indented against the column they belong
  to. Both are left-aligned now, which makes the six captions read as two clean columns.
- Files: `Labels/ReceivingMini/Label_ReceivingMiniTemplate.cs`.
- Tests: `LabelReceivingMiniTemplateTests` covers the six captions sharing two left edges.

## 2026-12-11 - The weld notice reads "Requires Welding", and the master tag gets the box too

- **The wording is the instruction, not a claim.** The caption under the welder is now
  **Requires Welding** instead of WELDED on both the receiving coil tag and the master label: the tag is
  telling the handler what the coil needs, which the empty box then records. Fit-to-frame shrinks the
  longer line to the gutter's 50.8 mm width, so it still sits inside the artwork's frame.
- **The master label now prints the same tick box.** `Label_MasterTemplate` gained the 6.4 mm empty
  square under the caption, centred on its own gutter axis (x = 253.87) at y 45.8, drawn the same way —
  a text element with no text and a 0.35 mm border, which the renderer paints as a frame and nothing else.
- Files: `Labels/Receiving/Label_ReceivingTemplate.cs`, `Labels/Master/Label_MasterTemplate.cs`,
  `Models/Model_ReceivingLabelContent.cs`, `Models/Model_MasterLabelContent.cs`.
- Tests: `LabelMasterTemplateTests` covers the box being empty, outlined, square, beneath the word and
  centred with it, and its absence on a tag that needs no weld.

## 2026-12-11 - The weld notice gains a box to tick

- **Under the weld caption the tag prints an empty square.** It is 6.4 mm, centred on the same axis as
  the caption and the welder, and deliberately empty: the handler ticks it with a pen once the coil's
  inner diameter has actually been welded, so a printed tick would be a claim the label cannot make. The
  box is a text element carrying no text, which is how the renderer draws a bordered frame and nothing
  else — no new element type, and a tag that needs no weld is untouched. (The caption was **WELDED** when
  this landed and is now **Requires Welding**; see the entry above for that wording and the master label.)
- Files: `Labels/Receiving/Label_ReceivingTemplate.cs`.
- Tests: `Label_ReceivingTemplateTests` covers the box being empty, outlined, square, beneath the word
  and centred with it, and its absence on a tag that needs no weld.

## 2026-12-11 - A page is drawn once per sheet, and drawn straight to the preview

- **Label artwork is read from disk once.** A job of thirty tags draws the same two images sixty times;
  the renderer now keeps each image by path and by the file's write time, so an image that is replaced on
  the share is still picked up but a repeated page costs nothing to open.
- **A preview page is a bitmap, not a recorded metafile.** `Helper_LabelPageRenderer.RenderFitted` draws
  one sheet on a bitmap at the printer's own page size and printable area, which is what the shared
  preview now uses for label jobs. Recording a page through the driver cost about 200 ms whatever was on
  it, so a thirty-label print spent seven seconds before the window appeared; drawing the same thirty
  pages takes about 160 ms. The drawing itself is still `DrawFitted`, which is the code the printer runs.
- Files: `Services/Helper_LabelPageRenderer.cs`, `Contracts/IService_LabelPrinting.cs`,
  `Services/Service_LabelPrinting.cs`, `Models/Model_PrintPreviewRequest.cs` (progress reporting).
- Tests: `Helper_LabelPageRendererPreviewSheetTests` (sheet pixel size, the label inside the printable
  area, an oversized label shrunk rather than run off the edge) and the existing label render tests.

## 2026-12-11 - A welded coil's tag says so

- **The right gutter is the weld notice.** `settings_weldedcoils` (maintained by Extra Tools, Welded Coils)
  names the coils whose inner diameter has to be welded before they go on the press cradle. A receiving tag
  for one of those part numbers now draws the welder in its right gutter in place of the company logo, with
  the word **WELDED** beneath it — the swap the design made with its `WeldCheck` / `WeldedCoil` formulas, and
  the gap that left a welded coil's tag looking exactly like any other.
- **The artwork is the label's own.** `Assets/Weld.png` is a copy of
  `X:\Shipping\Labels - Labelview\SharedData\Images\Weld.png`, the file the design pointed at, so parity no
  longer depends on a mapped share. The image frame carries the artwork's 219 x 208 ratio and is centred on
  the logo's own centre, because the renderer stretches an image to its frame.
- **Which parts count is decided elsewhere.** `Model_ReceivingLabelContent.RequiresWeld` is set by
  `Helper_ReceivingLabelContent.Build` from the active rows of the welded-coil list, read through
  `IService_MySQL_Receiving.GetWeldedCoilPartsAsync` (and, for the reprint page,
  `IService_Reprint_Receiving.GetWeldedCoilPartsAsync`). A part number matching ignores case. A list that
  cannot be read prints the logo: a weld graphic is an instruction to the handler, so it is only printed for a
  part the list actually names.
- Files: `Labels/Receiving/Label_ReceivingTemplate.cs`, `Models/Model_ReceivingLabelContent.cs`, `Assets/Weld.png`.
- Tests: the welder replacing the right logo and the logo staying for an unwelded part, `WELDED` printing
  under the middle of the welder, and the helper marking only a part the list names (case-insensitively, and
  never when the list is unknown).

## 2026-12-11 - The master label says WELDED too

- **The master label's `WeldImage` now honours the design's `WeldCheck`.** `Model_MasterLabelContent`
  gained `RequiresWeld`; a set tag draws the welder in the right gutter with `WELDED` under it, and an
  unset one keeps the company logo and its decoded frame (228.47, 12.6, 279.27, 38.0).
- **Who supplies the list is the caller's decision.** The shared dialog takes an optional
  `weldedPartsLoader` (`Func<Task<IReadOnlySet<string>?>>`); the Receiving workflow passes
  `ReadWeldedCoilPartsAsync`, and a caller with none prints the logo.
- **The dunnage tag is not wired, and the label file says why.** `Expo - Dunnage Label App ver 1.0`
  defines no `WeldCheck` or `WeldedCoil` variable; its control named `WeldImage` is a still image of the
  logo. A weld notice there would be an addition to the design, not a reproduction.
- Files: `Models/Model_MasterLabelContent.cs`, `Labels/Master/Label_MasterTemplate.cs`.
- Tests: the swap, the caption under the middle of the welder, and the logo staying for an unwelded part.

## 2026-12-11 - The mini receiving tag prints the part number

- **Text9 prints the part id, not the part type.** The label file does not record the binding, so the
  earlier rebuild assumed the part type; the label's own preview prints a part number in that band
  (`GENFOAM3`), and the 6 x 4 tag carries no bar code, so the tag was printing with no part identifier
  at all. That is the one visible change to the miniature.
- **The PO caption follows the design's own test.** The design prints `value({po_number}) = 0` raw and
  prefixes everything else with `PO-`, so a number takes the prefix while `PO-…` and a word such as
  `Customer Supplied` print as stored. The rebuild had used "contains PO-", which invented a prefix on
  non-numeric orders.
- **The decode is validated and the notes are refreshed.** Re-running `tools/labelview-parser` with
  `--validate` over the committed file reports 15 objects, 0 errors, 0 warnings; the notes now record
  that result instead of "Not run". The header-band reference crop was retaken from the label's own
  preview so the ink-profile test compares like with like.
- **Two provenance claims are corrected.** The revision stamp has always printed a quarter turn down
  the right edge and the renderer does rotate text; the remark claiming otherwise is gone. The RCK25
  warning's red box is *not* sampled from the label's rendering — the red rectangle in the variant
  images is `LabelRenderer.MarkParticipatingControls`, the parser marking which controls a scenario
  touches. The box is kept because this application already prints it, and is listed below as an owner
  sign-off item rather than presented as decoded.
- Files: `Labels/ReceivingMini/Label_ReceivingMiniTemplate.cs`, the label's decryption notes,
  `MTM_Receiving_Application.Tests/Unit/Module_LabelPrinting/Labels/LabelReceivingMiniTemplateTests.cs`,
  `Labels/Fixtures/LabelReceivingMini.HeaderBand.Reference.png`.
- Tests: the part number in the title band, a blank part id printing an empty band, the three PO states
  (numeric, already prefixed, word), and the regenerated ink-profile comparison.

## 2026-12-10 - The lot code card sheet comes back as its own label

- **A card sheet is a label the application prints.** `Label_LotCodeCardTemplate` lays one 11 x 8.5 inch
  landscape page out as eight cards, four across and two down, with a dashed cut box around each card. The
  page, the quarter-inch trim margin, the circle at two fifths of the card's height and the part, lot and
  caption at nine, eight and five and a half percent of the card's width are the overlay card sheet's own
  numbers, restored from `Helper_LabelOverlayPrinter` in git history: the first cut printed the grid on a
  portrait page, which shrank it to three quarters and left the cards tall and thin with a small circle.
  Each card carries the part number across the top, the lot's marking — the same circle, shape, colour and
  words the tag draws — and the lot number along the bottom. There is no heading above the circle: a card
  has nothing else on it, so the room goes to the shape.
- **A dashed rule exists now, and it draws.** `Model_LabelLineElement.IsDashed` draws one hairline through
  the centre of the frame it describes, which is what a cut guide needs; every other label still fills its
  rules solid, so nothing else moved. The first version computed both ends from the frame's centre and drew
  a line of no length, so the sheet came out with no cut guides on it at all.
- **A marking's shape is sized by its ink.** `Helper_LabelGlyphInk` renders each glyph once and measures the
  pixels it lays down, which is how the overlay pass sized a shape to six tenths of the circle. Sizing by the
  font's em box drew the square at about two thirds of that and nudged it off the middle of the ring, on the
  cards and on the tag alike; the tag's captured reference was re-taken to match.
- **A card's caption is sized from the card.** `Model_LabelLotMarkElement.CaptionCapHeightMillimeters` lets a
  marking state its caption's height, so a card's "White Square" is not drawn at a tag's fraction of a larger
  circle and crowd the part number above it.
- **The sheet prints on the normal label's setup.** `LabelCatalog` gained `LotCodeCards`, whose print type is
  `normal-labels`, so an operator configures no second printer; `IService_LabelPrinting` gained
  `PreviewLotCodeCardSheetsAsync`, which takes one entry per printed sheet and goes through the same
  preview, validation and job log as every other label.
- Files: `Labels/LotCodeCard/Label_LotCodeCardTemplate.cs`, `Models/Model_LotCodeCardContent.cs`,
  `Models/Model_LabelElements.cs`, `Models/Model_LabelGlyphFit.cs`, `Services/Helper_LabelGlyphInk.cs`,
  `Services/Helper_LabelPageRenderer.cs`, `Contracts/IService_LabelPrinting.cs`, `Services/Service_LabelPrinting.cs`,
  `Module_Shared/Settings/LabelCatalog.cs`.
- Tests: eight cards per sheet, the marking on every card and none when the lot has none, the landscape page,
  the circle and caption sized from the card, every element inside the page, and a box of four dashed cut
  lines around every card. `Helper_LabelPageRendererCutLineTests` renders a dashed rule and counts the ink,
  and `Helper_LabelPageRendererLotMarkGlyphTests` measures how much of the circle a shape fills and whether
  it sits in the middle. The catalogue test now names seven labels.

## 2026-12-10 - A reference rendering for the other four labels

- Two of the six layouts had a reference rendering; the other four now have one. Each is cropped from the
  **designer's own rendering** in `docs/labelview/decryption_notes/`, not from our rendering, and covers the
  one band whose text the decode states literally: the master label's `MASTER LABEL` caption, the dunnage
  label's company header, the mini dunnage label's contents caption and the Volvo tag's `V-EMB Tag`.
- `Fixtures/LabelReferenceBand.cs` crops a band out of either image and measures its ink. The test crops our
  render at a **fixed rectangle declared as a test constant**, taken from the decoded object's frame, so the
  comparison cannot be satisfied by a layout that moved: moving the master title one object-height fails the
  test, which was checked by moving it.
- Ink is compared as fractions of the band, so the designer's thumbnail and our 93.7 dpi render agree without
  either being resized. What is asserted is where the ink sits and how tall it is, never what the glyphs say:
  a band whose text we render ourselves cannot certify its own wording.
- Feature: the unified print refactor (T132).

## 2026-12-10 - The label module's own record for this change

- **Print-type setups.** A label no longer keeps a setup of its own. It prints as one of the three print
  types, and the setup (printer, tray, paper, orientation, driver settings, copies) is keyed by that print
  type and the operator. `IService_LabelPrintSettings` stays as a label-key-to-print-type face over the one
  store, so a caller that names a label key still works and every label of a type shares the type's setup.
  The six legacy per-label setups migrate to their print type on first use; nothing was deleted.
- **The direct path left the UI thread.** `PrintReceivingLabelsAsync` renders and sends without a preview on
  a worker, so a slow printer cannot freeze the window, and `PrintDocument` still reports its own progress
  back on the dispatcher.
- **The retained job.** A sent job is kept, so `Print again` repeats the same tags with the same setup rather
  than rebuilding them from a queue that may have moved on.
- **Six label revisions in force:** `Receiving` 1.1, `ReceivingMini` 1.0, `Master` 1.0, `Dunnage` 1.0,
  `DunnageMini` 1.0, `Volvo` 1.1. Each is recorded in `LabelCatalog` with its verification fixture and, where
  the decode could not settle something, the assumptions the layout had to make.
- The receiving label remains the parity anchor: its rendering before and after the whole change differs by
  four pixels in 8.4 million.
- Feature: the unified print refactor (T124).

## 2026-12-10 - One contact sheet for all six labels

- `LabelContactSheetTests` renders every label through the shared page renderer and lays the six out side by
  side at one scale, each titled with its own name and the sheet size its layout declares. The title is read
  from the layout, so the sheet cannot state a size its label does not print.
- The checked-in copy is `Documentation/Changes-and-Decisions/Label-Contact-Sheet.png`, so the owner can
  check every layout against the designer's renderings in one look. The test writes beside the test output
  rather than into the source tree, so running the suite never dirties the working copy.
- Feature: the unified print refactor (US5 wrap-up).

## 2026-12-10 - The Volvo tag prints from the application

- Added `Labels/Volvo/Label_VolvoTemplate`, rebuilt from `Expo - Volvo Label App ver 1.1`: an 11 x 8.5 inch
  landscape tag with the company name and its `V-EMB Tag` caption between the logo, the dunnage id and the
  quantity at reading size with a bar code beside each, and a ruled foot carrying the description, the date,
  the operator's number in the design's own `#D12C07` and the label's place in the shipment.
- **Declared assumption.** The decoder leaves `NormalLabel` empty where the designer's own rendering prints
  the company name, the same gap the miniature receiving label's warning band showed, so that line is the
  company name as a literal.
- **Followed the picture over the file.** The decode records the label number line as right-aligned and the
  designer's rendering centres it in the full-width line; the picture wins, as it did on the dunnage tag.
- The two bar codes encode the part and the quantity, the tag carries no lot marking and nothing on it is
  rotated, which is what the decode states and what the tests pin.
- `ViewModel_Volvo_ShipmentEntry`'s **Print Label** now previews and prints the signed-in operator's queued
  tags from this layout and no longer resolves the LABELVIEW executable; the label file stays reachable from
  a **LabelView** menu beside it. `ViewModel_Reprint_Volvo` prints the same layout through the launcher.
- `LabelCatalog`'s `Volvo` entry is now `IsNativeReady = true`, still offering the LABELVIEW fallback.
- Feature: the unified print refactor (T100, T108, T109).
- Tests: `LabelVolvoTemplateTests` (30 cases, the data mapping checked before the layout), plus five cases
  each on the shipment entry's print action and the reprint page's.

## 2026-12-08 - The dunnage tags print from the application, and their surfaces stop launching LabelView

- `Service_LabelPrinting` is now layout-driven: the four preview methods differ only in the layouts they
  hand the shared stack, so the dunnage tag and the miniature dunnage tag reuse the receiving label's own
  preview, saved setup, printer and result strip rather than a second copy of any of it.
- `Helper_DunnageLabelContent` reads a load into the values the tag prints, and numbers a run "x of y". A
  dunnage type that declares no fields prints each slot's number in place of a name, which is what the
  dunnage page already shows an operator for such a type.
- `ViewModel_Dunnage_WorkFlowViewModel`'s **Print Label** and **Print Mini Label** now preview and print the
  application's own tags, and no longer resolve the LABELVIEW executable. The two file commands stay as an
  **Open in LabelView** menu while the layouts wait on the owner's sign-off.
- `ViewModel_Reprint_Dunnage` prints its own queued tags through the same launcher. The queue holds every
  operator's pending tags, so only the rows this page just queued print, and the queue's own count is
  reported beside the batch (FR-067, FR-068).
- **A defect found on the way.** `Dao_DunnageLabelData` never set the history row's `LoadId`, so the dunnage
  reprint page could not recognise its own queued rows and the print control stayed unavailable after a
  reprint. A dunnage history row is identified by its load UUID and that same UUID keys the queue row it is
  reprinted into, so `LoadId` is now set to it.
- `LabelCatalog`'s `Dunnage` and `DunnageMini` entries are now `IsNativeReady = true`, each still offering
  the LABELVIEW fallback.
- Feature: the unified print refactor (T107).
- Tests: `Helper_DunnageLabelContentTests` (6 cases), `ViewModel_Dunnage_LabelPrintTests` (6),
  `ViewModel_Reprint_DunnagePrintTests` (9); the reprint page's "no native layout yet" assertions moved to
  Volvo, which is the module still waiting on its layout.

## 2026-12-08 - The master receiving label prints from the application

- Added `Labels/Master/Label_MasterTemplate`, rebuilt from `Expo - Receiving Master Label App ver. 1.0`: an
  11 x 8.5 inch landscape tag stating one part and one total quantity at a size readable across a bay, two
  Code 128 bar codes, the title in the design's `#0106F8`, the revision stamp in `#050C64`, and the
  operator's number in `#DB2004`.
- **Declared assumption.** The bar code named `Material Barcode` records `GENFOAM3` where its value should
  be, which is the designer's sample rather than a field name; it encodes the part id, which is the value
  the similarly named bar code encodes on the receiving label. The decode's own resolved-text table prints
  empty for `Part ID` and `Material Barcode` while the designer's thumbnail prints a sample part type in
  both, so the table cannot be trusted for objects the parser did not bind and no stored reference image was
  taken: a picture comparison would have certified our own guess.
- **Declared difference.** The design's `WeldImage` is conditional — a welded coil gets a weld graphic from
  `X:\Shipping\Labels - Labelview\SharedData\Images\`. The receiving tag implements that swap (see the
  2026-12-11 entry); the master tag still prints the company logo, because its content model carries no
  welded flag yet.
- **The vendor line.** The design takes it from a user-set customer field this application does not collect
  for a master label, and `Model_InforVisualPart` exposes no vendor, so `Model_MasterLabelContent` takes a
  vendor string and **prints no line at all when it is empty** rather than a dangling `Vendor:`. The one case
  the application can settle itself is the design's own rule: a PO placed against `Customer Supplied` names
  the vendor in the order, so the line says so.
- The PE filler follows the design exactly, which only excuses `Return` and `PO-`; a customer-supplied order
  therefore still gets the `PO-` prefix on the PO line.
- `ViewModel_Shared_MasterLabelDialog`'s print control now **saves the rows and then prints them on the
  application's own layout through the one preview**, in that order, and reports a real `Sent` instead of a
  `HandedOff`. LABELVIEW is no longer launched by the primary action; it stays offered as its own menu item
  while the label waits on sign-off. The save was split out of the old save-and-launch flow so both paths
  share it.
- Feature: the unified print refactor (T098, T103, T104).
- Tests: `LabelMasterTemplateTests` (29 cases); the dialog's hand-off assertion was re-pointed to a send.

## 2026-12-08 - The miniature receiving label prints from the application

- Added `Labels/ReceivingMini/Label_ReceivingMiniTemplate`, rebuilt from `Expo - Mini RECV Label - App
  ver. 1.0`: a 6 x 4 inch landscape tag, 15 controls on their decoded frames, the caption band in the
  label's own blue `#55A5EB`, and the label's expressions for weight against quantity, the `PO-` filler,
  the lot line, the "x of y" counter and the `RCK25` transfer warning that replaces the quantity and heat.
- **Declared difference, waiting on sign-off.** The title band's *binding* only: `Text9` prints a part-type
  value, and the label file does not record where it comes from (the decoded record has no content,
  variable or formula, and the `.lbl` holds no plain-text literal). It is bound to
  `Model_ReceivingLabelContent.PartType` because that is the only application field that produces a value
  of that shape and the sibling receiving label prints the same value in the same band. Its stored
  reference is a crop of the **designer's** thumbnail, not our own rendering, and the test compares only
  the ink's position and extent inside the frame — never the glyphs — so the assumption cannot be mistaken
  for proof.
- **The revision stamp prints.** `Model_LabelElement` gained `RotationDegrees`, which the label file already
  recorded per control and the renderer ignored, and `Helper_LabelPageRenderer.DrawText` now honours it: the
  graphics state is saved, the drawing box is turned about the frame's centre, and "fit to frame" measures
  against the frame's height when a quarter turn makes the text run that way. The stamp is a quality mark
  (`QF840-3-2 Rev. A.`), so dropping it would have been a fidelity loss. Every other control carries zero
  and is drawn exactly as before — the receiving label's pixel comparison still passes unchanged.
- **The RCK25 warning keeps its red box.** The decoded record carries no border properties, which is a
  decoder gap rather than a design absence: the label's own rendering draws that warning in a red box. The
  template states the box as a deliberate decision (colour `#DC1414`, 0.27 mm, both sampled from the same
  rendering) and it is declared alongside the `Text9` binding for the owner to confirm. A hazard warning
  losing its box was not worth shipping when the evidence was on hand.
- The stamp turned up a real overprint the render caught and no assertion would have: a tag carrying the
  `RCK25` warning also printed its PO line *inside* the warning's box. The warning occupies the quantity,
  PO and lot rows and the design shows only the warning there, so the PO line is now left off for that part
  as the other two already were.
- This label carries **no barcode** (13 text, 1 line, 1 image) and no lot marking, so its test asserts their
  absence rather than a payload. Only the full receiving, master and Volvo labels carry barcodes.
- `IService_LabelPrinting` gained `PreviewReceivingMiniLabelsAsync`, and both label previews now go through
  one private `PreviewAsync`, so the refusal, the retained job and the strip cannot differ between labels.
- The finish page's "Print Mini Label" action prints the native layout through the one preview on the
  `mini labels` type, and no longer resolves a LABELVIEW executable. `LabelCatalog` now marks this label
  native and **keeps its LABELVIEW fallback offered** until the owner signs it off.
- Feature: the unified print refactor (T097, T101, T102).
- Tests: `LabelReceivingMiniTemplateTests` (31 cases, including the title band's ink profile against the
  designer's crop, the stamp's quarter turn, and the warning's box).

## 2026-12-08 - The printable area is millimetres, not hundredths of an inch

- A printer `Graphics` reports its visible clip in `GraphicsUnit.Display`, which for printers is hundredths
  of an inch, and switching `PageUnit` does not rescale it. `Service_LabelPrinting.ResolvePrintableArea`
  handed that value to `Helper_LabelPageRenderer.DrawFitted`, which measures millimetres, so the tag was
  translated about 393 mm and scaled to roughly 23 times the sheet — off the page.
- The area is now converted to millimetres where it is read. `DrawFitted` still shrinks a label only as far
  as the printer's unprintable edge requires, so the tag keeps its measured geometry on a printer that can
  mark the whole sheet.
- Found while proving the `PreviewPrintController` page mechanism (unified print refactor, T002);
  the probe test now asserts the tag's ink lands inside the sheet.
- Tests: `PreviewPrintControllerProbeTests` (two probes, skipped when no printer is installed).

## 2026-12-08 - Aligned to a printed, hand-marked tag

- A printed tag from the receiving room was measured against the design and used as the reference. Two
  things were wrong: the marked layout's ID block was left aligned, and the marking sat about three
  millimetres left and five millimetres high of where it prints.
- The marked layout keeps the design's narrow frames (56.6 mm to 209 mm) and is **centred** in them, so
  the caption, part number, quantity caption and quantity line up under each other exactly as the
  printed tag does. The marking is now centred at (33.3, 108.1) mm with a 50.2 mm circle, and its
  "Lot Code" heading sits just above the ring instead of well above it.
- The marking's caption is shrunk to stay on the paper. A caption centred on a circle this close to the
  edge used to run off the left of the sheet — "Pink Lightning Bolt" printed as "ink Lightning Bolt" —
  and the caption now fits within the page margin whatever its length.
- Tests: the marked frames and alignment, the measured marking position, and a rendered check that no
  ink lands in the sheet's left margin.
## 2026-12-08 - The scrap line, the Coil ID caption and the marked layout

- The scrap line under the description now prints. The label read it with its own query
  (`Select p.USER_8 From dbo.PART Where p.ID = {part_id}`), so the queue never carried it:
  `03_GetPartByNumber.sql` now selects `p.USER_8 AS ScrapType`, `Model_InforVisualPart` carries it, and
  `Helper_ReceivingLabelScrapType` fills it into the tags at print time — once per distinct part, and a
  lookup that fails prints no scrap line rather than stopping the print.
- The caption over the part number follows the label's own two layouts: a tag that carries its lot
  marking reads "Coil ID" (the part type and " ID"), every other tag keeps "Standard ID". A part type
  that names nothing (blank, 0, DEFAULT) keeps the standard caption.
- Found while checking it: the marked tag was drawing the wide ID block under the marking, so the circle
  sat over the part number. The design has a second, narrow set of controls for exactly this case, and
  the template now uses it when a tag is marked: the caption, part number, quantity caption and
  quantity move to the right of the gutter, left aligned, ending where the wide block ends.
- Tests: the scrap lookup (fills, one query per part, no line when the part has none, survives a
  failed lookup), the caption rule, and the marked layout's frames sitting clear of the circle.
## 2026-12-08 - The lot marking is printed with the tag

- The coloured lot symbol is now an element of the receiving label instead of a second pass over a
  printed tag. `Model_LabelLotMarkElement` draws the circle, its ring, the shape, the caption and the
  underlined "Lot Code" heading in the tag's free gutter, at the exact position the overlay pass used
  (a 1.975 inch circle centred 1.185 inches across and 4.075 inches down), so a marked tag looks the
  same and comes off the printer finished.
- `Model_ReceivingLabelContent` carries the marking (`LotMarkGlyph`, `LotMarkFillColor`,
  `LotMarkCaption`), and `Helper_ReceivingLabelContent` fills them from the load's own heat codes
  through the lot marking palette. A tag with no marking prints no gutter artwork at all.
- The shape is drawn in black, and turns white on a fill dark enough to swallow it — the same rule the
  overlay used, now decided by `Helper_LabelPageRenderer.InkFor`.
- The receiving finish page no longer shows the "Colored symbol needed" reminder or its overlay button:
  the tags it just printed already carry the marking. The overlay screen itself, its cut-out card sheet
  and its print settings are untouched and still reachable from the action bar, so the separate pass is
  available until it is retired.
- Tests: the mapper carries the marking and leaves an unmarked part alone, the template places it in
  the gutter and omits it otherwise, and a rendered check proves the circle is filled, the shape turns
  white on a near-black fill and the gutter stays blank on an unmarked tag.
## 2026-12-08 - A print preview, per-operator print setups, and labels fitted to the page

- Shift-clicking Print Label on either workflow now opens a print preview of the real pages instead of
  printing straight to the default printer. The preview carries a Print… button that opens the printer's
  own dialog, so the printer, tray, media, duplex, quality and copy count are all chosen in one place.
- The chosen setup is kept per operator and per label through the new `IService_LabelPrintSettings`
  (settings category `LabelPrinting`, key `<LabelKey>.PrintSetup`), so the receiving tag and the mini
  receiving tag remember their own printer and tray, and one operator's choice never shows on another's
  screen. A printed job only ever applies the values; a printer's stored defaults are untouched.
- The shared printing pieces now live in `Module_Shared`: `Model_PrintSetup`, `Model_PrintDialogChoice`,
  `Model_PrintPreviewOutcome`, `Helper_PrintPreview`, `Helper_PrintDialog` and `Helper_PrinterDevMode`.
  They are the receiving label overlay's own preview and print dialog, so both features behave the same.
- Fixed the clipped print: the printed tag lost its last columns because the design runs to the paper's
  edge and every printer has an edge it cannot mark. Each page is now fitted into the live printable
  area — shrunk only as far as needed and centred, never enlarged — so every frame lands on the paper.
- The "Label Created By" line prints in blue. The label file's own preview draws it red (#C73207); the
  colour follows the receiving room's instruction instead, and is one constant in the template.
- Tests: the fit maths (design size, shrink-and-centre, never enlarge, unusable area), a rendered check
  that nothing is drawn in the paper the printer cannot mark, the settings store (defaults, per-label
  separation, no-operator behaviour, key folding) and the print setup model (page size, JSON round trip,
  unreadable driver block, copy clamping).
## 2026-12-08 - The reprint page prints through the same module

- The Reprint Labels receiving page now offers the same route: a plain click opens the label file, a
  Shift-click prints the queued tags from this module's own receiving layout.
- A shift-click prints only the tags that page just queued, so an operator never prints a tag another
  operator left in the queue.
- Nothing in the label itself changed; the page uses `PrintReceivingLabelsAsync` exactly as the
  receiving finish page does.

## 2026-12-07 - The module and its first label

- New module `Module_LabelPrinting` with one sub-module per label under `Labels\`.
- The main receiving label is rebuilt from the decoded geometry of
  `Expo - Receiving Label App ver 1.1.lbl`: the 11 x 8.5 landscape sheet, both logos, every text frame
  with its cap height, weight, underline and colour, the separator rule and the two bar codes.
- Text follows the label's own expressions: the tag title, the location-or-operator-variable line, the
  PO prefix rule, the single-versus-multiple package line, the "x of y" counter and the reprint banner.
- Printing uses `System.Drawing.Printing`, the same path the lot-marking overlay already uses, with the
  page set to the sheet the label is laid out for so a stale driver default cannot rotate it.
- Bar codes are encoded as Code 128 subset B by `Helper_Code128`, because the app carries no bar-code
  package and the label stores its symbology as an index the parser does not decode.
- `ViewModel_Receiving_Workflow` gained `PrintLabelsNativelyCommand`, and the finish page's
  **Print Label** button now runs it on Shift-click. A plain click still opens LABELVIEW.
- Tests: 15 label/template/barcode/mapper cases and 3 workflow cases (prints the queued tags, refuses an
  empty session, reports a printer failure).
