# Dunnage Book Generator

Last Updated: 2026-12-28

## Overview

The Dunnage Book tool generates a printable shop-floor reference book from selected dunnage parts. The book prints through the application's shared print preview and printer pipeline; it does not write an HTML file or open a browser.

The printed book is a native reference-book document built from the selected-only snapshot supplied by `Service_Tool_DunnageBook`:

- An optional branded cover with the configured title, selected type and part counts, generation date and operator.
- An optional table of contents with section numbers, selected part counts and exact physical page ranges.
- One section per dunnage type, starting on a fresh page. Every part is a composite card with its part ID, home location, quantity type, resolved custom fields in service order and current shared-root photo.

## How to Use

1. Open **Ship/Rec Tools** and select **Dunnage Book**.
2. Optionally set the book title and toggle the cover page and table of contents.
3. Use the type filter, search box, and Select all / Clear all to choose the parts to include.
4. Click **Generate Book** to open the shared print preview.
5. Review the pages and use the preview's print controls to print or save the job. The page count, contents ranges and footer numbers come from the plan the printer receives.

## Layout and Content Rules

- Layout uses the printer's actual printable area plus the reference-book safe insets (14.8 mm sides, 12 mm top, 9.5 mm bottom). Nothing is positioned in screen pixels or fixed Letter coordinates.
- The planner measures every heading, value and identifier. Long words break at the available width without ellipsis; blank values print as `Not specified`.
- Cards stay together when they fit a fresh page. At most three part cards share a page, and when a type has three or more cards the planner compacts the cards (including a three-column field grid on wide pages) so full pages hold three. A card taller than the printable body continues across pages with the part ID marked `(continued)` and the field label repeated on every continuation segment.
- Narrow printable areas stack the photo above the detail rows inside the same card; wider areas use the side-by-side composition with a compact two-column field grid so three typical cards fit on a landscape Letter page.
- The section number in the colored badge is centered horizontally and vertically.
- Photos are contained at their aspect ratio in a fixed frame and honor EXIF orientation so sideways phone photos print upright. Missing, unreadable or corrupt photos use `Assets\DunnageBookNoImage.png`; if that asset is unusable, a bordered text placeholder is drawn.
- The contents page ranges and every `Page X of Y` footer are stamped from the complete logical plan, including the physical cover and contents pages. Print ranges and copies keep the original logical page numbers.
- The cover logo uses `Assets\MTMLogo.jpg`; if unavailable, a plain company name is printed without a broken-image box.

## Design Decisions

- The book is a single semantic `ReferenceBook` block on the existing table-shaped `Model_PrintDocument`. It keeps the normal-paper print type and shared preview, printer setup, copies, range and print-again behavior.
- The shared renderer owns an opt-in reference-book profile: `Helper_ReferenceBookPagePlanner` builds the immutable page plan and `Helper_ReferenceBookPageRenderer` paints only the measured primitives. Generic Text/Image/Table reports keep their existing layout and shaping controls.
- The fixed semantic book is intentionally excluded from the generic column shaping and corrections controls; the contents layout and identity rows are not user-reshapable.
- The content snapshot in `Model_PrintReferenceBook` is captured once when the document is built: selected section order, card fields, current shared-root photo bytes, cover metadata, generation date and operator. Preview, print and print-again read the same snapshot.
- Print colours, type sizes and physical targets live in `Helper_ReferenceBookStyle` as print-only values, independent of the WinUI light and dark themes.
- No database, schema, stored procedure, selection workflow or image import behavior changed.

## Files

- `Module_ShipRec_Tools/Helpers/Helper_Tool_DunnageBookPrintDocument.cs` — builds the semantic reference-book snapshot.
- `Module_ShipRec_Tools/Services/Service_Tool_DunnageBook.cs` — reads selected data, shared-root photos and bundled assets, then delegates to the helper.
- `Module_ShipRec_Tools/ViewModels/ViewModel_Tool_DunnageBook.cs` and `ViewModel_Dialog_DunnageBookPreview.cs` — selection and shared preview launch.
- `Module_ShipRec_Tools/Views/View_Tool_DunnageBook.xaml` — selection screen.
- `Module_Shared/Models/Printing/Model_PrintReferenceBook.cs` — generic semantic content records.
- `Module_Shared/Models/Printing/Model_PrintReferencePlan.cs` — planned page and drawing primitive records.
- `Module_Shared/Helpers/Helper_ReferenceBookStyle.cs` — print palette, type sizes and millimetre targets.
- `Module_Shared/Helpers/Helper_ReferenceBookPagePlanner.cs` — wrapping, pagination, page ranges and footer stamping.
- `Module_Shared/Helpers/Helper_ReferenceBookPageRenderer.cs` — System.Drawing painter and PDF page rasterizer.
- `Module_Shared/Helpers/Helper_SharedPrintTablePageRenderer.cs` — dispatches the opt-in profile and keeps generic table rendering unchanged.
- `Module_Shared/Services/Service_SharedPrintPreviewLauncher.cs` — passes physical page bounds into the shared plan.
- `Module_Shared/Services/Service_SharedPrintPdf.cs` — writes reference pages from the same plan through the shared renderer.
- `Module_Shared/Settings/PrintValidationRules.cs` — validates reference-book content before printing.

## Tests

- `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Helper_ReferenceBookPagePlannerTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_Shared/Printing/Helper_SharedPrintTablePageRendererTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_Shared/ViewModels/ViewModel_Shared_PrintTableOptionsTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_Shared/Services/Service_SharedPrintPdfTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/Services/Service_Tool_DunnageBookTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_ShipRec_Tools/ViewModels/ViewModel_Dialog_DunnageBookPreviewTests.cs`

## Validation

```powershell
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~DunnageBook|FullyQualifiedName~ReferenceBook|FullyQualifiedName~SharedPrintTablePageRenderer"
dotnet build MTM_Receiving_Application.slnx
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
```
