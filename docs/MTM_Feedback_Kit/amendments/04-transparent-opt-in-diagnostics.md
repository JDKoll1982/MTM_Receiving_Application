# Amendment 04 — Transparent, opt-in diagnostics and screenshot masking

Last Updated: 2026-12-22
Status: Approved for planning. Applies to all three client applications.

## Decision and outcome

Diagnostic details and screenshots are optional evidence, not hidden defaults. Every report must
show the exact optional information that will be sent, let the employee remove individual groups,
and let them mask or remove a screenshot before it leaves the app.

Rules that override any older mockup or template behavior:

1. Diagnostic details are **unchecked by default** on every new report and every restored draft.
2. A screenshot is never captured automatically and is never attached without explicit
   confirmation in the preview/mask dialog.
3. The employee can expand **What will be sent**, see exact allowlisted values, and untick an
   individual diagnostic group; removing it removes it from the payload and preview live.
4. The screenshot capture and masking happen on request; masks are flattened into the image
   before it is stored or sent, and the unmasked image is discarded.
5. No consent is remembered across reports, drafts, account switches, or retries.

## Consent UI contract

- In the details rail show two separate controls:
  - `CheckBox` **Include diagnostic details** — unchecked.
  - A **Screenshot** area with **Add screenshot preview** (or **Preview screenshot**) — no
    image is captured until this button is activated. The attached state is shown explicitly as
    **Screenshot included** or **No screenshot included**, with a **Remove** action.
- Checking **Include diagnostic details** is an explicit opt-in. Only after it is checked, reveal
  the individual allowlisted groups and the preview toggle. A screenshot never becomes included
  because diagnostics are checked; it has its own explicit confirmation.
- Restored drafts always re-apply unchecked defaults. After a restore that previously held
  diagnostics or a screenshot, show the note from amendment 02 and do not reattach anything.
- Show a concise two-line context summary under the checkbox, for example **Cached data · 12
  minutes old** and **Display scaling · 125%**, and a **Preview what will be sent** expander/link.
  The preview shows exact values, not a vague category list.
- The **Review submission** dialog repeats the complete payload: form fields plus every included
  diagnostic group and a thumbnail/name for the masked screenshot, or explicit **Not included**
  lines. Nothing is added between the review and the send.

## Diagnostic allowlist and removability

Use the existing strict allowlist from `references/diagnostics-refactor.md`. Never collect raw
exceptions, logs, typed control values, keystrokes, secrets, SQL, connection strings, customer
data, or absolute paths.

Make the safe allowlist into independently removable groups, for example:

| Group | Allowed values (examples) |
|---|---|
| Session and display | Build tag, route/page enum, UTC time, display scale percent, theme |
| Dependency and cache state | Source enum (Live/Cache/Mock/Unavailable), cache age, elapsed time, approved dependency state |
| Recent activity | Up to 30 bounded typed events: route enum, action enum, source enum, elapsed ms, cache minutes |
| Error reference | Opaque incident ID and approved error code only when linked from an error dialog or explicitly kept |

- The parent checkbox is off by default. After the employee opts in, each group can be unticked
  independently; an unticked group is excluded from the serialized payload and disappears from the
  preview immediately. Do not silently re-add a group on review or retry.
- If the employee removes the linked error reference chip from amendment 01, exclude the incident
  ID and any error-reference-dependent value unless the employee separately opts into
  diagnostics; make the preview show exactly what remains.
- The preview must show the actual field names/values in plain language (and an expandable list
  for recent activity if long). The serialized payload must match the preview; this is a test
  contract, not just a visual summary.
- Validate the allowlist again at the trusted boundary: reject unknown fields recursively, enum
  outside the vocabulary, oversized values, or more than 30 events. Do not log rejected raw
  payloads with sensitive values.
- Persist only consent flags and the already-approved fields according to the retention policy.
  Record the consent timestamp per artifact (diagnostics group, screenshot) and never extend
  expiry on retry.

## Screenshot preview and masking

- Capture only the app's own window content, only on explicit activation of the screenshot button.
  Never capture the whole desktop, other apps, the feedback pane itself, or automatic periodic
  screenshots. Exclude the capture control and its preview dialog from the image.
- Open a preview dialog hosted by the existing dialog service. Show the captured image, a clear
  explanation (**Only include details you can share with support. Cover anything private.**), and
  these actions:
  - Draw redaction masks over the image (opaque filled rectangles that cover the underlying
    pixels).
  - Undo last mask, clear all masks, and **Remove screenshot**.
  - **Include screenshot** (primary) and **Cancel** (discards the capture and leaves the previous
    attachment state unchanged).
- Masking must be keyboard-accessible as well as pointer-driven: provide an accessible mask list
  or equivalent keyboard commands so a keyboard-only user can add, move/resize, and remove a
  mask, or remove the screenshot entirely. Announce mask count/position changes politely.
- On **Include screenshot**, flatten all masks into the image pixels before encoding. Never rely
  on a separate overlay, metadata layer, or client-side viewer to hide masked areas. The masked
  bytes are the only image retained for preview, outbox, and upload; discard the unmasked capture
  from memory immediately and never write it to disk, logs, crash dumps, or diagnostics.
- Handle display scaling (100/125/150/200%) and window sizes so masks align with what the user
  saw. Test the encoded pixel regions, not just the on-screen overlay.
- After inclusion, the rail shows a small masked thumbnail and **Screenshot included · Remove**.
  Re-opening the preview shows the masked result. Changing masks requires re-confirming
  **Include screenshot**; closing the dialog without confirming keeps the prior attachment.
- Attachment consent and expiry are recorded separately from the ticket. If the ticket succeeds
  but the attachment upload fails or is pending, persist the approved masked bytes in the
  protected local outbox and show **Report received. Details pending.** Retries reuse the same
  masked bytes and original consent timestamp; never recapture, never extend expiry, and never
  create a second ticket.

## Privacy and failure boundaries

- Diagnostics are collected only from the bounded per-session trail and approved metadata; never
  build the payload by serializing an exception, ViewModel, log file, or control tree.
- If diagnostic capture, masking, encoding, or storage fails, keep the form text visible, leave
  the optional artifact not included, and show a clear failure. Do not silently send an unmasked
  image or partial unexpected data.
- Never let a feedback failure (including screenshot failure) create another report or log through
  the failing sink; follow the existing no-recursion rules.
- Test with synthetic secret markers in exceptions, SQL parameters, control values, and images to
  prove they do not reach the preview, payload, outbox, logs intended for export, or upload.

## Changes required in kit artifacts

| Artifact | Required change |
|---|---|
| `mockups/BUILD-GUIDE.md` | Make the two separate opt-ins, per-group removal, exact preview, masking/removal flow, consent reset on restore, and pending-attachment wording explicit in the Report a problem, Review, and Error dialog sections. |
| `references/diagnostics-refactor.md` | Add the consent UI contract, group allowlist, preview-matches-payload test, flatten-before-store/masking rule, unmasked discard, and retry/expiry rules. Update the JSON example to list selectable groups rather than one opaque snapshot. |
| `references/integration.md` | Add screenshot masking/attachment consent records, private attachment handling, and the exact-preview requirement to the privacy section. |
| `mockups/index.html` | Update the diagnostics panel to unchecked-by-default controls, per-group checkboxes and preview, explicit screenshot confirmation/masking demo, and review output that distinguishes included from cleared artifacts. Use only sample data. |
| `templates/WinUI.xaml.txt` | Replace the placeholder diagnostics panel with two separate unchecked `CheckBox` controls, group list, preview expander, screenshot button, and masked-attachment status. Use theme resources and the type ramp. |
| New template fragments | Add a consent/preview fragment and a screenshot-mask dialog fragment. Keep the host's dialog conventions and do not introduce a new imaging dependency without approval. |
| `CHECKLIST.md` | Expand 4.3 with separate opt-in, per-group removal, preview/payload equality, mask flattening, unmasked discard, pending attachment, and expiry; add these to 5.2 and 8.1/8.2. |
| `SKILL.md` | Include the consent and masking implementation in the required sequence. |
| `tests/check.py`, `tests/preview.cjs`, and `tests/browser.py` | Update or add checks that the preview matches the serialized allowed payload, unchecked defaults are restored, masks appear in encoded pixels, and secret markers are absent. Do not break the existing SQL contract test; keep schema additions outside the starter SQL or in a separately approved migration. |

## Acceptance criteria

- A new report and a restored draft both show diagnostics and screenshot consent unchecked. No
  report can include either without an explicit action in that report session.
- The preview lists every optional group and exact value; toggling any group removes it from both
  the preview and the serialized payload; a test compares them field by field.
- Removing the linked error reference removes the incident-dependent values and the preview
  reflects it.
- The screenshot button never captures until clicked; **Include screenshot** is the only way to
  attach; **Cancel/Remove** leaves the prior state unchanged; the attached state is clear to
  screen readers.
- Masks are flattened into the encoded image; the stored/uploaded bytes contain no unmasked
  region, no overlay-only masking, and no unmasked temp file. Keyboard-only masking/removal works.
- Retry/pending-attachment paths reuse the same masked bytes/consent timestamp, never extend
  expiry, never capture again, and never create a duplicate ticket.
- Secret-marker tests prove exceptions, typed values, SQL parameters, paths, and connection
  details never appear in the preview, payload, outbox, or exports. Existing diagnostics tests
  still pass.
