# Amendment 03 — Close the loop: updates, release notices, and known issues on errors

Last Updated: 2026-12-22
Status: Approved for planning. Applies to all three client applications.

## Decision and outcome

An employee should learn what happened after they report, without re-checking a list, and should
see when an error they just hit is already a known issue.

1. Tell the reporter and followers when a report gets a meaningful update, is fixed, and is
   released; keep the two fix states distinct.
2. Show an in-app unread indicator for those updates and show them in My submissions.
3. In eligible error dialogs, show up to three approved known issues matching the app, page, and
   approved error code, with **I'm affected too** / **Upvote** and a link to Community.

No operating-system toast or lock-screen notification is part of this amendment. Keep all
updates inside the signed-in app session for privacy.

## Notification model

### Events and wording

- A notification event is created once per meaningful employee-visible change, for the reporter
  and active followers of that ticket. Events are:
  - A new employee-visible reply from a reviewer.
  - A request for more information from the employee.
  - Confirmed/Planned status milestones approved by the host vocabulary.
  - **Fixed** or **Implemented** (code or change complete, not yet in a release).
  - **Released** with a recorded release version.
  - A duplicate merge that links the report to a canonical ticket.
- Do not notify for internal notes, moderation removals, assignment changes, severity changes,
  or other reviewer-only edits. Private notes and attachments never appear in an event.
- **Fixed** and **Released** are separate events and separate labels:
  - Fixed: **Fixed — will be available in a future release.**
  - Released: **Released in version X.**
  Never tell an employee a fix shipped when only Fixed/Implemented is recorded.
- Each event has a stable ID and timestamp (UTC), ticket reference, safe event type, safe status
  label, release version when released, and only the employee-visible reply/publishable summary.
  Recording Released notifies followers exactly once. Retrying delivery or re-reading history must
  not create a second event or duplicate notification.
- Withdrawn tickets stop producing new follower notifications. The original reporter can still
  see their own withdrawal result if the host has one.

### In-app delivery

- On app launch, sign-in, reconnect, navigation to My submissions, and a low-frequency foreground
  refresh, fetch update events after the user's durable cursor. Do this asynchronously and never
  block startup or page rendering.
- Persist the cursor in the protected per-user store, scoped by verified actor and app. On
  offline/reconnect/restart, resume from the last confirmed cursor. Advance the cursor only after
  the events have been received and stored or acknowledged; deduplicate by event ID.
- Show an unread indicator on the title bar Feedback button (and the My submissions navigation
  item) when the signed-in user has unread update events. The indicator is not color-only: the
  button's accessible name includes the count, for example **Send feedback, 2 unread updates**.
- Opening the updates area or the related ticket marks those events read with the host's
  idempotent procedure or advances the cursor. Updating the badge must not remove an unread event
  before it is visible to the user.
- My submissions shows unread markers, the latest update, and the event timeline for the selected
  ticket. Released items show **Released in version X**; Fixed items say not yet released. The
  reply editor remains available.
- Keep the UI readable without color. Use a polite live region for newly arriving update counts
  only when the user is on My submissions; do not interrupt typing in the feedback pane.
- Shared PC: unread state, cached update text, and cursor are per verified user. Clear in-memory
  updates and badge immediately on logout or account switch. Never show a previous user's update
  text, title, or count.

## Known issues in error dialogs

- When an eligible error dialog opens, show the error message, saved-state statement, reference,
  and safe actions immediately. Do not delay the dialog for a network call.
- Asynchronously ask the trusted service for approved known issues matching the verified app,
  stable `PageKey`, and approved error code (for example an enum/category, never raw exception
  text). Show up to three results in a clearly labeled **Known issues** section.
- Known issues are read only from the approved Community projection: approved title, approved
  public summary, status, distinct supporter count, and release version when released. Never
  return reporter identity, private descriptions, private replies, or attachments. Respect the
  same app isolation and withdrawn-item rules as Community.
- Order matches by server-side relevance/pinned rules; no client-side fuzzy matching of employee
  text. If there is no match, the query fails, or the app is offline, omit the section entirely.
  If an approved bounded cache of known issues is used, show its age (for example **Last checked
  12 minutes ago**) and omit expired entries. Never show an empty card, spinner, or error notice
  for a non-essential lookup.
- Each known-issue item includes:
  - Title and short public summary, status label, and distinct supporter count.
  - **I'm affected too** for a problem or **Upvote** for a suggestion, reusing the Community
    support action and its distinct-actor count. Disable while saving; refresh the count after
    success; show an inline confirmation or failure without hiding the item. If the user already
    supports it, show the existing supported state, not a second vote.
  - A **View in Community** link where the host permits navigating; preserve the originating
    page state if the user follows it (per amendment 02's work-preservation rule).
- Clicking **I'm affected too** does not create a new ticket, does not insert a duplicate support
  row, and must not require leaving the error dialog. It must not silently fail.
- If the known issue is already **Fixed** or **Released**, show that status and version plainly.
  Do not automatically recommend Retry unless the host already marks Retry safe.
- Never let this async section steal focus or move the dialog's buttons under the user's pointer.
  Reserve stable space or insert with a polite live announcement and keep focus on the dialog's
  current control.

## Data and service contract

These are companion additions to the shared `mtm_feedback` schema. The shared database owner
designs and deploys them through a numbered migration; desktop code never adds DDL or raw SQL.

- An immutable employee-visible event/history source (new companion table or existing history
  rows exposed with stable event IDs). It must capture event type, ticket, actor scope, approval
  state, release version, created UTC, and enough safe text for the notification. Do not expose
  internal notes or private reviewer identity.
- A read procedure for updates after a cursor, scoped by verified app and actor. The trusted
  service authenticates the caller and maps the verified principal to the actor; the client never
  supplies an unchecked identity. It returns bounded rows, a next cursor, and only public-to-
  reporter fields. Document how the cursor handles server out-of-order writes and deleted data.
- An idempotent read/ack procedure or cursor rule so event delivery is exactly-once in the UI
  even if the service returns an event twice. Fixed/Implemented and Released transitions are
  validated server-side and record the release version once.
- A bounded read procedure for approved known issues by app, `PageKey`, and approved error code,
  returning the approved projection only. The support action uses the existing approved support
  procedure with server-derived identity and uniqueness.
- Record these procedures in the migration ledger and smoke-test them with synthetic identities
  before enabling the indicators or known-issue section.

## Changes required in kit artifacts

| Artifact | Required change |
|---|---|
| `mockups/BUILD-GUIDE.md` | Update the shell title-bar badge, My submissions updates/timeline, Community support reuse, Error dialog known issues, and the Fixed-versus-Released wording. Add the non-blocking async and privacy rules. |
| `mockups/index.html` | Add a sample unread badge, sample updates/timeline, known issues section in the error dialog, and preview-only notes for **I'm affected too** and marking read. Keep all actions non-sending and use synthetic data. |
| `templates/FeedbackCard.xaml.txt` | Add unread marker and update/status bindings that remain readable without color; keep action placement inside each card. |
| `templates/WinUI.xaml.txt` | Add the known-issues section and update summary/timeline fragments using theme resources and the type ramp. |
| New template fragments | Add a small update-event DTO / service contract fragment and a safe known-issue projection fragment under `templates/`; do not put private fields in the shared projection. |
| `references/integration.md` | Extend the companion-tables section with update events/cursor, Fixed versus Released rules, known-issue read contract, and support reuse. Add the never-toast/never-lock-screen privacy rule. |
| `references/diagnostics-refactor.md` | Update step 4/6 so the error dialog loads known issues asynchronously only for eligible failures and never blocks or recurses on a known-issue lookup failure. |
| `CHECKLIST.md` | Expand 2.2 with the companion read/ack procedures and indexes; expand 5.3 with in-app updates/unread; expand 6.3 with Fixed/Released separation and once-only release notification; add known-issue accessibility/offline checks to 8.1/8.2. |
| `SKILL.md` | Add the update/release and known-issues work to the workflow. |
| `tests/preview.cjs` and `tests/browser.py` | Cover fixed vs released labels, unread badge accessibility, known-issue card actions, error dialog responsiveness, and approved-projection-only rendering. |

## Acceptance criteria

- A reviewer reply and the key status milestones produce one in-app event per follower; internal
  notes and reviewer-only edits produce none.
- **Fixed** and **Released** display distinct labels; Released records one version and notifies
  once. Announcement text never implies release for a Fixed-only item.
- Unread updates survive offline/restart via the durable cursor with no duplicates and no lost
  events; marking read updates the badge and survives restart only for the same user.
- On a shared PC, logout/account switch clears all update text, badge, and cursor visibility for
  the next employee; the previous user's data is never shown.
- The error dialog appears immediately; a slow/failed known-issue lookup changes nothing about
  the error's message, saved state, Retry rules, or action availability.
- Only approved public fields appear in known-issue cards. A synthetic private marker in a
  ticket's private description, reply, attachment, or reporter identity never reaches the dialog
  or notifications.
- **I'm affected too** / **Upvote** from the dialog is idempotent, reflects the distinct-actor
  count after refresh, reports failures inline, and never creates a duplicate ticket.
- The same known issue is not shown across an application boundary; withdrawn items disappear
  from the section.
- All new SQL is a DBA-owned migration listed in the ledger and covered by sandbox contract tests.
  Native accessibility, scaling, and high-contrast checks pass.
