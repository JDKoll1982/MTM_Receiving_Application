# Print Unification — Suggestions At A Glance

Last Updated: 2026-12-08

A plain-English list of the changes that would fold the label printing work into the rest of the
application: fewer clicks, one place for settings, one look and feel. Each row has an ID; the detail
behind each one is in `PRINT-UNIFICATION-IMPLEMENTATION.md`.

**Effort:** S = a day or less, M = one to two days, L = three days or more.
**Risk:** Low = a screen changes, Medium = behaviour or stored settings change, High = touches a
database object or an existing workflow's rules.

Q

| ID | What it is | In plain English | Why it matters | Effort | Risk |
| --- | --- | --- | --- | --- | --- |
| P-01 | Quick Print button | One click prints the labels with the printer you used last; the preview is a second, optional button | Today printing means remembering to hold Shift, then three choices in a preview window | S | Low |
| P-02 | One button instead of two and a secret | A single Print control offers Label, Mini label and Reprint; the "hold Shift" trick disappears | Nobody discovers a hidden Shift-click, and the mini label is a second button beside it today | S | Low |
| P-03 | Print the same thing again | After a job, a "Print these again" action repeats the last labels with the same printer | A second copy or a short run currently starts from the beginning | S | Low |
| P-04 | One print settings store | Every label keeps its printer, tray and copies in one per-person place, including the overlay | Print settings are split between a per-person store and a per-PC file today | M | Medium |
| P-05 | Label Printing settings page | A settings page lists every label, its printer, tray and copies, with Test print and Reset | There is no screen for the new print settings at all; they are only captured inside the print dialog | M | Low |
| P-06 | Every label prints from the app | The mini label, Dunnage, Volvo and the master label get their own layouts so LabelView is only a fallback | Each label still depends on LABELVIEW being installed and licensed | L | Medium |
| P-07 | One registry of labels | One list of labels (name, sheet size, printer, owner) drives the print menu, the settings page and the tests | Printing a new label means adding code in several places today | M | Low |
| P-08 | Card sheet moves in | The cut-out card sheet and its print settings become part of the print module when the overlay retires | Card printing and label printing will otherwise be two half-features in two modules | M | Medium |
| P-09 | A window into the print queue | A small panel shows how many labels are waiting and prints them all | Operators hunt between the finish page, Edit Mode and Reprint to see what is queued | M | Medium |
| P-10 | Quiet, consistent feedback | The job result shows inline with the printer name and a Reprint action instead of a modal box | The reprint page throws a dialog after every batch; the finish page uses the status bar | S | Low |
| P-11 | A preview that looks like the app | The print preview becomes a themed window inside the application instead of a grey Windows form | The current preview is a different program's look, fonts and keyboard behaviour | M | Low |
| P-12 | Printing in the right places | Ctrl+P on the page that owns the labels, a help entry for printing, and the shortcuts listed in settings | Printing is only reachable from three buttons; nothing documents it | S | Low |

## Suggested order

1. **P-01, P-02, P-03** first: they are small, they remove the hidden Shift-click, and they make the rest
   of the work visible to operators.
2. **P-04, P-05** next: one settings store and one screen for it, before more labels are added.
3. **P-07, P-12** alongside those: the registry keeps the settings page and the menus honest.
4. **P-10, P-11**: feedback and looks, once the behaviour is settled.
5. **P-09, P-08, P-06** last: the queue panel, the card sheet move and the remaining label layouts are
   the largest pieces and depend on the structure above.
