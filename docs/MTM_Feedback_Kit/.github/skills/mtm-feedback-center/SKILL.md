---
name: mtm-feedback-center
description: Integrate employee feedback into MTM desktop applications, refactor debugging, errors and logs, and consume the shared feedback schema.
---
# Work sequence

1. Locate the extracted kit root three levels above this skill directory. Read the root README and CHECKLIST. Inspect host instructions and requirements before editing. Record the current application, branch, UI framework, installed versions and database policy. Keep the user's working tree intact.
2. Read references/integration.md and references/diagnostics-refactor.md. Run scripts/inventory.py against the repository root. Reconcile results manually and create a migration ledger. Review current providers, redaction, DI, dialogs, user identity and shutdown behavior.
3. Read database/README.md and inspect SQL under the kit root. Use the common contract. The database owner provisions the shared schema once. No direct client trust of employee-supplied identity. Coordinate shared extensions with the designated owner. Keep the service disabled until identity and role checks work.
4. Apply templates/Diagnostics.cs.txt, SupportExport.cs.txt and DiagnosticsTests.cs.txt as patterns. Refactor existing owners and migrate callers in testable slices. Then adapt Feedback.cs.txt, Navigation.xaml.txt, FeedbackCard.xaml.txt and WinUI.xaml.txt. Reuse existing DTOs, results, async helpers and native styles. Never copy placeholder host APIs blindly.
5. Reproduce mockups/index.html according to mockups/BUILD-GUIDE.md. Add production behavior behind all controls. Provide permission checks, keyboard access, compact layouts, error states and offline confirmation. No sample identities, badges, counts or mock bypasses in production.
6. Complete each checklist phase and run the project's native test suite. Run kit checks separately. Capture evidence using synthetic data. Resolve regressions before proceeding and document genuine deployment blockers. A static check is not a compiled build, SQL execution or native UI comparison.
