# Quality gates: proof required

Use cloned test database/mock Infor and test inputs, and Save to PDF for Normal Labels, Mini Labels and Normal Print Paper. Do not print physical labels or write production data. Baseline and after screenshots/PDF in an approved artifact directory; no real employee, customer/PO, or vendor data in shared evidence.

## Check every action
- [ ] Route and gate match baseline; blocked routes never invoke; host/modal semantics match, no duplicate window or changed XamlRoot.
- [ ] All fields, default values, optional options, validation, state, focus/keyboard and commands preserved. Invalid primary stays open. Close/Cancel/Back do not enqueue or print; no duplicate async action.
- [ ] Empty, loading, valid, invalid, disabled, error, cancellation states visual and functional.
- [ ] Dark, Light, High Contrast; 100%, 125%, 150%, 200% Windows display scale plus text scaling where possible. Common window sizes (1280×720, 1600×900, 1920×1080 and narrow/restored), taskbar accounted for. No clipped buttons, labels, fields, artwork or scroll traps. Tab/Shift+Tab, screen reader, Enter/Escape, visible focus.
- [ ] Preview shows exact selected data and actual paper settings; current favorite orientation, margins, caption, printer, page range, zoom, page count and export behavior. Confirm both preview and PDF and print result on test path. No surprise printer or default changes.
- [ ] All variant output fields same as baseline values including warning/revision/rare conditionals. No mockup data/overlay, fake barcode, invented fields, altered quantity, duplicates, or missing rows.
- [ ] PDFs have correct physical page size and printable area. Render every page at readable scale: full content, no title-only page, cut-off, overlap, orphan heading, misplaced photo, illegible columns, missing label warning. Compare page count/order and row/label inventory.
- [ ] Capture actual screenshots and PDFs, note changes/deviations, test logs and outstanding verification. Record physically untested output as pending, not approved.

## Coverage matrix (fill in result/evidence)
| # | Action | Specific cases | UI pass | PDF pass | Evidence |
|---|---|---|---|---|---|
| 1 | Rack | 1/range, normalize, invalid, direction/no arrow, Code39 | | | |
| 2 | Home | 1/many parts, range, validation, arrow, tab | | | |
| 3 | Die | single/multi 2/3/4/5+, grouping, FGT and arrows | | | |
| 4 | Saved Receiving | groups/selection/current user, normal/mini, special warnings, lot cards + optional report, close pref | | | |
| 5 | Saved Dunnage | selection, UUID, normal/mini, inventories/status/raffle/UDC, no lot card | | | |
| 6 | Reprint | all 3 modules, histories/filters/columns, duplicate queue, queue scope, sizes, batch warnings, cancellation | | | |
| 7 | End of Day | date/areas, cap and count, no title-only page, empty/multi | | | |
| 8 | Delivery | scope/state, search, percentage 1–99, 13 columns/subsets/order, both orientations | | | |
| 9 | Analytics | History/Incoming, day/week/month, scopes, stats, plot and grayscale | | | |
| 10 | Dossier | location/part/range, 30/60/90/all, incoming/WO/locations, multi-part | | | |
| 11 | Transaction | invalid range/dates, six blank rows per part, physical use and pagination | | | |
| 12 | Message | presets, line count, attention/PO/CO/WO, validation, vendor/box/copies, live parity | | | |
| 13 | Heat/Lot | blank/all, search/part/toggle, shape/color, saved columns/sort, empty | | | |
| 14 | Book | cover/TOC permutations, selections shown vs hidden, photos/errors, custom rows, TOC accurate | | | |
| Shared | Preview | favorite/orientation, print type, page range, zoom, dynamic columns, corrections/export, error | | | |

## Automated tests
- Add/extend xUnit/FluentAssertions following current repo tests. Use catalog/gate, input validation and label templates with deterministic fixture IDs. Assert physical width/height, labels-per-page, element bounds, all variant fields, symbology/payload and page ordering, no barcode in templates that lack one. Test label grouping and reprint/saved duplicate/queue scopes.
- For table plan assert title/section starts, headers repeated, measured wrap/rows, no title-only pages, exact-fit/overflow, zero rows, many rows, multi-section, image captions, margins and saved orientation; compare renderer page counts and data. Current callers retain behavior with profile off.
- For book test planner actual page numbers, cover/TOC flags, photos unavailable, long custom fields, split and continuation. Reuse existing reference-book tests; no wholesale replacement.
- Existing suite/build first, targeted tests as each batch is implemented, full solution and explicit test csproj before delivery. If Windows SDK/environment absent, record as blocked; do not fake tests.

## Physical approval (not automated, only with explicit authorization)
- [ ] Approved printer/stock and margins/DPI match real labels. Correct stock 6×4/11×8.5, one label/page; no scaling/fit drift, no cut-line shift for 4×2 lot cards.
- [ ] Scan actual approved test barcodes for Rack Code39, Receiving/Volvo Code128 and all current variants, compare decoded payload to input, quiet zones intact. No real production barcode samples in the kit.
- [ ] Operator confirms visibility at working distance and handwriting space for transaction sheet; warning/marking colors and monochrome legibility, actual custom book photo quality.
- [ ] Stakeholder signs off each shared/customer-specific template; retain source geometry if approval missing.
