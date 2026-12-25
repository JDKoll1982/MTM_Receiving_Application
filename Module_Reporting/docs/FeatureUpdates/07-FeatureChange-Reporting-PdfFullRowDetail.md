# 07-FeatureChange-Reporting-PdfFullRowDetail

## Feature

The saved report PDF now always carries the fully detailed row-by-row breakdown for the report
date range, even when the on-screen preview is set to a combined display mode.

## Why

The preview options let an operator collapse rows into unique part numbers or unique
part/lot combinations. The PDF was built from those already-collapsed preview rows, so a saved
report could drop individual transactions. The PDF is the record of the day, so it must list
every row.

## Required Outcome

- The PDF detail table renders every row from the module's report data, one row per transaction,
  ordered by part name (A–Z, case-insensitive).
- Column inclusion still follows the saved report configuration; only the row shape changes.
- Grouped display mode and preview sorting no longer affect the PDF.
- The on-screen preview keeps its existing grouped behavior.

## Files

- `Module_Reporting/Models/Model_ReportingPreviewModuleCard.cs`
  (`BuildRowByRowPreviewRows`, shared `CreatePreviewRow` helper)
- `Module_Reporting/Services/Service_ReportingPdf.cs` (detail table source plus a note stating
  every row is included)
- `MTM_Receiving_Application.Tests/Unit/Module_Reporting/Models/Model_ReportingPreviewModuleCardTests.cs`
- `MTM_Receiving_Application.Tests/Unit/Module_Reporting/Services/Service_ReportingPdfTests.cs`

## Validation

- `dotnet build MTM_Receiving_Application.slnx`
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Module_Reporting"`
- Manual check: choose a combined display mode in the preview, save the PDF, and confirm the
  detail table lists every transaction row for the date range.

## Notes

- Rows are emitted in part-name order so the same part's transactions sit together in the saved PDF.
  The on-screen preview keeps its own grouping and sort options.
