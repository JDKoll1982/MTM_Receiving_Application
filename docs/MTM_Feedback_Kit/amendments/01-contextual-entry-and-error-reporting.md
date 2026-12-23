# Amendment 01 — Start feedback from the title bar, shortcut, and error messages

Last Updated: 2026-12-22
Status: Approved for planning. Applies to all three client applications.

## Decision and outcome

An employee must be able to start feedback without hunting through navigation and without
retyping where they were.

1. Add a **Feedback** button to the application's existing window title bar.
2. Add an optional, conflict-free keyboard shortcut for the same action.
3. Add a **Report this problem** action to eligible error dialogs. It closes the dialog, opens the
   feedback form beside the user's current screen, and fills in the known context.
4. Never lose the originating screen or its unsaved work.

The title bar button, shortcut, and error action all open the same feedback pane defined in
amendment 02. This amendment defines the entry points and the context handoff.

## Entry point contract

### Window title bar button

- Use the application's existing title bar command area (`AppTitleBar` in MTM Receiving). Do not
  draw a second set of window caption buttons and do not create a second title bar or window.
- Place the Feedback button in the host's interactive title-bar region, before the system caption
  controls and clear of existing commands and the title/search area. Use the host's native icon
  style (for example a `FontIcon` or `PathIcon` using the app's existing icon resources) and the
  native theme resources. Respect the title bar's effective-pixel height and scaling.
- Show an icon plus the label **Feedback** when there is room. In a compact title bar show the
  icon only with a tooltip and an accessible name of **Send feedback**. When the shortcut is
  assigned, include it in the tooltip, for example **Send feedback (Ctrl+Shift+F)**.
- The button is always reachable by keyboard, shows the standard focus visual, and does not
  replace, hide, or overlap any existing title bar command.
- Activation opens the feedback pane (amendment 02) on the current screen. If the pane is already
  open, focus it and preserve every field; never open a second pane or reset the form.
- Do not open the pane behind an open modal dialog. When a ContentDialog is open, the dialog owns
  its own actions; the error dialog provides the report action described below.
- On shared or multi-window hosts, each window's command targets the signed-in user's session.
  No cross-window or cross-user state is shared.

### Keyboard shortcut

- The shortcut is optional and configurable. A suggested default is `Ctrl+Shift+F`, but only if
  the repository audit confirms the combination is unused by every page, text box, menu, and
  dialog accelerator in that application.
- Before assigning it, document the existing accelerators checked. If the default conflicts,
  choose another unused combination or leave the shortcut unassigned. Never steal a combination
  that a page already uses, and never use an unmodified single key.
- Provide a short tooltip on the title bar button and, where the app has a keyboard-help surface,
  list the shortcut there. Allow the feature flag or user setting to disable the entry point and
  shortcut together without disabling error handling or logging.
- Activating the shortcut while the pane is open focuses the pane; while a modal dialog is open it
  does nothing. While a text control has focus inside a page, the shortcut still opens the pane
  only if the combination is free in that context; the host's existing `KeyboardAccelerator`
  scope rules decide this, and the audit must confirm no typing disruption.

### Error dialog "Report this problem" action

- Show **Report this problem** only on eligible failures, following
  `references/diagnostics-refactor.md`: unexpected or terminal failures that the user can
  reasonably report. Keep expected validation inline. Do not show it for feedback, outbox,
  diagnostic-capture, or logging failures, and never report a feedback failure through itself.
- Keep the failure dialog's safe message, saved-state statement, error reference, and, only for
  safe operations, **Retry**. Add **Report this problem** as a secondary action. Do not make it
  the default/focused destructive action; follow the host dialog's safe default and focus order.
- On activation:
  1. Close the error dialog first, so the user can see their original screen and the feedback
     pane is never stacked behind a modal.
  2. Capture the origin snapshot (verified application code, `PageKey`/route, build tag, approved
     action label, and the incident reference) before any navigation.
  3. Open the feedback pane with **Report a problem** selected and the context below filled in.
  4. Move focus into the pane (heading or title field). When the pane closes, return focus to the
     originating page or its primary safe control; the error dialog is not reopened.
- Retyping is eliminated by pre-filling only safe, verified context:
  - **Application, Page, Version:** shown in the form's Application details rail from the captured
    host context. These are facts, not editable user fields.
  - **What happened (Detail):** a short, neutral, editable sentence built from an allowlisted
    page or action label, for example: "While using the Request queue, I selected Refresh and the
    application could not retrieve the latest results." Never copy an exception message, stack
    trace, SQL text, URL, path, raw control value, or customer data into this field.
  - **Linked error reference:** a separate, removable chip such as **Error reference ERR-0084
    (linked)** in the details rail and the review summary. The incident ID stays separate from the
    submission GUID. The employee can remove the link before sending; removing it excludes the
    incident ID and any diagnostic context that depends on it. Removing the chip does not remove
    the pre-filled narrative unless the employee edits or clears it.
  - Diagnostics and screenshots remain off by default per amendment 04. Reporting from an error
    does not pre-tick diagnostic details or capture a screenshot automatically.
- If the feedback pane cannot open because the feature is disabled, the dialog simply does not
  show the action. If the feedback pane is open with an existing draft, follow the draft-conflict
  rule in amendment 02; never silently overwrite the draft.
- Offline is a normal path: opening the pane and staging a protected local report still works.
  Show the existing local-saved/queued state until a positive receipt arrives.

## Origin capture rules

- Capture origin when the user opens the pane or activates the error action, not when they press
  Submit. The captured app, page, version, action, and incident reference do not drift if the
  user changes something else behind the pane.
- Route identifiers and application codes are stable host values, never user-editable text.
- Application codes and build tags come from build/app configuration, not from a sentence or
  clipboard value.
- A failed origin read uses an explicit unknown value; it must not block opening the pane.

## Accessibility and feedback

- Give the title bar button an accessible name, tooltip, and visible focus state. Expose the
  shortcut through the tooltip or the existing keyboard-help surface.
- Give the error-dialog action an accessible name and description that says what will happen:
  **Report this problem. Opens a feedback form with your current screen details filled in.**
- Announce pane opening with the existing dialog/live-region conventions and place focus at the
  pane heading or title field. Restore focus to the originating control on close.
- Do not move focus automatically when asynchronous content (for example known issues from
  amendment 03) arrives later.

## Changes required in kit artifacts

| Artifact | Required change |
|---|---|
| `mockups/BUILD-GUIDE.md` | Add the title bar entry contract, shortcut audit rule, and error-dialog handoff contract. Update the shell, Error dialog, and Report a problem screen sections. State that the preview's title bar, avatar, and window buttons remain preview-only. |
| `mockups/index.html` | Make the preview title bar button open the report pane with context. Make the error dialog's **Report this error** close the dialog, pre-fill the safe narrative, and show the linked error reference as a removable chip. Keep sample actions non-sending. |
| `templates/Navigation.xaml.txt` | Keep the NavigationView destinations, but note that the New feedback items open the pane rather than navigating. Do not make the entry points depend on navigating to a separate page. |
| `templates/WinUI.xaml.txt` | Add the origin/application context rail, the linked-error chip with remove action, and the host-supplied captured-origin bindings. |
| New shell/error fragments | Add small template fragments under `templates/` for the title-bar entry button plus `KeyboardAccelerator`, and for the error-dialog secondary action. Keep them as `.txt` fragments that do not compile accidentally. |
| `references/diagnostics-refactor.md` | Update step 4 and the concrete examples: the dialog closes before the pane opens; the report carries the incident ID separately and removably; no raw error text is pre-filled. |
| `references/integration.md` | Record the entry-point configuration, stable `PageKey`/action contract, shortcut audit requirement, and no second caption buttons. |
| `CHECKLIST.md` | Expand 3.4 and 5.1 to require the title bar button, shortcut audit, and error handoff; add these to the verification and accessibility checks in 8.1. |
| `SKILL.md` | Add the entry-point work to the work sequence so it is not skipped as a shell-only detail. |
| `tests/preview.cjs` and `tests/browser.py` | Cover opening from the title bar button, shortcut/duplicate-open focus behavior, error handoff pre-fill, removable error link, and that error/validation ineligible paths hide the action. |

## Acceptance criteria

- The existing window title bar has one reachable Feedback command; no duplicate caption
  buttons or second title bar exist; the app still passes its title-bar/header and accessibility
  checks.
- A shortcut audit is recorded. Any assigned shortcut is unused by the host, disclosed in the
  tooltip/help, and can be disabled without affecting error handling.
- Activating any entry point on an open, clean form does not create a second form or lose input.
- Eligible error dialogs show **Report this problem**; clicking it closes the dialog, preserves
  the originating page and unsaved work, opens the feedback pane, and pre-fills only the safe
  narrative and verified origin. Ineligible and feedback failures do not show it.
- The error reference is displayed separately from the submission state, is removable, and never
  appears in `Detail` as raw exception text.
- Offline reporting creates a protected local pending item and never claims a ticket receipt.
- Keyboard-only and screen-reader paths work: button name, shortcut disclosure, dialog action,
  pane focus entry, and focus restoration on close.
- Preview markup and tests are updated and pass alongside the existing kit checks.
