# Feature input: Exhaustive Receiving workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit only the current `Module_Receiving` implementation and produce complete, source-traced user-facing workflow documentation.

## Requirements

1. Inspect every Receiving view, dialog, ViewModel, command, event path, service, DAO, setting dependency, navigation entry point, stored procedure, and read-only Infor Visual query that participates in a user-visible task.
2. Find every distinct user goal and meaningful variation: create, edit, search, filter, remove, receive, validate, print, lookup, history, error recovery, and any other behavior actually implemented. Do not assume all examples exist.
3. Trace every actionable control from XAML through its handler/command and the actual service/DAO/database behavior to the visible result. Record display-only and excluded controls with reasons.
4. Identify exactly which paths mutate MySQL and which only read. MySQL writes must trace to stored procedures. Infor Visual remains read-only.
5. Identify role/configuration variation and dependencies only where supported by code.
6. Give each materially distinct workflow a stable ID, one `Workflow.md`, one screenshot plan, and its own `images/` directory.
7. Mark destructive workflows as requiring dedicated synthetic `TEST-` fixtures. Do not select arbitrary production-derived rows for mutation.
8. Update the shared inventory, module matrix, traceability matrix, and audit history. Perform UI-first and source-first passes until a complete independent pass finds no additional workflow.
9. Do not execute workflows or capture final screenshots in Session 1.
10. If Companion marks this feature `oversized`, split it by bounded Receiving workflow families before planning.

## Acceptance

Every current Receiving workflow is accounted for, source-traced, assigned a stable ID, linked to deterministic values/prerequisites or an explicit blocker, and has expected results plus a screenshot plan. Unknown behavior remains unresolved rather than guessed.
