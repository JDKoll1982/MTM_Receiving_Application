# Change Log

Last Updated: 2026-12-08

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
