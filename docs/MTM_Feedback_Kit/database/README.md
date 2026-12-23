# One server, one shared feedback database

The DBA owns this directory once across all repositories. Designate a canonical deployment copy and record the revision in each consumer. Every production app uses the existing MTM MySQL endpoint and exactly one new schema, **mtm_feedback**. App codes are WAITLIST, RECEIVING and WIP. Never provision a schema per app. No feedback writes to application, ERP, cache or mock databases. The optional mtm_feedback_test schema is a disposable validation target only.

## Runbook

1. From a DBA session verify the endpoint against approved environment configuration. Run the read-only preflight below. Verify strict SQL mode, InnoDB, routine privileges, backups and absence of the new schema. WIP documentation identifies MySQL 8.0.46. The starter uses a 5.7.24-compatible subset by design. Confirm the actual version locally.
2. For sandbox testing run the renderer from the kit root. Use a test account restricted to mtm_feedback_test. Run the rendered SQL in a stop-on-error client, then 002-smoke.test.sql on the same server. Expect nine passed values of 1 and a personal list. Preserve the log without secrets. Do not run with --force. On partial failure stop, inventory created objects and reconcile with the DBA. Never rerun the bootstrap over existing data.
3. Before deployment, finish the authorization boundary, transition rules, read APIs, attachment policy and features selected in the checklist. The SQL is a starting migration for review. Run 001-bootstrap.sql once only in an approved deployment session with a stable, least-privileged definer. DELIMITER is a client directive. A migration runner must send each complete routine definition as one command. Do not disable server protections to install a function.
4. Record schema version and checksums in your deployment ledger. Issue new numbered forward migrations for later changes. Existing deployments require a contract check, never a second bootstrap. Use dedicated connections in autocommit mode without an outer transaction. Submit and review own their transactions.
5. Smoke-test each client against the sandbox with the same application build configuration except for the feedback target and synthetic identities. Verify application and ERP schemas show no changes. For rollback disable the entry point and queue sender, preserve protected pending requests, revert the client and retain submitted records. Restore to an isolated target to investigate any data issue.

~~~sql
SELECT VERSION(), @@hostname, @@port, @@sql_mode;
SELECT schema_name FROM information_schema.schemata
WHERE schema_name IN ('mtm_feedback','mtm_feedback_test');
~~~

Render a test-only copy with Python 3 from the extracted kit directory.

~~~powershell
python .github/skills/mtm-feedback-center/scripts/render_test.py
~~~

## Authorization and data handling

The procedures accept actor, reviewer and app arguments. They cannot authenticate a desktop user. Keep those calls behind a trusted service that authenticates the session, derives identity and app membership, authorizes each ticket and verifies state transitions. If local rules mandate direct MySQL, implement equivalent server-side identity mapping with distinct authenticated principals and scoped wrappers before enabling it. A shared desktop login plus a caller-supplied username is unsafe. Never ship the service or DBA secret. Example grants for pre-existing backend accounts follow. Replace host/account placeholders after review.

~~~sql
GRANT EXECUTE ON PROCEDURE mtm_feedback.winui3_ticket_Submit TO 'feedback_api'@'service-host';
GRANT EXECUTE ON PROCEDURE mtm_feedback.winui3_ticket_ListMine TO 'feedback_api'@'service-host';
GRANT EXECUTE ON PROCEDURE mtm_feedback.winui3_ticket_Review TO 'feedback_reviewer'@'service-host';
~~~

Grant no direct table access to clients. Views are internal to read procedures. Publish only reviewed summaries. Diagnostic retention, access auditing and deletion require an approved policy. Use UTC throughout. A retry reuses the original immutable payload including build and page. The submission routine returns the same ticket for an exact retry. It deliberately rejects reuse with changed contents. Normalize inputs and validate lengths before calling. Use lower-case GUIDs. Keep SQL errors internal and return the procedure outputs. Status -1 is generic and does not by itself prove a transient outage.

## Starter boundaries

The base SQL implements private submission, latest personal updates (100 rows), revision-checked review, an aggregate view, a moderated board view, vote uniqueness and diagnostic storage structure. It does not implement the whole product. Add read procedures for a paged inbox, board, history and authorized detail before wiring those screens. Add atomic procedures for moderation, voting, replies and attachments. Review currently checks kind and revision. Enforce allowed transitions and role scope in the trusted boundary. Do not expose review directly.
