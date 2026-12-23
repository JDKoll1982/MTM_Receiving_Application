# Required refactor in every application

Refactor the existing debug, error and logging modules and their call sites. A new feedback page with a parallel logger fails acceptance. Preserve the host's public contracts, startup routing, severity policy, localization, user permissions, log rotation, support exports and failure semantics. Use adapters during migration. Remove obsolete paths only when all callers and regression tests are accounted for. Do not replace a working logging provider without evidence.

## 1. Inventory and baseline

From the extracted directory run the read-only inventory script against the parent checkout. It emits JSON paths and line numbers without source text. Check false positives and unreadable files. Search manually for configuration, sink packages, file writers, native crash handling, source generators, partial types, XAML resources, event subscriptions, DI lifetimes, static helpers, async void, command exception handlers, swallowed exceptions and sensitive interpolations. Inspect each project including services, startup, background tasks, tests and tools. Never reproduce secret values in the inventory.

Create a local migration ledger with rows for project, file/line, caller, current handling, severity, sink, user message, sensitive fields, replacement method, test, owner and completion. Record zero-hit modules as verified absent or unresolved. Baseline application build, representative log counts, startup, an expected validation failure, a database timeout, log retention and crash behavior. Use a disposable test environment.

## 2. Separate three responsibilities

| Owner | Before to locate | Target behavior |
|---|---|---|
| Debug and trace | Console writes, Debug.WriteLine, trace listeners, timers, debug flags, raw request dumps | Route approved structured events through a session-scoped bounded trail. Gate verbose development events by build and approved config. No raw control values, keystrokes or verbose production mode. |
| Errors | Catch/log/rethrow chains, ad hoc dialogs, global handlers, negative SP statuses | Map once into the host error service. Attach a stable incident ID, safe message key, retry safety, operation ID and captured origin. Retain the original failure internally according to policy. |
| Logging | Parallel providers, exception stringification, CSV/file writers and repeated error logging | Use one configured host pipeline. Enrich with safe identifiers and action, preserve retention, prevent duplicate events, and isolate sink failures. Keep support exports allowlisted and separate from raw local logs. |

Use the host correlation scope when available. A single workflow operation may have multiple distinct failure scopes. Reuse one scope for repeated handling of the same failure. Never deduplicate globally by exception message. Debug and ordinary informational events do not create tickets. Cancellation is not an application error. Expected validation stays inline. A transient failure that recovered can produce a warning, never a false success receipt or automatic bug report.

## 3. Refactor in slices

1. Add characterization tests and adapt the existing logger behind a non-throwing sink. Register it once in the composition root. Keep the existing formatter and production log destination unless unsafe. Preserve required audit records separately. Enrich records with app, build, UTC, route enum, operation and incident GUID. Never attach the entire exception to the support payload.
2. Replace unstructured debug dumps with typed events for stage, duration, dependency mode, cache age and result classification. Bound memory to the latest 30 approved events per session. Clear on logout, user switch and session expiry. Never share trails across employees. Filter by operation for concurrent workflows when needed.
3. Update DAO and service boundaries first. Preserve negative and zero statuses, result data, cancellation, stack semantics and retry policies. Return the failure through approved Result types. Log the terminal error at one owner. Lower layers may record stage events only. No UI from background workers.
4. Update the central error service, dispatcher and dialogs. Show plain language, safe next steps and a selectable reference. Offer Report this error only on eligible failures. A report carries the original incident ID separately from its unique submission GUID. If logging fails, keep the underlying user error visible. Use a bounded independent health counter or approved fallback with no recursive logging.
5. Migrate feature callers by module. Replace duplicate dialogs and raw debug messages, then update startup and global exception boundaries. Preserve fatal termination policy. At fatal shutdown attempt only a minimal protected crash marker. No modal, network or database dependency. On next successful launch offer the same authorized user a one-time review with discard and expiry.
6. Handle feedback failures separately. Disable Report this error for feedback, outbox, diagnostic capture and logging failures. Do not report or log the same failing sink through itself. The local outbox stores only explicitly submitted feedback. An offline outage may affect all three apps simultaneously. Do not route submissions through mock business data.
7. Rerun the inventory, reconcile every previous hit, record justified remaining direct calls and remove obsolete registrations. Test Debug and Release independently. Retain a rollback switch for the new report action without disabling error handling or audit logs.

## 4. Concrete examples

WIP’s central IErrorService remains responsible for logging and IDialogService presentation. Adapt the existing Serilog sink at this boundary. This fragment uses structured fields and no raw exception.

~~~csharp
logger.Error("Failure {IncidentId} in operation {OperationId} of type {FailureClass}",
    incident.Id, incident.OperationId, incident.Kind);
~~~

Use this once inside the existing owner or sink. Do not call it in addition to an existing emission. For Waitlist identify how fallback changes source from live to cached before recording a safe trail entry. In Receiving record only the stage of the transaction and whether its outcome is known. Do not retry a business write from the report workflow. In WIP retain the stored procedure result status and distinguish ERP unavailability from a successful empty search.

Example of a private, reviewed payload for winui3_diagnostic.safe_context follows. Validate a strict allowlist, enum values, GUID formats, size and event count at the trusted boundary. Keep the incident ID when optional trail collection is off only if the user reviewed that reference. Deny unknown fields recursively. Never export raw log files.

~~~json
{"schema":1,"incidentId":"783ac79b-974c-4537-b61e-2eb481c94fec","route":"Queue","source":"Cache","cacheMinutes":12,"elapsedMs":904,"scalePercent":125}
~~~

Add a dedicated protected write routine for optional evidence and a durable upload state. Derive ticket ownership from the session. Require a confirmed ticket ID, verify app and owner, enforce one snapshot per ticket, expire by policy and make an identical retry safe. Treat a failed attachment separately from a successful ticket. Show “Report received. Details pending.” Never create a second report for an attachment retry.

## 5. Release checks

- Seed synthetic passwords, tokens, part IDs and customer names in nested exceptions, SQL parameters and UI fields. Verify absence in preview, trail, outbox, logs intended for export, board and GitHub output. Inspect binary attachments separately.
- Race two handlers and a dispatcher callback. Expect one terminal event, one dialog and a matching incident ID. Two distinct failures must remain distinct.
- Simulate disk full, locked log file, unauthorized storage, logger startup failure and disconnected MySQL. Verify bounded failure handling, no recursive prompts and no false acknowledgments.
- Exercise logout on a shared PC with pending reports. The new employee sees no previous trail, draft, screenshot or pending report. Reauthenticate the original employee to resume.
- Test crash marker expiry, normal exit, background cancellation, application restart, cache fallback, ambiguous commit response, concurrent review and a failed notification. Compare performance and log volume against baseline. Record evidence and residual risk for every application.

## Evidence procedure tests

The optional 003 SQL excerpt constructs a bounded snapshot in MySQL from typed values. Validate PageKey against registered host routes at submission. The trusted service calculates expiry from the original consent timestamp. Never extend expiry on retry. In a sandbox call the routine with a synthetic ticket, approved actor, cache source, nonnegative duration and future expiry. Verify first insert returns 1, identical retry returns 0, changed incident returns -3, wrong owner returns -4 and expired input returns -2. Confirm the original ticket is unchanged and the board projects no diagnostic values.

For C# test coverage, serialize the approved event DTO rather than the raw failure. Feed the real application error adapter a nested exception with a unique synthetic secret marker. Assert the marker never reaches the preview, persisted outbox, sanitized logs or SQL parameters. Include an unexpected property in the submitted diagnostic object and require the boundary to reject it. Record the ticket and incident IDs separately in test evidence.
