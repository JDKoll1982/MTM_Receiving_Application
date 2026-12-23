# MTM Feedback Center UX amendments

Last Updated: 2026-12-22
Status: Approved for planning. Apply these amendments to the kit before implementation.

These six amendments record the user-approved improvements to the MTM Feedback Kit. They
extend the existing kit; they do not replace its privacy, authorization, database ownership,
read-only ERP, or validation rules.

## Approved defaults

- **Entry points:** a button in the existing window title bar, an optional conflict-free keyboard
  shortcut, and a **Report this problem** action on eligible error dialogs.
- **Diagnostics consent:** diagnostic details and screenshots are always off by default and need
  an explicit tick for every report. The choice is not remembered across reports or restored drafts.
- **No silent collection:** the user can preview, remove individual diagnostic groups, and mask or
  remove a screenshot before anything is sent.
- **Preserve work:** feedback opens beside the current screen and never discards the user's current
  screen state or typed draft.

## Amendments

| File | User-visible improvement | Main kit surfaces to amend |
|---|---|---|
| [01-contextual-entry-and-error-reporting.md](01-contextual-entry-and-error-reporting.md) | Start feedback from the title bar, a shortcut, or an error dialog with context filled in | Shell, BUILD-GUIDE, error dialog, navigation template, CHECKLIST 5.1 |
| [02-side-pane-and-draft-restore.md](02-side-pane-and-draft-restore.md) | Open feedback beside the current screen; save and restore drafts automatically per user | Shell and pane layout, draft lifecycle, templates, CHECKLIST 4.1, 5.1, 5.2 |
| [03-close-the-loop-notifications-and-known-issues.md](03-close-the-loop-notifications-and-known-issues.md) | Tell people when their report is fixed or released; show known issues inside error dialogs | Notifications, My submissions, Community, error dialog, companion read procedures, CHECKLIST 5.3, 6.3 |
| [04-transparent-opt-in-diagnostics.md](04-transparent-opt-in-diagnostics.md) | Show exactly what will be sent, let people remove parts, and mask screenshots before sending | Diagnostics consent UI, preview, screenshot masking, diagnostics refactor, CHECKLIST 4.3 |
| [05-low-friction-form-and-similar-search.md](05-low-friction-form-and-similar-search.md) | Pre-fill known context, ask only Title and Detail, hide optional questions, and search similar reports as the user types | Forms, validation, approved-summary search, CHECKLIST 5.2 |
| [06-reviewer-triage-and-conflict-safe-replies.md](06-reviewer-triage-and-conflict-safe-replies.md) | Faster reviewer triage and no lost replies when a report changes during review | Administration screen, conflict handling, reviewer procedures, CHECKLIST 6.2 |

## Suggested order

1. Amend the plan artifacts first: `README.md`, `CHECKLIST.md`, `SKILL.md`,
   `mockups/BUILD-GUIDE.md`, `references/integration.md`, `references/diagnostics-refactor.md`,
   the templates, the mockup, and the preview tests.
2. Implement the shared form and shell work: amendment 01, then 02, then 05, then 04.
3. Add the closed-loop feedback behavior in amendment 03.
4. Add reviewer efficiency and conflict safety in amendment 06.
5. Refresh the preview and rerun the kit checks after each amendment.

Amendments 01, 02, 04, and 05 touch the same form and must be implemented together so one
screen does not contradict another. Amendment 03 depends on the approved Community projection
and support action. Amendment 05 depends on an approved-summary search read procedure.

## Rules that apply to every amendment

- Keep the existing kit non-negotiables: `x:Bind`, native theme resources, type-ramp font sizes,
  spacing ladder, MVVM boundaries, stored procedures only, and read-only Infor Visual.
- Never claim a ticket was sent before a positive receipt. Keep local draft and confirmed ticket
  states visibly distinct.
- Treat employee prose as untrusted. Never place reporter names, private descriptions,
  attachments, raw SQL, connection details, typed control values, or absolute paths in public
  projections, notifications, known-issue matches, or exports.
- Do not deploy SQL. Every schema or stored-procedure addition is a companion migration owned by
  the shared database owner and listed in the migration ledger.
- Preserve shared-PC rules: signed-in user scope, no cross-user draft or notification restore,
  and clearing in-memory sensitive state on logout or account switch.
- Keep all existing kit checks passing. Add preview and contract checks for every new behavior.

## Prompt for the implementing agent

Copy this after attaching the amendments folder:

~~~text
Read docs/MTM_Feedback_Kit/amendments/README.md and all six amendment files. Apply them to
the Feedback Kit plan artifacts (README, CHECKLIST, SKILL, BUILD-GUIDE, references, templates,
mockup, and preview tests) before implementing. Treat the approved defaults in the amendments
README as requirements. Keep every existing kit rule, mark database changes as shared-owner
dependencies, update the preview and kit tests, and report changed paths, evidence, and any
unresolved contract or UI gaps. Do not deploy SQL or commit without authorization.
~~~

## Verification after applying the amendments

Run from `docs/MTM_Feedback_Kit`:

~~~powershell
$skill = ".github/skills/mtm-feedback-center"
python "$skill/tests/check.py"
node "$skill/tests/preview.cjs"
python "$skill/tests/browser.py"
~~~

Update `tests/preview.cjs` and `tests/browser.py` to cover the new entry points, pane behavior,
draft restore, consent defaults, similar-report search, known issues, and conflict handling.
