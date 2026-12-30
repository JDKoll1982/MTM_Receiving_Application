# Daily Tasks

Last Updated: 2026-12-28

## Print a raffle item

1. In the Non-Inventoried Labels workflow, select the **Raffle** dunnage type and the raffle item.
2. Print the mini dunnage label as usual. Raffle items automatically print the dedicated **Raffle Prize** label (item, quantity, PO number, received-by, date) instead of the normal mini dunnage tag.
3. Raffle and non-raffle loads can be saved in the same run; each load prints its own layout on the same `mini-labels` printer setup.

## Print a message label

1. Open **Print Labels** and find **Message Label** under **Utilities**.
2. Press the **Message Label** card. The modal shows a live preview of the tag on the right.
3. Enter Line 1 (and Line 2 if wanted). A Line 1 containing `CO-` or `WO-` prints a CO Number or Work Order Number caption with the full number on Line 2. Or tick **Send To (Vits Drive)** or **Send To (Expo Drive)** to fill Line 1 with `Send To` and Line 2 with the drive name and lock the bottom label to Attention; enter who it is for in the Attention text box.
4. Choose the bottom label: **Attention** for a free-text note, or **PO Number** for a PO number. PO Number is checked against Infor Visual and the vendor appears on the label when found.
5. Choose **How Many**, and tick **Print box count** with a box name to print `{BoxName}: 1 of N` and so on for each label.
6. Press **Print** to open the print preview, then print from there.

## Print the receiving labels without LABELVIEW

1. Finish a receiving walk and save. The finish page shows the label buttons once the labels are queued.
2. Hold **Shift** and click **Print Label**. A plain click still opens the label in LABELVIEW when the
   relevant LABELVIEW fallback is offered.
3. A preview opens showing the tags as they will print, one tag per page, in the order the loads were
   saved. A tag whose part calls for a lot symbol already carries it, so nothing else has to be printed
   over it.
4. Press **Print…** to choose the printer. The dialog is the printer's own, so the tray, the media, the
   duplex and the quality can be changed there, and the copy count is set in the same place.
5. Press OK. The tags print, and the printer and settings chosen are remembered for this operator and
   this label.
6. The status bar reports either the number of labels printed or the reason the job did not go out.
7. Closing the preview prints nothing and keeps the previous settings.

## Change the printer for one label only

The receiving tag and the mini receiving tag keep separate setups, so one can print to the receiving
printer while the other goes elsewhere.

1. Shift-click **Print Label** on the label you want to change.
2. In the print dialog, choose the printer and its tray, then print.
3. From then on, that label opens on those settings for you. Other operators keep their own.

The settings are stored per user and per label under the `LabelPrinting` settings category, keyed
`<LabelKey>.PrintSetup`. Deleting that row in Settings restores the printer's own defaults.

## Check what a label will look like

Shift-click **Print Label** and look at the preview: it renders the real pages with the same drawing
routine the printer uses, so what is on screen is what goes to the printer. A developer can also call
`IService_LabelPrinting.RenderReceivingLabel` for an image file.

## When printing fails

| Message | What it means |
| --- | --- |
| `No printer is available.` | Windows has no default printer, or the named one is gone. Install or set a default. |
| `A queued label has no part number…` | A saved row is missing its part. Correct the row and print again. |
| `There are no queued labels to print.` | The save did not queue labels, so there is nothing to print. |
| `Printing was cancelled.` | The preview was closed without printing. |
| `The labels could not be printed on '…'` | The printer rejected the job. The message carries the driver's own reason. |

## Open the original LABELVIEW file

A normal click on a label-file action opens the configured `.lbl` in LABELVIEW when a fallback is
available. The application resolves the path using the configured footer button first, then the
user-scoped path setting, then the system-scoped path setting. It checks that the file exists and has a
`.lbl` extension, validates the configured/default `LV.exe`, and opens the file through the Windows
shell.

This open action does not decrypt the label. If LABELVIEW itself reports that the file is password
protected, use the authorized LABELVIEW owner/process to obtain access; the MTM parser is not a
password-recovery or protection-bypass tool.

## Inspect a LABELVIEW label file for native-template work

The repository's `tools/labelview-parser` is a developer-time structural parser. The folder named
`docs/labelview/decryption_notes` contains its generated evidence; **"decryption notes" is a legacy
folder name**. The parser reads supported OLE2/TEKLYNX records but does not decrypt protected `.lbl`
files, execute embedded ODBC queries, or modify the source file.

From the repository root:

```powershell
# Parse every committed label and validate frame geometry/preview ink
dotnet run --project tools/labelview-parser -- "docs/labelview/label_files" --validate

# Run the parser's regression tests
dotnet run --project tools/labelview-parser -- --self-test
```

Inspect each generated `.md`, `.json`, `.preview.png`, `.controls.png`, and `.variants.md`. The original
preview is the artwork evidence; red rectangles in variant images are parser annotations. The JSON
and Markdown may contain ODBC connection strings, SQL, network paths, printer names, and design-time
values, so treat generated outputs as sensitive and redact before external sharing.

## Adding the next native label

1. Create `Labels\<Name>` with a template that returns a `Model_LabelLayout` and its own `LabelKey`.
2. Parse the source `.lbl` with `tools/labelview-parser --validate` and follow
   `docs/labelview/Label-Reverse-Engineering-Process.md`. Never report a successful validation unless
   the per-file command was actually run; keep a dossier marked `Not run` as pending.
3. Take frames and rotations from the decoded geometry. Take cap heights, colours, bold and underline
   from measured preview evidence where the file does not expose style. Record the limitations around
   font style, barcode symbology, and heuristic formula ownership.
4. Implement every meaningful `if`, `find`, `search`, `value`, and other supported formula branch from
   the decoded expressions. Add tests for the boundary values that distinguish the branches.
5. Add the preview method to `IService_LabelPrinting` that maps caller data to the native template and
   uses the label's own key so its print setup stays separate.
6. Add unit tests for the printed lines, branches, and page geometry. Render a preview and compare it
   with the label's original embedded preview. Record any deviation or inferred behavior as an
   assumption in `LabelCatalog` with evidence and an owner sign-off item where needed.
7. Run the parser validation and self-test, the relevant template tests, and the solution build. Keep
   LABELVIEW fallback offered in `LabelCatalog` until the label has been physically accepted and its
   owner signs off on retiring the fallback.
