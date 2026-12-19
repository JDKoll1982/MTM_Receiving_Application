# Architecture investigation playbook

## Evidence standard

Every architecture statement must cite a concrete repository path and symbol (class, method, SQL object, configuration key, or project). Include line ranges when practical. A folder name or class name alone is not proof of runtime behavior.

## Search targets

Search case-insensitively for terms such as:

```text
Mock
Module_Mock
Mock.Service
Infor
VISUAL
Cache
Snapshot
Fallback
Offline
Retry
Timeout
StoredProcedure
CommandType.StoredProcedure
CALL
CREATE PROCEDURE
CREATE VIEW
CREATE FUNCTION
CREATE TABLE
```

Also inspect project references and DI registrations; names alone miss indirect registration and generated code.

## Required call graph

Document the actual flow:

```text
Receiving UI / workflow
  -> application service or view-model command
  -> Infor abstraction / adapter
  -> live Infor call OR fallback decision
  -> mock client / service endpoint
  -> database access layer
  -> MySQL table / procedure / view / function
  -> response DTO mapping
  -> caller
```

Replace this conceptual diagram with actual symbols and branch conditions. If the fallback decision occurs in a different layer, show that instead.

## Questions to answer

- Is fallback automatic, explicitly selected, or feature-flagged?
- Is the cache a response cache, domain snapshot, or both?
- Does a cache hit require exact request equivalence?
- How is freshness measured?
- Is stale data returned, and under what conditions?
- Is the fallback read-only?
- Does mock service availability affect the live path?
- What happens when the cache contains partial data?
- How are errors surfaced and logged?
- Are refreshes serialized or concurrent?
- Is there a cache invalidation mechanism?
- Does the mock service share a database with the application?
- How are schema versions and initial data managed?

Do not fill unanswered questions with assumptions.
