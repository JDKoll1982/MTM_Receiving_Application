# Contract: UI Surface

Identifiers and rules a screen test or an accessibility check codes against.

## Shared status appearance

- `SystemFillColorSuccessBrush` for success.
- The shared critical brush for failure.
- The shared themed warning template for warning.
- No literal color values anywhere in the changed views.
- Every status message states its outcome in words as well as color.

## Column chooser reflow breakpoints

- 1 column below 620 effective pixels.
- 2 columns below 900 effective pixels.
- 3 columns at 900 effective pixels and above.

The dialog has no fixed minimum width or height. The Apply and Cancel footer stays outside the scroller. Size and column count are recomputed when the window resizes.

## Receiver Selection compact row

- Header and row change to the compact layout together.
- First line: receiver number and PO/line, with explicit trimming.
- Second line: the full part number, with a tooltip and an accessible name.
- Estimates move into an expandable row that keyboard can open.
- Rows are not selectable while loading, after a failure, after a choice, or when the row was removed by the latest refresh.

## Saved Non-PO reference delete button

Accessible name: `Remove saved reference {value}`, where `{value}` is that row's reference value.

Deletion asks for inline confirmation with Cancel as the safe choice, disables the button while in flight, ignores a double click, moves focus to the next row after removal, and shows a visible retry when the delete fails.

## Confirmation prompts

New confirmation prompts default to Cancel as the safe choice.

## Guided workflow page inset

Every guided step uses the same host-owned page inset, with no competing per-page padding, so the header and first field stay put between steps.
