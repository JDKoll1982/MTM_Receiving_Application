# Printed document and shared preview specification

## Principles
Design for warehouse work first: large key identifiers, clear hierarchy, predictable position, high contrast. Ink-efficient white backgrounds, black/near-black label content, restrained rules. Use existing MTM logo. For normal paper selectively reuse existing reference-book print palette (Ink #172B37, Accent #28586A, Muted #4D626E, Rule #BAC7CC, Pale #F1F5F5). Never use these hardcoded values for app UI themes. Printed color must distinguish in monochrome; retain operational red/color/shape codes and caution warnings exactly. Mockup bars/values are placeholders.

No change to semantic fields, identifiers, quantity, revisions, warnings, labels per page, page ordering, group/sort, filters, data sources or printed values for appearance. Do not repurpose a field, replace a field with a KPI, invent status, or omit content because sample mockups have fewer fields. Apply styling to rare variants too. Give long values bounded fit or wrap without losing characters; exceptions that need reflow require approval and testing.

| Physical family | Nominal stock | Required constraints |
|---|---|---|
| Rack, Home, Die, Message, Receiving Mini, Dunnage Mini | 152.4 × 101.6 mm (6 × 4) | One label/page, arrows, stock, orientation, and calibration |
| Receiving Normal, Dunnage Normal, Volvo Normal | 279.4 × 215.9 mm (11 × 8.5) | One label/page; existing registration, revision, warnings, barcodes, variants |
| Lot Code Cards | 11 × 8.5 landscape, 4 × 2 grid | Exact cutting geometry, eight cards/sheet, glyphs, colors, markings, repeat/sheet rules |
| Reports/Book | Normal Print Paper favorite/format | Honor saved orientation/margins; mockup landscape is illustrative |

Nominal stock is not usable area. Maintain mm/DPI and physical margin conversion, measure actual printable rectangle, preserve printer calibration. No barcode resizing below scanner acceptance; preserve quiet zones, error handling, symbology and payload. Rack Code39, Receiving and Volvo normal Code128 as defined in templates; don't add barcodes where none defined. Preserve barcode value text and readable ID. Scanner verification must use approved actual test labels and stock, not raster mockups. Placeholder sample bars deliberately non-scannable. Actual labels must not have mockup overlays.

## Pipeline
1. Maintain Model_PrintDocument from Service_LabelPrinting_PrintDocuments or existing label service; preserve input/filter/template models.
2. Refactor named Model_LabelElement geometry/typography in existing Label_*Template; retain shared Helper_LabelPageRenderer. Preserve logo, header, conditional fields, overlays, rotation and SKU exceptions. Inspect all callers: output can change for other modules. Change a shared template once, no forks per action. If layout calibrated/customer-mandated, preserve and seek approval.
3. Reports: plan layout using Model_PrintBlock/columns and Helper_SharedPrintTablePageRenderer. If needed add scoped opt-in report styling/row measurement profile whose defaults preserve unrelated callers. Resolve measured heights, wraps, table headers, images/captions and pagination in common plan. Keep reference book special planner. Verify QuestPDF via Service_SharedPrintPdf and GDI preview/print both honor plan/metrics. Never fix PDF only.
4. Shared preview: printer/favorite top, preserve paper/orientation/margins, column selection/order/sort, Excel export, corrections, navigation, zoom/fit, page range, results, Print/Cancel and command gates. Use exact snapshot; adjustments recompute plan and preview consistently. Keep owner/window behavior. No auto-print on open. Verify latest favorite comment orientation fix.
5. No new third-party rendering dependencies; retain QuestPDF/GDI, native XAML and resources. Add focused tests around print plan/templates and default configuration. If HEAD already handles a change, document that; avoid duplicate abstractions.

## Normal paper visual grammar
- Compact company/logo header, report title, filter/date/context line, actual source totals. Avoid decorative stock label footer. Generated dates and page counters from plan only.
- High-contrast column headers, fine rules; right-align quantities/counts; stable IDs/PO/part widths; wrap/continue. Distinct font weights and legible sizes. Dense 13-column Delivery stays readable; test both orientations according to favorite and saved column ordering. No lost fields. If favorite orientation incompatible, guide through existing favorite controls, don't override.
- Keep heading + first data row together, repeat column headers on continuation, prevent blank/title-only pages and orphan footers/captions. Test zero, exact fit, spill by one, multiple sections, hundreds of rows. Source number/date formats preserved.
- Display printed count when cap differs from total; preserve cap/order unless approved. Explain narrowing filters in UI rather than silent loss.
- Transaction: six blank write-in rows per part, starting 7–9mm physical row height when stock permits; advance page rather than shrinking below handwriting usability. Fine visible rules, preserve “Skids / Pkgs”.
- Analytics: retain actual values, intervals and chart; keep legend adjacent, data and axes clear in grayscale. If adding caption use model + shared page plan, not decorative mockup chart.
- Reference book: keep typed groups, actual photos + missing/unreadable fallback, cover/TOC flags, true TOC page numbers. Existing block renderer; refine density/heading/photo aspect only after visual audit. No cover when disabled.

## Verification
Use test fixtures and “Save to PDF” for both label printer types and Normal Print Paper; compare actual physical dimensions, margins, counts, GDI/PDF fit, variants and barcode data. Render every PDF page and inspect. Before shared templates reach production, require operator verification of stock registration, cut lines, scanner success and customer formats. If physical check unavailable, mark pending, no claim of production readiness.
