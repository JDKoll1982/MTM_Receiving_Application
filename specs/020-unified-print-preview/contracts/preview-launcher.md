# Contract: preview launcher

`IService_SharedPrintPreviewLauncher`, in `Module_Shared/Contracts`, implemented by `Service_SharedPrintPreviewLauncher`. Every surface in FR-002 reaches the one window through this contract and nothing else (FR-014, SC-005).

## Shape

```csharp
public interface IService_SharedPrintPreviewLauncher
{
    Task<Model_PrintJobResult> ShowAsync(Model_PrintPreviewRequest request);
}
```

`Model_PrintPreviewRequest` carries the document, the print type key, the owner window handle, the retained job data and a cancellation token. `Model_PrintJobResult` is the shape described in `data-model.md`.

A document is either label pages or an ordered body of `Model_PrintBlock` (text lines, images and tables). The launcher never inspects a surface's content to decide what to show: the print type's catalogue entry says label or table, and the body says where each line, image and table goes. A body with no table still opens, so a report that is a chart and a few summary lines reaches the same window as a thirteen-column schedule.

## What the contract promises

- **One window, one view model.** `ShowAsync` opens `View_Shared_PrintPreviewWindow` with `ViewModel_Shared_PrintPreview`, centred on the owner, resizable, carrying the document title (FR-014, FR-015). There is no second preview anywhere in the solution.
- **The preview is the confirmation.** `Print` sends the job to the chosen printer and opens no dialog of the application's or the printer's (FR-010). Closing without printing returns a cancelled result and sends nothing (FR-012).
- **The page shown is the page printed.** The window renders the job's own document through the job's own page handler and the printer's own paper and printable area (FR-003, FR-078).
- **The exception path is separate.** `Print setup` opens the printer's own setup for one job through `Helper_PrintDialog` and never appears on the ordinary `Print` path (FR-013).
- **One job at a time.** While a job is prepared or sent the action is disabled; a second activation produces no second job (FR-070). The surface's own flag is the guard, and the launcher refuses a concurrent call for the same surface.
- **Cancellable, off the UI thread.** Preparation and spooling run on a worker thread and honour the token; closing the window abandons them and starts no printer job (FR-069). Every UI update is marshalled back with `DispatcherQueue`.

## Names and behaviours a caller codes against

| Action | Behaviour |
|---|---|
| `Print` | Sends to the chosen printer. Disabled while a job is active, and when no printer is usable. |
| `Print setup` | Opens the printer's own setup for this job only, then offers the result back as the saved setup. |
| `Export to Excel` | Table print types only. Writes the visible columns in on-screen order and the rows shown, in order. |
| `Print again` | Repeats the retained job with the setup that was used. Never reads the shared queue. |
| `Details` | Shows the diagnostic text from the result. |
| `Reconfigure`, `Use printer defaults` | Offered when a saved setup no longer applies. |

Page range choices are all pages, current page and custom range. Orientation choices are portrait and landscape. Colour choices are colour and grayscale. The print type decides whether table shaping may exist at all: on a label print type the column list, the sort, the corrections option and `Export to Excel` never appear, 0% of the catalogue (FR-030, SC-004). The document decides whether they are offered on a table type: they appear only when the body holds at least one table block, so a table type whose document is a chart and four summary lines opens the same window with no shaping controls and no export.

## Outcome wording

The result reads as sent to the printer, for example `Sent 12 labels to Receiving Printer`, and never claims a page physically printed (FR-072). A failure names the printer or the setting that failed and offers another attempt; an uncertain submission is not retried automatically (FR-071).

## What the tests code against

`ViewModel_Shared_PrintPreview` is tested with a document of known page count and a stubbed capability service, asserting on the returned `Model_PrintJobResult`: outcome, printer, copies, page count and a non-empty `JobId`. The window itself is not driven in unit tests; job construction and result mapping are.
