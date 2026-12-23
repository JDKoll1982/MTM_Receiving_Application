# Amendment 06 — Faster reviewer triage and conflict-safe replies

Last Updated: 2026-12-22
Status: Approved for planning. Applies to the reviewer administrator route.

## Decision and outcome

Reviewers need to move through the inbox quickly without losing work. They must be able to filter
and page efficiently, keep typed replies when selecting another item, and — most importantly —
never lose a reply or private note when someone else changed the report before Save.

## Review inbox efficiency

### Server-side scope, filters, sort, and paging

- Apply role scope and app membership on the trusted server before filtering, sorting, or paging.
  A client-supplied application filter narrows within the permitted scope only; never widen it.
- Provide filters above the inbox card: application (all permitted applications or one),
  state/status, assignee/queue (for example **My queue**, **Unassigned**, **All**), and quick
  views for **Needs reply**, **High impact/blocked**, and **Stale** (older than the configured
  number of days). Keep the filter card separate from record cards.
- Sort by an explicit rule (for example impact/blocked first, then longest waiting, or newest);
  expose the current sort in the UI. Perform sorting, filtering, and cursor/offset paging on the
  server with stable ordering and no duplicate/missing rows across pages. Load bounded pages (for
  example 50 rows) with an explicit **Load more** or list incremental loading; virtualize long
  lists inside a bounded row with independent scrolling.
- Prefer a read procedure that returns only the columns the inbox needs; add supporting indexes
  through the shared database-owner migration. No query inside a row loop and no client-side
  load-all.
- Preserve the selected ticket by verified application code plus ticket ID across refresh,
  filter changes, sort changes, and loading more — never by list index. If the selected record no
  longer matches the filter, keep the detail visible with a notice until the reviewer selects
  another item or closes it; do not silently drop a typed reply.
- Persist filter choices only as a local per-reviewer preference if the host has settings
  storage; otherwise keep them for the session. Never store them in a shared location.

### Record and detail panel

- Each inbox card shows reference, application, kind/state, title, impact, distinct affected
  count, age/last update, and unread/new marker; status is readable without color and metadata
  can wrap. Follow the one-card-per-record, selection-border-thickness, and accessible action-name
  rules already in `mockups/BUILD-GUIDE.md`.
- Selecting a card loads its detail through an authorized read procedure with cancellation of
  stale selection requests. Keep selection loading non-blocking and do not lose current field
  edits while loading another record.
- The detail panel clearly separates the employee-visible reply editor from the private internal
  notes editor. Label the private editor **Private internal note — never shown to the employee**
  (not color alone) and use separate bindings/commands. Never include private notes in the
  employee-visible reply, notification, community projection, or export.
- Show only allowed next states for the current state and role, and indicate when a reply is
  required for the chosen transition. Validate before calling the review service; keep the typed
  text on validation failure.
- Disable the save action while a request is in flight and guard against double activation.
  If a save succeeds, update only that row/detail and affected counts rather than reloading the
  whole page; announce success through a polite live region and keep focus predictable.
- Use a compact, discoverable keyboard model: standard list arrow navigation and Enter/selection
  behavior, plus an explicit review-save accelerator (for example `Ctrl+Enter` from the reviewer
  panel) that is verified against host shortcuts and never fires while typing in another control.
  Show the shortcut in the button tooltip/keyboard help. Expanders for assignment, merge,
  moderation, and export must be keyboard reachable and must not discard draft text.
- Keep assign/merge/moderation/export actions as separate, confirmable actions. Irreversible
  actions (withdraw, merge) require confirmation; preserve original history on merge.

## Conflict-safe reply protection

### Preserve drafts during selection changes

- Keep the unsaved employee reply and private note per selected ticket in memory for the
  reviewer session; when switching to another ticket and back, restore them and show a subtle
  indicator that an unsaved reply draft exists. Where the host supports the protected per-user
  store, persist reviewer drafts for the same user and clear them on logout/account switch.
- Never let a selection change overwrite an unsaved reply without stashing it first. Clear
  drafts only after a successful save or an explicit discard confirmation.

### Handling stale revisions (-4)

The review procedure already rejects stale revisions. Implement this exact UI behavior:

1. Do **not** automatically retry the review call after a `-4` response, and do not auto-reload
   over the reviewer's text.
2. Keep the typed employee reply, private note, and the reviewer's chosen state visible exactly
   as entered. Do not clear, truncate, or replace any field.
3. Show a prominent, accessible warning `InfoBar`/banner in the reviewer panel:
   **This report changed since you opened it. Your reply has been kept. Reload the latest version
   before saving.** Offer **Reload latest** and a way to copy the reply text if desired.
4. **Reload latest** fetches the current ticket/detail and updates the displayed revision and
   status. Keep the reply and private note text; set the state picker to the latest actual state
   and require the reviewer to choose a valid next state and press Save again. Never treat the
   reload as an implicit save or auto-retry.
5. If the reload itself fails or the app is offline, keep the typed text and warning visible,
   allow copy, and let the reviewer retry the reload later. Do not lose the draft on failure.
6. Show what changed only from safe reviewer-visible fields (for example previous/current status
   and revision); do not expose private details unnecessarily.
7. After a successful re-review, update the row in place, clear the warning and the draft,
   refresh affected counts, and announce **Review saved** politely.

### Other failure paths

- `-1` storage failure and network timeouts: keep all typed fields, do not claim success, and
  avoid blind automatic retries of a review decision. Show a clear message with a safe
  **Reload latest** path where appropriate; if a timeout might have committed, reload to check
  before trying again.
- `-2` validation/invalid input: highlight the field-level issue, keep the text, and do not
  reload or clear.
- A reviewer never sees another user's draft. On logout/account switch clear in-memory drafts and
  reload only the new user's authorized scope.

## Data and service contract

- Add companion reviewer read procedures via the shared database owner: a server-side scoped,
  filterable, sortable paged inbox; authorized detail including safe history; and any separate
  internal-note/assignment read or write that does not exist in the starter SQL. Keep the
  existing `winui3_ticket_Review` revision check and its `-4` contract.
- The trusted service derives reviewer identity and role from the session; never accept a
  caller-supplied reviewer identity or client-side role bypass. Enforce allowed transitions
  server-side and return the existing negative status language.
- Indexes for the inbox filters/sort and cursor stability belong in the shared-owner migration
  ledger. No raw MySQL SQL in C#; no ERP writes.
- The review response `-4` contract must stay distinguishable from generic failure so the UI can
  preserve text and show **Reload latest** instead of retrying.

## Changes required in kit artifacts

| Artifact | Required change |
|---|---|
| `mockups/BUILD-GUIDE.md` | Update the Administration screen: filter/sort/paging, selection key, draft stashing, conflict warning/reload flow, separate private-note editor, keyboard/shortcut rules, in-place success update, and announcement behavior. |
| `mockups/index.html` | Add a sample conflict/reload state and visible draft-preservation note to the review panel; keep preview actions non-sending and selection keyed by sample app + ID. |
| `templates/FeedbackCard.xaml.txt` | Bind the admin card to reference/app/status/impact/count metadata with unread marker and accessible action names; keep filters outside repeated cards. |
| `templates/WinUI.xaml.txt` | Add the reviewer detail layout, separated reply/private-note editors, conflict `InfoBar`, reload action, and allowed-state picker placeholders. |
| New template fragments | Add reviewer view-model/service fragments or tests showing conflict `-4` preservation, no auto-retry, reload-and-reconfirm, and in-flight save guard. |
| `references/integration.md` | Document the reviewer inbox/detail/notes contracts, `-4` UI handling, server-side role scope, and selection key rules. |
| `CHECKLIST.md` | Expand 6.2 with server-side filtering/paging, keyboard model, draft stashing, conflict-safe `-4` flow, in-place updates, and status-transition concurrency tests; add these to 2.2/2.3 and 8.2. |
| `SKILL.md` | Add the reviewer triage and conflict work to the workflow. |
| `tests/preview.cjs` and `tests/browser.py` | Add checks that selection and filters keep the same app+ID key, conflict warning keeps reply text, reload keeps text and requires a second save, private notes are visually/semantically separate, and keyboard paths reach filters/actions. |

## Acceptance criteria

- Inbox filter, sort, and paging happen server-side within the reviewer's role scope; pages have
  no duplicates or gaps; long lists virtualize; no per-row query loops; selection survives
  refresh/filter/sort/load-more by app+ID and the selected record stays visible if filtered out.
- Switching tickets and returning preserves an unsaved reply/private note in the reviewer session
  (and protected per-user storage where implemented); logout/account switch never exposes another
  reviewer's draft.
- On a simulated concurrent update returning `-4`, the reply and private note remain exactly as
  typed, no automatic retry occurs, the warning is announced and visible without color alone,
  **Reload latest** preserves the reply and updates revision/status, and a fresh explicit Save is
  required and succeeds. The same preservation holds for timeout/storage failures.
- Save success updates only the relevant row/detail and counts, clears only that saved draft, and
  announces success without reloading the whole page.
- Private notes never appear in employee-visible fields, notifications, Community data, or
  exports. Allowed-state validation and server-side conflict rejection remain enforced.
- Keyboard-only navigation, screen-reader labels, scaling, high contrast, long titles/localized
  labels, and empty/loading/denied/offline/conflict states pass native verification. All new SQL
  and indexes are listed in the shared-owner migration ledger and sandbox-tested.
