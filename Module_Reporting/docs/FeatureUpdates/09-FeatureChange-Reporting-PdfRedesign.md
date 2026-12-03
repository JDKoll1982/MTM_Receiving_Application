# 09-FeatureChange-Reporting-PdfRedesign

## Feature

The saved report PDF now mirrors the approved End of Day Report redesign: KPI cards replace the
dense receiving summary table, the dunnage report gains a summary by type with a units/skids
totals line, and the tables and image cards use the redesign's visual hierarchy.

## Required Outcome

- Receiving summary renders as KPI cards: one per active part-prefix category plus Non-PO, Other,
  and a highlighted Grand Total card. Values come from `WeightLbs` when the rows carry weights and
  from quantity otherwise.
- Dunnage renders its summary by type with an emphasized GRAND TOTAL row and a totals line such as
  `665 units / 13 skids`.
- Section headers keep the module accents (teal Receiving, amber Dunnage) and reuse the shared
  accent helper.
- Tables repeat their headers across page breaks, alternate row backgrounds, draw a divider when
  the PO changes, right-align comma-formatted numbers, and show storage locations as pill badges.
- Image cards are marked unbreakable so no card splits across pages. A gallery of more than three
  cards starts on a fresh page.
- Typography uses Segoe UI with standard ligatures disabled, which removes the missing `ti` glyphs
  (`Ac vity`, `Quan ty`, `Loca on`) seen in the earlier output.

> Superseded in part by
> `10-FeatureChange-Reporting-PdfLayoutAndOrientation.md`: the page is now portrait, the gallery
> page break is gone, pills are limited to the location columns, and the summary and gallery
> titles moved into their table headers.

## Files

- `Module_Core/Models/Reporting/Model_ReportSummaryCard.cs` (new)
- `Module_Core/Models/Reporting/Model_ReportSummaryTable.cs` (`Cards`, `TotalsText`)
- `Module_Reporting/Models/Model_ReportingPreviewRow.cs` (`StartsNewGroup`)
- `Module_Reporting/Models/Model_ReportingPreviewModuleCard.cs` (group flagging in
  `BuildRowByRowPreviewRows`)
- `Module_Reporting/Services/Service_Reporting.cs` (KPI card and dunnage totals construction)
- `Module_Reporting/Services/Service_ReportingPdf.cs` (KPI cards, summary emphasis, striping,
  dividers, pills, number formatting, fonts, unbreakable cards)

## Validation

- `dotnet build MTM_Receiving_Application.slnx`
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Module_Reporting"`
- Manual check: save a PDF for a day with receiving and dunnage activity and confirm the KPI
  cards, dunnage totals, striping, dividers, pills, comma formatting, and intact image cards.

## Notes

- Dunnage rows are one saved load each, so the totals line reports the row count as skids.
