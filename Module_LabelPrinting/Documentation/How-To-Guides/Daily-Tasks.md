# Daily Tasks

Last Updated: 2026-12-15

## Print the receiving labels without LABELVIEW

1. Finish a receiving walk and save. The finish page shows the label buttons once the labels are queued.
2. Hold **Shift** and click **Print Label**. A plain click still opens the label in LABELVIEW.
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

## Adding the next label

1. Create `Labels\<Name>` with a template that returns a `Model_LabelLayout` and its own `LabelKey`.
2. Decode the label file with `tools/labelview-parser --validate` and follow
   `docs\labelview\Label-Reverse-Engineering-Process.md`; never leave the notes saying "Not run".
3. Take the frames, cap heights, colours and text rules from that label's decryption notes under
   `docs\labelview\decryption_notes\<LabelName>`, and implement every `if`, `find` and `value` branch
   from the decoded expression.
4. Add one preview method to `IService_LabelPrinting` that maps the caller's data to the template and
   shows it, using the label's own key so its print setup stays separate.
5. Add unit tests for the printed lines, the branches and the page, render a preview to compare against
   the label's own preview image, and record any difference from the decode with its preview evidence
   as an assumption in `LabelCatalog`.
