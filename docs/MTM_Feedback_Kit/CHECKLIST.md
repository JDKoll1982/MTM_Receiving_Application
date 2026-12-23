# Implementation checklist

Copy into each repository’s planning area. Give each row a local task number, status, owner, changed paths and evidence according to local conventions. Shared DBA tasks have one owner across applications. Preserve failed, blocked and deferred items explicitly.

## 1 · Discovery and boundaries

- [ ] 1.1 Identify app, branch, framework, role service, navigation, commands, localization, error handling and database rules.
- [ ] 1.2 Run source inventory and manually reconcile every project, configuration and startup hook. Record baseline failures.
- [ ] 1.3 Map app ID and identity to the shared contract. Choose a trusted authorization boundary and define staff, reviewer and administrator permissions.

## 2 · Database and contract

- [ ] 2.1 Review starter SQL with the shared owner. Confirm supported server, procedure outputs, strict mode and test isolation.
- [ ] 2.2 Add missing review, history, publication, attachment, diagnostics and notification routines and data structures through versioned migrations. Define allowed transitions, indexes and retention.
- [ ] 2.3 Test synthetic submissions from all three apps, repeat delivery, concurrent changes, unauthorized access, cross-app isolation and approved summaries. Record DBA deployment dependency.

## 3 · Mandatory debug, error and logging migration

- [ ] 3.1 Characterize existing sinks, severity, debug flags, startup, fatal handlers, retention and exports.
- [ ] 3.2 Introduce typed session trail, operation scopes, single incident owner and allowlisted export. Add redaction and concurrency tests first.
- [ ] 3.3 Migrate debug writers, logging providers and every affected caller. Preserve audit, cleanup, DI lifetime and shutdown behavior.
- [ ] 3.4 Adapt result errors, dialog service, background tasks and crash marker recovery. Prevent recursive reports and repeated dialogs.
- [ ] 3.5 Compare inventory before and after, validate Debug and Release and document every exception.

## 4 · Delivery

- [ ] 4.1 Implement immutable submissions, protected drafts, durable per-user outbox, retry classification and reconciliation after uncertain delivery.
- [ ] 4.2 Test app restart, logout, account switch, disk failure, offline mode and reconnect. Confirm no silent losses or duplicates.
- [ ] 4.3 Wire diagnostic consent, screenshot preview, masking, expiry and independent attachment retries.

## 5 · Employee experience

- [ ] 5.1 Add shell entry, Help action, contextual error shortcut and optional conflict-free hotkey. Preserve active work.
- [ ] 5.2 Build bug and suggestion forms, validation, similar items, review, cancellation and confirmation.
- [ ] 5.3 Implement personal history, employee replies, release notifications and known issues. Separate local pending items from server receipts.

## 6 · Community and administration

- [ ] 6.1 Add moderation, distinct support counts, follow, withdrawal and duplicate merge with original history preserved.
- [ ] 6.2 Add scoped inbox, filtering, assignment, severity, private notes and status transitions with concurrency handling.
- [ ] 6.3 Separate fixed, tested and released. Record version, notify followers once and support reopening.

## 7 · Development and reporting

- [ ] 7.1 Add sanitized SpecKit Markdown export and reviewer-only GitHub draft preview. Keep publication disabled until separately authorized.
- [ ] 7.2 Add trend, impact, age and resolution metrics by app, with release and duplicate semantics documented.

## 8 · Verification and rollout

- [ ] 8.1 Compare six native screens to the preview at supported sizes and scaling. Check accessibility, permissions and empty states.
- [ ] 8.2 Run native builds, unit, integration and regression suites. Validate no app database changes or ERP writes.
- [ ] 8.3 Document configuration, shared schema revision, fallback behavior, rollback and remaining dependencies. Verify the app runs without the kit folder.
