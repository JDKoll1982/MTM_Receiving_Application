<!--
[DOC-META-START]
- File Name: CurrentStatus2026-12-10.md
- Description: What this session changed across the shared print stack, the Material Availability board reports and the workflow print buttons, plus what is left to do.
- Last Updated: 2026-12-10
[DOC-META-END]
-->

# Current Status — 2026-12-10

Last Updated: 2026-12-10

Everything below is committed on `master` and pushed to origin.

## 1. The shared print control no longer opens a window

- `Control_Shared_PrintControl` is a row of **plain print buttons**. It shows one button for a page that
  prints one kind of thing, two for a label plus mini label, three when a master label is also offered.
  `Ctrl+P` sends the first button's job. The printing help sits beside them as a Segoe Fluent `?`.
- The button row keeps one height in every state, so a job starting or failing never moves a sibling
  control, and the buttons disable (without collapsing) while a job is running.
- Every hosting surface shows its own wording, for example `Print Receiving Label(s)`,
  `Print Mini Receiving Label(s)`, `Print Master Receiving Label(s)`.

## 2. The unified print window is deleted

Removed: `View_Shared_PrintWindow`, its five page controls and view models, the window strip control,
`IService_SharedPrintWindowLauncher` and its service, `Enum_PrintWindowPage`,
`Model_PrintWindowPageDefinition`, `Model_PrintControlItem.OpensPage`, the DI registration and the
window's test file (10 tests). Nothing opens a print window any more; there is one way to print.

## 3. The Material Availability board prints through the browser

- `Helper_Tool_MaterialAvailabilityTransactionSheet` and `Helper_Tool_MaterialAvailabilityPartDossier`
  build the two reports as **HTML** in the report designs' own geometry.
- `IService_SharedHtmlPrinter` / `Service_SharedHtmlPrinter` write the document to
  `%TEMP%\mtm-print-documents`, open it in the machine's default browser and let the browser raise its
  print dialog (a script in the page calls `window.print()`). The print service, the preview and the
  HTML-to-image renderer are no longer used by this board; `Helper_HtmlPageImageRenderer` is deleted.
- The board asks **what to print first** (Part Dossier / Transaction Sheet), then sends that one
  document. Printing is disabled until a search has loaded cards.

## 4. Report layout fixes that came out of the preview

- **Transaction sheet:** four cards per page (raised from five so the write-in rows are worth writing
  in), blank placeholder cards keeping a short last page the same size, and darker location-table rules.
- **Stock & Supply report:** one part per page, a table longer than a page continues with `(cont.)` and
  the part band repeated, per-table totals, and an empty-state sentence per section.
- Page images placed by the shared renderer now scale on both sides and centre themselves instead of
  being squashed when the printer's area is narrower than the picture.
- Both documents are one HTML file each, so the browser pages them: verified by printing them headless —
  12 cards gave 3 pages, 3 parts gave 3 pages.

## 5. Workflow print buttons

| Workflow | Buttons at the end |
| --- | --- |
| Receiving | `Print Receiving Label(s)` · `Print Mini Receiving Label(s)` · `Print Master Receiving Label(s)` |
| Dunnage | `Print Dunnage Label(s)` · `Print Mini Dunnage Label(s)` · `Print Master Dunnage Label(s)` |
| Volvo | `Print Volvo Label(s)` · `Print Saved Volvo Label(s)` · `Print Master Volvo Label(s)` (no mini) |

Dunnage and Volvo already had their own print commands, so they were relabelled rather than rewired.

## 6. Validation

- `dotnet build MTM_Receiving_Application.slnx` — clean.
- `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` —
  **2417 passed, 0 failed, 290 skipped**.
- Two pagination tests pin the sheet's four cards per page and the dossier's one part per page; the
  board print tests pin the prompt-then-browser flow and the disabled state before cards load.

## What Is Next

1. **Look at the new button rows in the running app.** The Dunnage and Volvo completion panels were
   relabelled in place; their order and spacing have not been eyeballed yet. The Reprint pages also lost
   two buttons this session, so their strip is worth a glance at the same time.

## Closed since this document was written

- **The block-document builders.** Only two were still reachable, and both feed a detail dialog; the four
  report-shaped builders were called by tests alone. The four are retired, the two dialog builders stay,
  and the assertions they carried now pin the HTML the board actually prints.
- **Spec `020-unified-print-preview`.** It was never 021, it was already marked completed with all 142
  tasks closed, and it described a window that no longer exists. The folder is deleted and every pointer
  to it is gone; its history stays in the module change logs.
- **The print settings surface.** It was never lost with the window: `View_Settings_Printing` is reachable
  from the Settings Core navigation hub, saves a printer per print type, and `MainWindow` sends an operator
  there when a print type has no printer. Nothing needed building.
- **The Material Availability working documents.** The reference JPGs and design specs are already gone
  from the root; only test fixtures and a module documentation image remain anywhere outside `docs/`.
- **The LABELVIEW fallback on the Reprint pages.** Removed, together with the label-file mini route and the
  automatic label open after queueing. Reprinting now queues, then prints from the application's own
  layouts; the miniature item prints natively where a miniature layout exists.

Validation after that pass: `dotnet build MTM_Receiving_Application.slnx` clean, and
`dotnet test …Tests.csproj` green at **2421 passed, 0 failed, 292 skipped**.
