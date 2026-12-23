# Amendment 05 — Shorter form, pre-filled context, and similar-report search

Last Updated: 2026-12-22
Status: Approved for planning. Applies to all three client applications.

## Decision and outcome

An employee should be able to send a useful report after typing only a title and a description.
Known context is filled in; questions that are only helpful for triage stay collapsed until the
employee wants them; and approved similar reports appear while they type so duplicates are easier
to avoid without blocking submission.

## Form fields and validation

### Always visible

- **Title \*** — required, maximum 140 characters. Show a subtle counter when near the limit;
  trim validation matches the server contract.
- **What were you trying to do, and what happened? \*** for a problem, or **What would you change
  and why? \*** for a suggestion — required multiline field, maximum 4000 characters after
  composition. Explain with a short hint if the host uses hints.
- **Save draft** and **Review submission** remain. Review omits no information: it shows all
  entered values, every omitted optional field as **Not provided** if helpful, and the diagnostics
  and screenshot state from amendment 04.

### Optional expander

- Add one collapsed expander: **Add details to help us triage (optional)**. Keep it collapsed by
  default; preserve its open/closed state while editing the same draft if practical. It contains
  only optional questions:
  - **Category** — a single choice, pre-selected from an approved static mapping of the captured
    page/error context; fall back to **Other**. Never guess from the user's prose. The employee
    can change it.
  - **How often does this happen?** — optional choices such as every shift / sometimes / once /
    not sure, with an explicit empty/Not sure state.
  - For a problem: **How does this affect your work?** — optional; maps labels to the existing
    allowlisted impact values (Workaround, Blocked, Slow, Visual). Absent maps to SQL NULL /
    omitted as the contract already allows.
  - For a suggestion: **Main benefit** — optional; additional benefits are composed as plain
    text sections only when entered.
- Only **Title** and **Detail** are required. Remove the required asterisks and validation errors
  from the moved optional questions. The client and server validation must agree that blank
  optional answers are valid.
- Compose `Detail` as plain-text sections for the answered optional questions only; do not emit
  empty headings or lines. Keep the combined 4000-character limit and validate after formatting.
  Keep diagnostics and error reference out of `Detail`; the error reference is separate metadata
  from amendment 01.
- The existing `winui3_ticket_Submit` parameter contract does not need a new column for this
  amendment: `Impact` stays nullable, `Category` falls back to the approved default, and optional
  frequency/benefit values are part of the composed `Detail`. Confirm the existing SQL accepts
  NULL impact and the chosen category vocabulary before relying on it.

### Pre-fill and editing

- Pre-fill verified application name, page/route, and version from the captured origin
  (amendment 01) and show them in the rail; they are facts, not free-text inputs.
- Opening from an error dialog pre-fills only the neutral editable narrative and removable error
  reference described in amendment 01. Never pre-fill a guessed category from error prose; the
  category may use the approved static page/error-code mapping only.
- Do not overwrite a restored draft with new pre-fill. Use the lossless draft/error choice in
  amendment 02.
- Application/page/version metadata remain editable only through the host context, not by typing.
- Helper text and empty states must make clear which fields are optional; do not mark optional
  fields with asterisks.

## Similar-report search

- While the user types Title or Detail, search approved public summaries for the current
  verified app after a 350 ms idle debounce. Start at a small meaningful threshold (for example
  three trimmed characters; verify the local choice) and do not search empty/whitespace text.
- Query only through the trusted service and a parameterized read procedure over the approved
  Community projection. Never search private descriptions, drafts, unapproved tickets, internal
  notes, reporter identity, or attachments, and never use raw SQL in desktop code.
- Show at most three to five matching results in a non-blocking **Related reports** rail/panel:
  kind, reference, approved title, short approved summary, status, distinct supporter count, and
  Released version when applicable. Results appear without a modal, alert, or blocked Submit.
- Cancel stale searches with `CancellationToken`. A response for an older query must never
  overwrite the results for the current text. Debounce and cancellation must tolerate fast typing
  and page closure.
- If the lookup fails, times out, or is offline, omit or quietly label the panel unavailable
  (**Related reports aren't available right now**). It must never block Review or Send and never
  show an error dialog for a failed search.
- Do not log, store, or include the search text in diagnostics. The search uses only the
  authenticated, app-scoped trusted endpoint; arbitrary user text is never treated as a route or
  query fragment.
- Each result offers **View in Community**; following it preserves the in-progress form and
  scroll/selection, and returning restores the form without loss (and without losing a restored
  draft). Where the host supports the Community support action, the result may also offer
  **I'm affected too** / **Upvote** inline. If the employee supports an existing item, show
  confirmation, keep their draft, and let them decide whether to send their own report; never
  clear the draft or silently submit it.
- Announcing result changes should be polite and bounded (for example **2 related reports
  found**) without moving focus away from the field being typed. Each result card follows the
  one-card-per-record rules and accessible action names scoped to its title.
- The server procedure must validate query length/characters, cap returned rows, use parameters
  (no injection), and return only the approved projection with app isolation. It is a companion
  read procedure owned by the shared database owner; list it in the migration ledger.

## Changes required in kit artifacts

| Artifact | Required change |
|---|---|
| `mockups/BUILD-GUIDE.md` | Update screen 1/2 bindings: only Title and Detail required; optional expander and defaults; live approved-summary search, debounce/cancel, privacy, non-blocking failure, input preservation, and inline support rules. Update Review wording for omitted optional fields. |
| `mockups/index.html` | Simplify the form to Title/Detail plus the collapsed optional expander; model the category default and live related-results panel with preview-only sample data; preserve typed input when visiting/returning from Community. Update the review output to match. |
| `templates/WinUI.xaml.txt` | Replace the required-fields fragment with the required Title/Detail fields, the collapsed optional expander, validation summary, and non-blocking Related reports panel. Use native controls and theme resources. |
| `templates/Feedback.cs.txt` | Update validation composition to emit only answered optional sections; add pre-fill mapping, debounced/cancelled similar-report search via a service, explicit query/result DTOs without private fields, and state preservation for Community round-trips. |
| `references/integration.md` | Update the submission validation paragraph for the optional fields and composed `Detail`; add the approved-summary search read contract and no-search-logging rule. |
| `CHECKLIST.md` | Update 5.2 for minimal required fields, expander defaults, pre-fill, live search, cancellation, privacy, and return-to-form restoration; add server-side search tests to 2.2/2.3 and UI checks to 8.1. |
| `SKILL.md` | Include the simplified form/search work in the implementation sequence. |
| `tests/preview.cjs` and `tests/browser.py` | Adjust existing form/test expectations (they currently expect visible optional fields such as **Main benefit**); add checks for collapsed options, error pre-fill, related-results behavior, non-blocking failure, and draft preservation on navigation. |
| `templates/Feedback.cs.txt` or tests | Add unit-testable cases proving omitted optional fields validate, compose without blank headings, and never include diagnostics in `Detail`. |

## Acceptance criteria

- With only Title and Detail filled, the form validates and submits through the existing
  contract; optional questions are collapsed by default, keyboard reachable, and clearly optional.
- Category has an approved default from captured context and never from prose; frequency/impact/
  benefit remain absent safely when not answered; composed `Detail` has no empty headings and
  respects the 4000-character limit.
- Pre-filled Application/Page/Version come from captured origin; error-origin prefill and
  removable reference follow amendment 01; restored drafts are never overwritten.
- Typing in Title/Detail triggers debounced, cancelled approved-summary searches. Stale responses
  cannot replace newer results; editing quickly or closing the pane cancels pending work.
- Search shows only approved public fields for the current app; no private marker, reporter
  identity, draft, or internal note ever appears. Search text is not logged or included in
  diagnostics.
- Lookup failure/offline never blocks submission or shows a modal error. Viewing Community and
  returning preserves all input and the restored draft state.
- Inline support, when shown, is idempotent, announces its result, keeps the draft, and does not
  silently submit a duplicate. All accessibility, scaling, and theme checks pass.
