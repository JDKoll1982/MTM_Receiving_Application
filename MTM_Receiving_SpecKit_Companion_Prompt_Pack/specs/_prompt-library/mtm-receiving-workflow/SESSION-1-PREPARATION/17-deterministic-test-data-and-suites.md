# Feature input: Deterministic test values, synthetic fixtures, and suite reset model

Read `../00-SHARED-CONTEXT.md` and all completed workflow documents. This feature depends on the full clone and protected baseline.

## Outcome
Create one authoritative inventory of all test values and records so Session 2 can execute workflows without inventing values or rediscovering prerequisites.

## Requirements

1. Inspect the cloned test database, table/procedure definitions, workflow source traces, and each `Workflow.md`.
2. Use the agreed combined strategy: cloned records for safe read-only lookup/search/filter scenarios; dedicated synthetic records for workflows that create, update, delete, reconcile, or otherwise mutate data. Never randomly select production-derived rows for destructive demonstrations.
3. Prefix synthetic records with `TEST-` in accordance with repository conventions. Use deterministic IDs and a run-ID rule only where uniqueness requires it. Respect real field lengths and validators.
4. Record each value's purpose, exact field/value or opaque record locator, source type, table/relationship, dependencies, workflow IDs, reuse/mutation behavior, cleanup, and expected final state.
5. Derive values from validators, schema constraints, stored procedures, and code. Do not invent part numbers, locations, vendor IDs, operation codes, user roles, or other domain identifiers.
6. Define approved fixture creation/cleanup using the repository's supported stored procedures or safe test-data mechanisms. Any SQL setup must explicitly target only the test schema and be reviewed before execution.
7. Define suites and dependencies. Restore the protected baseline between suites and again at the end of Session 2. Split suites where a workflow's mutation could contaminate a later workflow.
8. Create `Test-Run-Values.md` and `Test-Run-Values.json`, using `../templates/Test-Run-Values.schema.json` or a better documented schema. Validate syntax and Markdown/JSON consistency.
9. Map every workflow ID to exactly one suite, required values, prerequisites, execution order, reset boundary, expected UI result, and expected database result.
10. Never put production dumps, secrets, or sensitive record values in the inventory. Reference production-derived clone rows using opaque identifiers and retrieval instructions only.

## Acceptance

Every workflow has deterministic prerequisites/values or an explicit blocker. Suite reset instructions are reproducible. Both inventory formats agree and pass validation.
