# Data Model: Print Labels Directory Page

## Model_PrintLabelsItem

One button inside a panel.

| Field | Type | Rules |
|---|---|---|
| `Key` | `string` | Stable key from `Helper_PrintLabelsCatalog`; never localized |
| `Title` | `string` | Exact button text from the spec's Verbatim Constraints |
| `Description` | `string` | Short helper text, optional |
| `IsEnabled` | `bool` (observable) | Defaults true; set by gate evaluation |
| `DisabledReason` | `string?` (observable) | Non-null when disabled; drives the tooltip |
| `HasDisabledReason` | `bool` | `DisabledReason` is non-empty |

## Model_PrintLabelsPanel

| Field | Type | Rules |
|---|---|---|
| `Title` | `string` | One of the eight panel titles |
| `Items` | `ObservableCollection<Model_PrintLabelsItem>` | Ordered as specified |

Panels are created collapsed (Expander `IsExpanded` defaults false in XAML).

## Model_PrintLabelsGateInputs

| Field | Type | Meaning |
|---|---|---|
| `IsSignedIn` | `bool` | `EmployeeNumber is > 0` |
| `HasReceivingQueueRows` | `bool` | Receiving active label queue has rows |
| `HasDunnageQueueRows` | `bool` | Dunnage active label queue has rows |
| `HasLotCodeCardRows` | `bool` | At least one saved receiving row needs a lot code card |
| `UnavailableItemKeys` | `IReadOnlyCollection<string>` | Item keys whose service/factory is unavailable |

## Gate rules (Helper_PrintLabelsGate)

| Items | Disabled when | Tooltip reason |
|---|---|---|
| Master Receiving Label, Master Non-Inventoried Label, Master Volvo Label, Mini Part Labels, Volvo Label | `!IsSignedIn` | Sign in before printing this label. |
| Lot Code Cards | `!HasLotCodeCardRows` | No saved receiving label needs a lot code card. |
| Print Saved Labels (Receiving) | `!HasReceivingQueueRows` | No saved receiving labels are in the queue. |
| Print Saved Labels (Non-Inventoried) | `!HasDunnageQueueRows` | No saved non-inventoried labels are in the queue. |
| Any item in `UnavailableItemKeys` | always | This print source is not available. |

## Modal input models

- `Model_PrintLabels_EndOfDayReportInput`: `StartDate`, `EndDate`, `IncludeReceiving`, `IncludeDunnage`, `IncludeVolvo`. Validation: both dates present, start <= end, at least one area ticked.
- `Model_PrintLabels_DeliveryScheduleInput`: dates, Part/PO/Supplier/Carrier/Quick search strings, `SearchAll`, five scope flags, `ShowNearFilled`, near-fill percentage text, open/closed/on-time/late flags. Validation: if both dates present, from <= to; near-fill percentage parses or falls back to 90.
- `Model_PrintLabels_ReceivingAnalyticsInput`: From/To dates, `IsIncoming`, period (Day/Week/Month), five scope flags. Validation: both dates, from <= to, at least one scope.
- `Model_PrintLabels_PartDossierInput`: mode (`Location`, `Part`, `LocationRange`), `SearchTerm`, `RangeStart`, `RangeStop`, `HighlightOption` (30/60/90/All). Validation: single search term required for Location/Part; both range bounds required for LocationRange.
- `Model_PrintLabels_TransactionSheetInput`: `RangeStart`, `RangeStop`, `ReceiptStart`, `ReceiptEnd`. Validation: both range bounds required; if both receipt dates present, start <= end.
- `Model_PrintLabels_HeatLotInput`: optional `SearchText`, optional `PartId`, optional `FromDate`, `ToDate`. Validation: if both dates present, from <= to. Blank means all enabled lots.
- `Model_PrintLabels_BookInput`: `CoverTitle`, `IncludeCoverPage`, `IncludeTableOfContents`, `TypeFilter`, `SearchText`, selected part ids. Validation: at least one part selected (title falls back to default when blank).

## Existing entities reused

- `Model_ReceivingLoad`, `Model_DunnageLoad`, `Model_MasterLabelSourceRow`, `Model_PrintSavedLabelRow` (existing).
- `Model_ReportingPreviewSettings`, `Model_ReportSection`, `Model_ReportRow` (existing).
- `Model_Tool_DeliveryScheduleLine`, `Model_Tool_ReceivingAnalytics`, `Model_Tool_MaterialAvailabilityCard`, `Model_Tool_LotMarking`, `Model_Tool_DunnageBook_TypeGroup` (existing).
- `Model_PrintDocument`, `Model_PrintPreviewRequest`, `Model_PrintJobResult` (existing).
