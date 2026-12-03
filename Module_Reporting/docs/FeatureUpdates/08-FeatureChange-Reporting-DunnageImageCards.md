# 08-FeatureChange-Reporting-DunnageImageCards

## Feature

The saved report PDF adds an image-card section to the Dunnage report, after the existing
row-by-row detail table. Each dunnage part that has its own stored photo gets one card with the
photo and that part's included-column values, laid out two cards per row.

## Decisions

- The detail table keeps every Dunnage row exactly as before.
- Only the part photo counts. Parts without their own photo stay in the table and get no card.
  The dunnage type image is not used as a fallback.
- One card per unique part. A part that appears on several rows is combined into a single card
  using the same grouped value rules the preview already uses (quantities sum, differing text
  shows the existing mixed-value placeholders).
- Card columns follow the report's included-column configuration.

## Implementation

- `Module_Reporting/Contracts/IService_ReportingDunnageImages.cs` and
  `Module_Reporting/Services/Service_ReportingDunnageImages.cs` resolve part photos through the
  dunnage module's service boundary (`IService_MySQL_Dunnage`, `IService_DunnageImageStorage`)
  and return part id to absolute image path. No stored procedure or schema change.
- `Module_Dunnage/Contracts/IService_DunnageImageStorage.cs` gains `GetDisplayAbsolutePath`,
  which prefers the synced local cache and falls back to the shared image root.
- `Module_Core/Models/Reporting/Model_ReportRow.cs` gains `ImagePath`, filled only by
  `Service_Reporting.GetDunnageHistoryAsync`.
- `Module_Reporting/Models/Model_ReportingPreviewImageCard.cs` and
  `Model_ReportingPreviewImageField.cs` describe one card.
- `Module_Reporting/Models/Model_ReportingPreviewModuleCard.cs` gains `BuildImageCards()`.
- `Module_Reporting/Services/Service_ReportingPdf.cs` renders the "Item Images" section as a
  two-column grid. A photo that is missing on disk is skipped rather than failing the PDF.

## Validation

- `dotnet build MTM_Receiving_Application.slnx`
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter "FullyQualifiedName~Module_Reporting"`
- Manual check: open a Dunnage report with at least one part photo, save the PDF, and confirm the
  detail table is unchanged and the image cards follow it, two per row.
