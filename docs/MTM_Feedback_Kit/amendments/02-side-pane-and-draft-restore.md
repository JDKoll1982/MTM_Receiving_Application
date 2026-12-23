# Amendment 02 — Open feedback beside the current screen and restore drafts

Last Updated: 2026-12-22
Status: Approved for planning. Applies to all three client applications.

## Decision and outcome

Feedback must never look like leaving the work. Report a problem and Suggest an improvement open
in a non-modal side pane docked beside the current page, while the originating page stays loaded
and interactive. Typed feedback is protected and restored automatically for the signed-in user so
an accidental close, navigation, crash, or restart does not lose work.

Activity pages (**My submissions**, **Community**, and **Administration**) remain normal
navigation destinations. The pane is for composing new feedback; a user can still open those
pages from the existing navigation group.

## Pane behavior

- Host the pane inside the existing shell/content region, below the title bar. Do not create a
  second window, title bar, or NavigationView. Reuse the host's `Frame`/pane infrastructure where
  available; a right-docked `SplitView` or equivalent overlay pane is an acceptable
  implementation.
- Wide layout: anchor the pane to the right, approximately 420 effective pixels wide (bounded so
  it never crowds out the current page on a narrow window). Keep the underlying page visible and
  its active work preserved. The pane scrolls independently with one `ScrollViewer` for the form.
- Narrow layout below the host's supported threshold: the pane becomes a full-width sheet or
  equivalent overlay with a clear **Back to work** close action. Never navigate the host `Frame`
  away from the current page, never destroy the current page instance, and never use
  `NavigationCacheMode` as the only protection for unsaved work.
- The pane header contains the current context (**Report a problem** or **Suggest an improvement**),
  a close/back-to-work button, and the captured origin summary. The close button and `Escape`
  close the pane after saving the draft; they do not discard it. Do not ask for confirmation
  when autosave succeeded.
- The pane does not take exclusive focus and does not block background operations. The user can
  still see their work; closing the pane restores focus to the opener (title bar button, the
  original page control, or the safe control after an error dialog).
- Only one pane instance exists per window. A second entry-point activation focuses the existing
  pane and keeps its fields and cursor.
- While the pane is open, the navigation group remains usable. Navigating to My submissions,
  Community, or Administration follows the host behavior; the pane draft is autosaved first. If
  the host navigates the Frame, it must preserve the page state through its existing page cache
  or keep the page alive, because the user must be able to return with work intact.

## Draft lifecycle

A draft is the employee's in-progress form content. A queued submission is a reviewed immutable
outbox item (existing kit rule). Keep the two states visibly distinct.

### Saving

- Autosave typed fields after an 800 ms idle debounce from the last edit, on field blur, when the
  pane closes, when Review is cancelled, and on app suspend/close. Use an atomic protected-store
  write on a background thread. Never block the UI thread on storage.
- Keep the existing **Save draft** action as an explicit save with a clear timestamp:
  **Draft saved on this computer at 2:14 PM.** A successful autosave may update the same status
  text without announcing every keystroke to a screen reader; use a polite live region on explicit
  save and restore only.
- Scope drafts by verified user identity, application code, and feedback kind. Never restore a
  draft across users, applications, or accounts. On a shared PC, logout and account switch clear
  all in-memory pane content, screenshot data, and captured context immediately.
- Protect the draft with the same OS-protected per-user store and ownership checks as the outbox.
  No plaintext fallback. Define and document draft expiry (suggested default: 30 days) and delete
  expired drafts during startup cleanup; follow the repository retention policy where stricter.
- The draft payload contains the editable text fields and non-sensitive choices. It must not
  persist checked diagnostic consent or a screenshot attachment. On restore, diagnostic details
  and screenshot attachment are always cleared/unchecked and require a fresh explicit opt-in
  under amendment 04. If the draft previously had a screenshot, show a short note: **Screenshot
  and diagnostic details were cleared when the draft was restored. Add them again if needed.**
- Save draft and queued submission are distinct. When review stages an immutable outbox item,
  clear the draft only after the outbox staging write succeeds and the item is visibly pending.
  If staging fails, keep the form text visible and do not claim it was saved.

### Restoring

- When the pane opens for a given app and kind, check for that user's saved draft. If present and
  non-empty, restore it automatically and show a non-blocking `InfoBar`:
  **Draft restored from today at 2:14 PM** with actions **Start new** and **Discard draft**.
  **Start new** and **Discard draft** both confirm before replacing or deleting stored text.
- Restore the fields, cursor position if practical, and optional selections, but re-apply the
  consent defaults from amendment 04. Do not restore an attached screenshot or a checked
  **Include diagnostics** box.
- Do not display a draft from another user; after account switch the new employee sees an empty
  form unless they have their own draft.
- If a restored draft is already a staged queued submission, show its pending state instead of a
  duplicate editable draft. Never present the same request as both a draft and a queued item.

### Conflict with an error handoff

If an error dialog's **Report this problem** action opens the pane while a non-empty draft already
exists for that user, app, and kind:

1. Keep the saved draft intact; never overwrite it silently.
2. Open the pane with a clear choice bar. The user can **Continue saved draft** or **Start a new
   report for this error**. **Start a new report** keeps the previous draft in the user's
   protected drafts until the user explicitly discards it, or stores it as the user's saved draft
   and leaves the new error report active; either implementation must make recovery obvious and
   lossless. Do not delete the old draft without confirmation.
3. Until the user chooses, no new text replaces the old draft.

## Failure, offline, and close behavior

- If protected storage or disk protection fails, keep every field visible and show a warning
  `InfoBar`: **Couldn't save this draft on this computer. Your text is still here.** Do not show a
  saved timestamp. Retry autosave later; never silently discard on close. Intercept close with a
  short choice: **Keep editing** or **Close without saving**.
- Offline is normal. The form still opens and autosaves locally; send attempts create or reuse the
  existing protected outbox and show **Saved on this computer. We'll retry when connected.** only
  after staging succeeds.
- If a send is in flight, do not allow the pane to close in a way that loses an unstaged
  submission. Once the immutable item is staged, background sending continues and the pane can
  close. Never create a duplicate outbox item for a retry, reopen, or repeated close/open.
- Diagnostic consent and screenshot handling follow amendment 04 in full.

## Accessibility and layout checks

- Give the pane a heading and a landmark/accessible name (**Feedback form**). Announce the pane
  title and restore status politely.
- `Escape` closes the pane only when it is safe per the save-failure rule; do not close while a
  modal review dialog has focus. Return focus to the opener on close.
- Verify the pane at 100/125/150/200% scaling, light/dark/high contrast, keyboard-only navigation,
  and the smallest supported window. All form fields, the close action, and Review submission
  remain reachable without horizontal scrolling.
- Use the host's type ramp, spacing ladder, theme resources, and dialog service in the native
  implementation. Do not copy preview literals.

## Changes required in kit artifacts

| Artifact | Required change |
|---|---|
| `mockups/BUILD-GUIDE.md` | Add the side-pane host contract, responsive behavior, draft lifecycle, restore note, account-switch rule, and lossless error-handoff conflict. Clarify that New feedback items open the pane while Activity/Management remain navigation pages. |
| `mockups/index.html` | Change the preview so the report/suggest form opens as a beside-content pane and the underlying sample page stays visible; simulate autosave/restore and the draft/error choice using preview-only notes. Update screen 3 compact/detail navigation notes to match. |
| `templates/WinUI.xaml.txt` | Add the pane host shell fragment or a new pane template: right-docked layout, responsive states, close action, draft restore `InfoBar`, and focus/landmark metadata. |
| `templates/Feedback.cs.txt` | Add draft autosave/restore service calls, debounce/cancellation, protected-store failure state, clear-after-staging rule, and account-switch reset. Keep viewmodel-to-service boundaries; never call a DAO or storage helper from the viewmodel. |
| `templates/Navigation.xaml.txt` | State that New feedback destinations open the pane and do not change the underlying page; keep existing destinations accessible. |
| `CHECKLIST.md` | Expand 4.1/4.2 with autosave, restore, expiry, consent reset, account switch, and storage-failure tests; expand 5.1/5.2 with pane preservation and restore; add pane checks to 8.1. |
| `SKILL.md` | Include the pane and draft work in the work sequence. |
| `tests/preview.cjs` and `tests/browser.py` | Cover open/close pane without losing the sample page, draft restore choice, clear-consent restore, duplicate-open focus, and narrow-layout reachability. |

## Acceptance criteria

- Opening Feedback from the title bar, shortcut, or error dialog shows the form beside the
  current screen. The originating page instance and its unsaved values are unchanged after
  opening, submitting, or closing the pane; an integration test covers a Receiving-style unsaved
  work screen.
- Closing the pane, navigating within the shell, restarting the app, and re-opening the same
  pane restores the user's typed fields automatically with the restore note. No other user and
  no other application sees the draft.
- Restored drafts never restore checked diagnostics or an attached screenshot; the fresh opt-in
  rule from amendment 04 is enforced.
- Storage/protection failure keeps input visible, reports the failure honestly, and blocks a
  silent close that would lose text.
- Draft and queued states are visibly distinct; staging clears the draft only after success;
  offline staging never claims a server ticket; retries never duplicate the outbox item.
- An error handoff never overwrites a saved draft silently; both recovery paths preserve the
  previous draft until explicit discard.
- One pane per window; focus restoration, keyboard close, screen-reader labels, scaling, and the
  host's spacing/typography/theme rules pass native checks.
