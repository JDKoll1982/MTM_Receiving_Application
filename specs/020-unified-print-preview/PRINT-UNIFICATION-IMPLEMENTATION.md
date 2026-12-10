# Print Unification — Implementation Notes

Last Updated: 2026-12-08

The detail behind every row of `PRINT-UNIFICATION-SUGGESTIONS.md`. The IDs match: P-01 there is P-01
here. Each section says what exists today, what to build, which files carry the change, the rules that
apply, and what "done" means.

Effort: **S** a day or less, **M** one to two days, **L** three days or more.

## Where printing stands today

Three groups of code print paper, and they do not share a front door.

| Where the operator prints | What it does | Code |
| --- | --- | --- |
| Receiving finish page — **Print Label** | Plain click opens the `.lbl` in LABELVIEW; **Shift**-click shows the app's print preview of the tags that were just saved | `Module_Receiving/Views/View_Receiving_Workflow.xaml.cs` (`OnPrintLabelClick`), `ViewModel_Receiving_Workflow.PrintLabelsNativelyAsync` |
| Receiving finish page — **Print Mini Label** | Opens the mini label file in LABELVIEW | `ViewModel_Receiving_Workflow.OpenMiniReceivingLabelAsync` |
| Reprint Labels (receiving) — print panel | Same two routes as the finish page, over the rows that reprint queued | `Module_Reprint/ViewModels/ViewModel_Reprint_ModuleBase.cs`, `ViewModel_Reprint_Receiving.PrintQueuedLabelsFromApplicationAsync` |
| MainWindow footer buttons | Up to twelve per-user buttons (four across, three rows), each opening a `.lbl` in LABELVIEW | `MainWindow.xaml.cs` (`OpenLabelAsync`), `Service_SettingsUserLabelButtons` |
| Shell action bar — **Overlay** | The lot marking pass: add the coloured symbol to a printed tag, or print a cut-out card sheet | `Module_Receiving/Services/Service_ReceivingLabelOverlay.cs`, `Helpers/Helper_LabelOverlayPrinter.cs` |
| Dunnage, Volvo, master label dialog | Open their own `.lbl` in LABELVIEW | `ViewModel_Dunnage_WorkFlowViewModel`, `ViewModel_Volvo_ShipmentEntry`, `ViewModel_Shared_MasterLabelDialog` |

The print settings are split three ways:

| Setting | Where it lives | Scope |
| --- | --- | --- |
| LABELVIEW executable | `Core.LabelView.ExecutablePath` through `IService_SettingsCoreFacade` | Whole machine |
| Footer buttons and their paths | `Core.LabelView.MainWindowButtons`, `Core.LabelView.MainWindowButtonRows`, `Receiving.UserLabels.*` | Per operator |
| Label files per module | `Receiving.Labels.*`, `Dunnage.Labels.*`, `Volvo.Labels.*` | Whole machine, legacy fallback |
| Label print setup (printer, tray, copies) | `LabelPrinting.<LabelKey>.PrintSetup` through `IService_LabelPrintSettings` | Per operator, per label |
| Overlay print setup and card margins | A JSON file on the PC, through `Service_ReceivingLabelOverlaySettings` | Per PC |

Two shared helpers already exist and every suggestion below reuses them rather than adding a third way
to print: `Module_Shared/Helpers/Helper_PrintPreview.cs` (preview window), `Helper_PrintDialog.cs` (the
printer's own dialog) and `Module_Shared/Models/Printing/Model_PrintSetup.cs` (what a setup holds).

---

## P-01 — Quick Print button

**What it is.** One click prints the labels with the printer and tray used last; the preview becomes a
second, optional action.

**Today.** Printing a native tag means holding Shift and then working through a preview window and the
printer's dialog: four interactions for the ordinary case of "the same printer as yesterday". The
preview is genuinely useful the first time and for a change of printer, and wasted effort every time
after.

**What to build.**

- `Service_LabelPrinting` gains a path that prints without the preview:
  `Task<Model_LabelPrintResult> PrintReceivingLabelsAsync(tags, Model_PrintSetup setup)` — the document
  builder already exists (`CreateDocument`), so this is the `document.Print()` call the direct method
  already makes, with the saved setup applied instead of only a printer name.
- The receiving finish page and the reprint panel call the preview **only** from a "Preview or change
  printer…" action.
- Quick print reports through the same `Model_LabelPrintResult`, so the status text is unchanged.

**Work.**

- `Module_LabelPrinting/Services/Service_LabelPrinting.cs`: add the setup-driven direct print; keep
  `PreviewReceivingLabelsAsync` as it is.
- `Module_LabelPrinting/Contracts/IService_LabelPrinting.cs`: one new method.
- `ViewModel_Receiving_Workflow.PrintLabelsNativelyAsync` and
  `ViewModel_Reprint_Receiving.PrintQueuedLabelsFromApplicationAsync`: call the direct method first;
  the preview moves to its own command (P-02).
- Tests: a direct print with a saved setup applies that setup; a missing printer still reports the same
  way.

**Rules.** The job must never write the printer's stored defaults — `Helper_PrinterDevMode.TryApply`
already guarantees that, so keep using it.

**Done when.** A second run of the same labels is one click and one progress-free return to the finish
page, and the preview is still reachable without holding a key.

**Effort S · Risk Low · Needs nothing.**

---

## P-02 — One print control instead of two buttons and a secret

**What it is.** A single Print control with a small menu: **Print**, **Preview…**, **Mini label**,
**Reprint copy**. The "hold Shift" trick goes away.

**Today.** Two buttons sit side by side on the finish page, and which one prints from the app depends on
a modifier key nobody is told about. `OnPrintLabelClick` reads
`InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift)`; the same pattern is repeated in
`View_Reprint_ModulePage.OnPrintLabelClick`. The tooltip is deliberately not a literal string in XAML
(a help-service test forbids it), so there is nowhere for that hint to live either.

**What to build.**

- A `SplitButton` (or a `Button` with a `MenuFlyout`) in both places. Primary action: **Print** (P-01).
  Menu: **Preview and printer…**, **Print mini label**, and later **Print card sheet** (P-08).
- `ViewModel_Receiving_Workflow` and `ViewModel_Reprint_ModuleBase` expose
  `PrintMenuItems` (a small record list: caption, command, is-enabled) so the view stays a view.
- The code-behind handlers that sniff Shift are removed.

**Work.**

- `Module_Receiving/Views/View_Receiving_Workflow.xaml`: replace the two buttons with the split control;
  delete `OnPrintLabelClick`'s shift branch in the code-behind.
- `Module_Reprint/Views/View_Reprint_ModulePage.xaml(.cs)`: same, inside the existing print panel.
- Both view models: `PrintCommand` (quick print), `PreviewPrintCommand`, `PrintMiniLabelCommand`.
- Remove the now-unused `PrintQueuedLabelsNativelyCommand` / `PrintLabelsNativelyCommand` names, or keep
  them as the quick-print command with a clearer name.

**Rules.** `x:Bind` only; no literal `ToolTipService.ToolTip` strings in Module_Receiving XAML —
`View_Receiving_TooltipUsageTests` requires every tooltip to come from the help service, so the menu
captions and `AutomationProperties.Name` carry the wording instead. Font sizes and spacing must come from
`TypeRamp.xaml` and `Spacing.xaml`.

**Done when.** An operator who has never used the screen can print, preview, or print the mini label
without being told a key exists.

**Effort S · Risk Low · Needs P-01.**

---

## P-03 — Print the same thing again

**What it is.** After a job, one action repeats those exact labels with the same setup.

**Today.** The finish page forgets the job once the operator moves on: `_labelsFromLastSave` is cleared
at PO entry, and the reprint page drops its remembered load ids on reset. A second copy, or one more tag
because one jammed, starts from the queue.

**What to build.**

- Keep the last job in the view model: the tags, the setup used, the count printed, and the time.
  `Model_LabelPrintResult` already carries the count; extend it with `PrinterName` so the message can
  say where it went.
- Expose **Print these again** while the last job exists, and clear it on a new receipt or a reset.
- On the reprint page the same button re-runs the last queue print for `QueuedLoadIds`.

**Work.**

- `Module_LabelPrinting/Models/Model_LabelPrintResult.cs`: add `PrinterName`.
- `Service_LabelPrinting`: fill it in both paths.
- `ViewModel_Receiving_Workflow`, `ViewModel_Reprint_ModuleBase`: a `LastPrintJob` record and the command.
- Tests: the repeat uses the remembered tags, not the session; it is hidden once the receipt changes.

**Done when.** A jammed tag is reprinted from the finish page in one click.

**Effort S · Risk Low · Needs P-01.**

---

## P-04 — One print settings store

**What it is.** Every label's printer, tray, copies and driver settings live in one per-operator store —
including the overlay's.

**Today.** Two stores describe the same thing. `IService_LabelPrintSettings` keeps
`LabelPrinting.<LabelKey>.PrintSetup` per operator through the settings core, while the overlay keeps
`Model_LabelOverlayPrintSettings` in a JSON file on the PC (`Service_ReceivingLabelOverlaySettings`).
Its own remarks explain why it is a file ("the values describe this PC's printer, not the person"), which
was true before the label module had a per-person store. Two answers to one question is how a machine
ends up printing tags to one tray and cards to another for no reason.

**What to build.**

- `Model_PrintSetup` becomes the single shape. Add the overlay's two extra fields (`Format`,
  `CardSheetMarginInches`) to a derived `Model_CardSheetPrintSetup`, or keep them as settings keys and
  leave `Model_PrintSetup` as the common part.
- `Service_ReceivingLabelOverlaySettings` reads and writes through `IService_LabelPrintSettings` (or the
  same settings core category with its own label key, for example `ReceivingCardSheet`).
- One-time migration: if the local file exists and the settings row does not, seed the row from the file
  and keep the file untouched as a backup.

**Work.**

- `Module_Receiving/Models/Model_LabelOverlayPrintSettings.cs`: keep or fold into the shared model.
- `Module_Receiving/Services/Service_ReceivingLabelOverlaySettings.cs`: swap the file for the settings
  core, add the migration read.
- `Module_LabelPrinting/Services/Service_LabelPrintSettings.cs`: no change beyond accepting the extra
  keys if the overlay keeps them separate.
- Tests: a stored overlay setup is read back per operator; the migration seeds once and never overwrites.

**Rules.** Settings reads and writes go through `IService_SettingsCoreFacade`; no new file store. The
settings core already scopes rows per user, so nothing here needs a new table.

**Done when.** Restarting on the same PC keeps every print setup, and a colleague signing in on that PC
gets their own.

**Effort M · Risk Medium · Needs nothing, benefits P-05.**

---

## P-05 — A Label Printing settings page

**What it is.** Settings ▸ Label Printing: every label with its printer, tray and copies, plus **Test
print** and **Reset to default**.

**Today.** There is no screen for `LabelPrinting.*`. The values are only captured as a side effect of
printing, so nobody can see them, correct them, or check whether the receiving tag and the mini tag point
at the same printer. The existing `View_Settings_LabelViewExecutable` page covers the LABELVIEW executable
path and the footer buttons only.

**What to build.**

- A page listing one row per label from the registry (P-07): name, printer, tray, copies, whether it
  prints natively or through LABELVIEW, and a "Setup…" action that opens the printer's dialog seeded with
  that row's setup.
- **Test print** renders one sample tag through the real pipeline (no paper needed if the operator cancels
  the dialog; the preview is enough).
- **Reset to default** clears the row, so the label falls back to the printer's own defaults.

**Work.**

- `Module_Settings.*`: `View_Settings_LabelPrinting.xaml` + `ViewModel_Settings_LabelPrinting`, following
  the shape of `ViewModel_Settings_LotMarking` (read, save, reset) and `ViewModel_Settings_Labels...` for
  the per-user pattern.
- `View_Settings_CoreNavigationHub.xaml(.cs)`: a button and an `OnNavigateLabelPrinting` handler beside
  `OnNavigateLabelView`.
- `View_Settings_CoreWindow.cs`: the header-title mapping for the new page type (the switch around the
  `View_Settings_LabelViewExecutable` case).
- `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`: register the page and view model the
  way the other settings pages are registered.
- Tests: the page reads a stored setup, saves a changed one, and resets it.

**Rules.** Settings pages are MVVM with `x:Bind`; theme, spacing and type-ramp tokens only; no direct
service-to-DAO access from the view model.

**Done when.** An operator can see and change a label's printer without printing something.

**Effort M · Risk Low · Needs P-04 for the overlay row, P-07 for the list.**

---

## P-06 — Every label prints from the app

**What it is.** The mini receiving label, Dunnage, mini Dunnage, the master receiving label and Volvo
each get their own layout sub-module, so LABELVIEW becomes a fallback rather than a requirement.

**Today.** Only the main receiving label is native (`Module_LabelPrinting/Labels/Receiving`). The other
five label files are already decoded under `docs/labelview/decryption_notes/`, but every one of them is
still handed to LABELVIEW by its module. As long as that is true, "print a label" cannot mean one thing.

**What to build.**

- One folder per label under `Labels/`, each with a `Label_<Name>Template` that returns a
  `Model_LabelLayout` and declares its own `LabelKey`, exactly as `Label_ReceivingTemplate` does.
- `IService_LabelPrinting` gets a method per label family (`PreviewMiniReceivingLabelsAsync`,
  `PreviewDunnageLabelsAsync`, `PreviewVolvoLabelsAsync`, …), each with its own data model. Keep the
  per-label data mapping in the owning module, as `Helper_ReceivingLabelContent` does now.
- Each module's print button switches to the native path; its LabelVIEW route stays as the fallback on
  the menu (P-02).

**Work, in the order that pays off soonest.**

1. `Expo - Mini RECV Label - App ver. 1.0` — the mini label sits on the same screen as the receiving tag,
   so it removes the second dependency on one page.
2. `Expo - Receiving Master Label App ver. 1.0` — used by the shared master label dialog.
3. `Expo - Dunnage Label App ver 1.0` and `Expo - Mini Dunnage Label App ver 1.0` — the busiest remaining
   module.
4. `Expo - Volvo Label App ver 1.1` — last because its data comes from a different source.

**Rules.** No label template reads a `.lbl` at run time; the geometry is code, taken from the decoded
notes. Each new label needs its own print setup key so P-05 can show it. The label module must not take a
dependency on the module that owns the data.

**Done when.** With LABELVIEW uninstalled, every workflow can still print its label, and the settings page
lists which labels are native.

**Effort L · Risk Medium · Needs P-07 to stay organised.**

---

## P-07 — One registry of labels

**What it is.** A single list describing every label: key, display name, sheet size, which module supplies
the data, whether it prints natively, and whether it still needs LABELVIEW.

**Today.** The same knowledge is written down five times: `Label_ReceivingTemplate.LabelName` and
`LabelKey`, the print-setup key strings, the hard-coded button sets in each module's XAML, the settings
navigation, and the label-path resolvers. Adding the seventh label means touching all of them.

**What to build.**

- `Module_LabelPrinting/Models/Model_LabelDefinition.cs` and a static `Label_Catalogue` listing the six
  labels. Each entry: `Key`, `DisplayName`, `SheetWidthMillimeters`, `SheetHeightMillimeters`,
  `OwnerModule`, `IsNative`, `PrintSetupKey`.
- The registry feeds: the print menu (P-02), the settings page (P-05), the tests that assert every label
  has a template, and a diagnostic line in the log at start-up.

**Work.**

- New catalogue type; `Label_ReceivingTemplate` reads its key from it rather than declaring its own.
- `IService_LabelPrintSettings.KeyFor` already produces `<LabelKey>.PrintSetup`; keep that as the source
  of the key so the catalogue and the store cannot drift.
- Tests: every catalogue entry marked native has a template; every key is unique; every key round-trips
  through the setup store.

**Done when.** A new label is one catalogue row plus one template folder, and nothing else needs editing.

**Effort M · Risk Low · Needs nothing; unblocks P-05 and P-06.**

---

## P-08 — The card sheet moves into the print module

**What it is.** When the overlay retires, its cut-out card sheet and its print settings become a
first-class output of the print module.

**Today.** `Helper_LabelOverlayPrinter` holds both halves of the overlay: the tag marking (now printed as
part of the label, see `Model_LabelLotMarkElement`) and the eight-up card sheet with its own page-area
resolution, cut lines and printer settings. The marking half is dead weight once operators stop
re-running tags; the card half is a real print output that will otherwise be orphaned inside a receiving
helper when the overlay screen is deleted.

**What to build.**

- `Module_LabelPrinting/Labels/LotMarkCards/` with a card-sheet layout builder that takes the card data
  (`Model_LabelOverlayCard` equivalent) and produces a `Model_LabelLayout` per sheet, so the card sheet
  is drawn by the same renderer as every label.
- Its print setup is a normal `Model_PrintSetup` row under its own key (P-04), with the card margin as one
  extra field.
- `Service_ReceivingLabelOverlay` keeps only what the receiving workflow still needs, and the shell action
  bar's Overlay entry either points at the print module's card sheet or disappears.

**Work.**

- Move `ResolveCardSheetArea`, `BuildCardRects`, `DrawCutLines` and the card drawing into the label
  module, adapted to millimetres and the shared renderer.
- Keep `Module_Receiving`'s card data model where it is (it is receiving's data); the print module only
  draws it.
- Tests: carry the existing card-sheet tests across, plus a rendered sheet check.

**Rules.** The printable-area maths must move with it — the card sheet is the one output whose borders
were lost to the unprintable edge before.

**Done when.** Deleting the overlay screen does not delete the card sheet, and both are printed from the
same module.

**Effort M · Risk Medium · Needs P-07, ideally after P-06 item 1.**

---

## P-09 — A window into the print queue

**What it is.** A small panel that says how many labels are waiting and prints them all.

**Today.** The queue is visible in three places that do not talk to each other: Edit Mode lists
"Current Labels", the Reprint page lists history with an already-queued flag, and the finish page knows
only the labels its own save created. `sp_Receiving_LabelData_GetAll` already returns the whole queue
through `IService_MySQL_Receiving.GetCurrentLabelDataAsync`, so the data is one call away and unused for
this purpose.

**What to build.**

- A shared control (`View_Shared_PrintQueueBadge` or a panel on the finish and reprint pages) showing
  "N labels waiting", the oldest one's age, and **Print all** / **Open the queue** actions.
- Printing from it prints the queue through the same `IService_LabelPrinting` call, using each row's saved
  marking and part type, so a queue print produces the same tags a workflow print does.
- Edit Mode's list becomes a view of the same service rather than its own read.

**Work.**

- `Module_LabelPrinting` or `Module_Shared`: the control plus a small view model that reads
  `GetCurrentLabelDataAsync` and exposes the count.
- Host it on the receiving finish page and the reprint landing page.
- Tests: the count matches the queue; printing the queue maps every row (including markings and scrap).

**Rules.** The queue is never marked "printed" — the existing rule stands; this panel shows what is
waiting, it does not decide what was printed.

**Done when.** The question "what is still waiting to print" is answered on screen without opening Edit
Mode.

**Effort M · Risk Medium · Needs P-01 for the print path.**

---

## P-10 — Quiet, consistent feedback

**What it is.** One way of saying what happened: an inline line with the printer name, the label count and
a **Print again** action, instead of a mix of status bar and modal dialogs.

**Today.** The finish page reports through `ShowStatus` on the shared base. The reprint page opens a
`ContentDialog` after every batch (`View_Reprint_ModulePage.OnReprintCompleted`) offering retry, start
over or close — three choices to dismiss a successful run. A print failure is reported as a warning
status, while a printer that disappeared mid-job also throws a message box from
`Helper_PrintPreview`. Three voices for one event.

**What to build.**

- One inline result strip used by every print surface: severity, "Printed 3 labels to 'Receiving Printer
  Expo'", **Print again** (P-03), **Details**.
- The print preview stops showing its own message box; it returns the failure in
  `Model_LabelPrintResult.Message` like every other failure.
- The reprint completion dialog stays for *queueing* (it still offers retry of failed rows) but no longer
  appears for a plain successful print.

**Work.**

- `Module_LabelPrinting/Services/Service_LabelPrinting.cs`: let `Helper_PrintPreview` report a failure
  rather than a dialog; the shared helper already returns `Model_PrintPreviewOutcome.Error`.
- Both view models: route results through the strip.
- Tests: a cancelled preview reports informational, a printer failure reports warning with the printer
  name, a success reports the count.

**Done when.** Every print outcome reads the same way and can be dismissed with one action.

**Effort S · Risk Low · Needs P-01, P-03.**

---

## P-11 — A preview that looks like the app

**What it is.** The print preview becomes a themed window in the application instead of a grey Windows
form.

**Today.** `Module_Shared/Helpers/Helper_PrintPreview.cs` hosts a WinForms `PrintPreviewControl` inside a
WinForms `Form`. That was the pragmatic choice — it renders the real `PrintDocument` pages for free — but
it brings its own fonts, its own tab order, its own DPI behaviour and a different-looking print button.
The overlay does the same thing, so the application has two grey windows and no way to theme either.

**What to build.**

- A `ContentDialog` (or a modal window like `View_Receiving_LabelOverlayWindow`) that renders the pages
  with `Service_LabelPrinting.RenderReceivingLabel` — the same renderer the printer uses — into an
  `Image` with page navigation, plus **Printer…**, **Copies** and **Print**.
- Keep the WinForms path as a fallback behind the same contract (`IService_LabelPrinting`), so nothing
  breaks if the in-app preview is unavailable.

**Work.**

- `Module_Shared/Views/View_Shared_PrintPreviewDialog.xaml(.cs)` (or the label module if the overlay is
  retired first), plus a view model that pages through `IReadOnlyList<Bitmap>`.
- `Service_LabelPrinting`: expose the rendered pages so the dialog draws real output.
- Dispose the bitmaps when the dialog closes; do not hold pages after close.

**Rules.** `x:Bind` only; theme-ramp colours; a modal window needs `XamlRoot` or a parent window handle
(the two existing patterns are `ContentDialog` with `XamlRoot` and `ShowModalAsync`).

**Done when.** The preview, the printer dialog it opens and the page behind it look like one program.

**Effort M · Risk Low · Needs nothing.**

---

## P-12 — Printing in the right places

**What it is.** Ctrl+P on the page that owns the labels, a help entry for printing, and the shortcut listed
where operators look for shortcuts.

**Today.** Printing is reachable only from three buttons. The application already has a help service
(`IService_Help.ShowHelpAsync(helpKey, xamlRoot)`), per-module keyboard-shortcut settings pages
(`View_Settings_Receiving_KeyboardShortcuts`, `View_Settings_Dunnage_KeyboardShortcuts`) and key handling
on the workflow page (`WorkflowPage_KeyDown`), so all three parts exist and none of them mention printing.

**What to build.**

- Ctrl+P on the finish page and on the Reprint page runs the primary print action (P-01). Follow the
  existing handler's pattern: ignore auto-repeat via `e.KeyStatus.WasKeyDown`, mark `e.Handled`.
- A help topic for printing: what the two actions do, which printer a label uses, and how to change it —
  registered with the help service and opened from the print control's menu.
- The shortcut row added to the module's keyboard-shortcut settings page, so the list stays complete.

**Work.**

- `View_Receiving_Workflow.xaml.cs`, `View_Reprint_ModulePage.xaml.cs`: the key handler branch.
- Help content: the key and its text wherever the other help keys are declared.
- Settings pages: one row each for the new shortcut.

**Rules.** A view-model method is never `async void`; the key handler is a view event handler and may be
`async void`, as the existing ones are.

**Done when.** An operator who lives on the keyboard can print without touching the mouse, and the help
topic explains the difference between the two print actions.

**Effort S · Risk Low · Needs P-02.**

---

## Order and dependencies

```text
P-01 ─┬─> P-02 ──> P-12
      ├─> P-03 ─┐
      └─> P-10 <┘
P-07 ─┬─> P-05 <── P-04
      └─> P-06
P-07 ──> P-08
P-01 ──> P-09
P-11 stands alone
```

Nothing here needs a database change except P-09, which only reads the queue through existing stored
procedures, and P-04, whose migration writes to settings rows the settings core already owns.
