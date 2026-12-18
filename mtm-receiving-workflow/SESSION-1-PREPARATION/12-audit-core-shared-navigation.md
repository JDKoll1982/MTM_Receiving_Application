# Feature input: Core, Shared, application shell, and navigation audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit `Module_Core`, `Module_Shared`, the root application shell, startup, navigation, and cross-cutting user-facing surfaces.

## Requirements

1. Inspect `App.xaml`, startup/configuration flow, `MainWindow`, navigation registrations, shell menus/tabs, shared views/controls, global commands, dialogs, notifications, error presentation, and cross-module entry points.
2. Document a workflow only when a user can initiate or observe a distinct user goal. Do not turn internal helper methods into user workflows.
3. Trace each shell/shared action to its owning module, ViewModel/command, service, DAO, and visible result. Link to a module workflow rather than duplicate its detailed steps when a control only navigates there.
4. Inspect role/authorization, startup gating, keyboard navigation, and window behavior only where implemented.
5. Account for all actionable shell/shared controls and record exclusions with reasons.
6. Assign IDs to cross-cutting workflows and create a dedicated `Workflow.md` and screenshot plan for each.
7. Update the shared inventory, module matrix, traceability matrix, and audit history. Run independent UI-first and source-first passes until no new global workflow appears.
8. Do not execute business workflows or capture final screenshots during Session 1.
9. If Companion marks the scope `oversized`, split Core, Shared, and shell/navigation into separate specs before planning.

## Acceptance

Every user-facing shell or shared action is documented or linked to its owning workflow. All non-workflow controls are accounted for with a reason.
