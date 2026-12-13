---
description: 'Testing strategy for MTM Receiving Application covering unit-vs-integration decisions, naming, fixtures, and validation expectations.'
applyTo: 'MTM_Receiving_Application.Tests/**/*.cs,**/*Tests.cs'
---

<!-- 
[DOC-META-START]
- File Name: testing-strategy.instructions.md
- Description: Testing strategy for MTM Receiving Application covering unit-vs-integration decisions, naming, fixtures, and validation expectations.
- Last Updated: 2026-12-13
- Quick TOC:
  - Line 21: # MTM Testing Strategy
  - Line 25-41: ## Core Rules
  - Line 42-50: ## Decision Guide
  - Line 51-57: ## Repository Patterns
  - Line 59-73: ## Practice Database
  - Line 75-77: ## Validation
- Critical Notes: Use xUnit with FluentAssertions; integration tests use IAsyncLifetime and prefix disposable data with TEST-; test names need three underscore parts.
[DOC-META-END]
-->

# MTM Testing Strategy

Use this file for test-writing work in the repository.

## Core Rules

- Prefer xUnit with FluentAssertions.
- Use unit tests when dependencies can be mocked cleanly.
- Use integration tests for DAOs, concrete database interactions, and behavior that depends on real
  infrastructure wiring.
- Keep tests narrow and behavior-based. Do not write one oversized test per class.
- Use method names in the form `MethodName_ShouldResult_WhenCondition`. Three underscore-separated
  parts are mandatory — the convention scanner reports a two-part name as `naming.test-method`.
- Two alternative third parts are accepted when a condition is not the honest description:
  - Scope form: `Sanitize_ShouldNormalizeTwoSegmentLayouts_ForEachTwoSegmentLocation`
  - Theory form: `TryEvaluate_ShouldApplyStandardPrecedence_ForEachExpression`
- Read the arrange block before naming a test. Never invent a `_When…` suffix; a guessed condition
  misdescribes the test, and the scanner cannot tell the difference.
- Never use the `MethodName_Scenario_ExpectedBehavior` order — the result belongs in the middle.
- Do not add Arrange/Act/Assert comments unless a test is unusually hard to follow.

## Decision Guide

- Validator only: unit test
- ViewModel with mockable service or mediator boundary: unit test
- Handler with interface-only dependencies: unit test
- DAO or stored-procedure integration: integration test
- UI workflow requiring real XAML or windowing: prefer focused UI or integration coverage only when
  needed

## Repository Patterns

- Use `IAsyncLifetime` for integration setup and cleanup.
- Prefix disposable database test data with `TEST-`.
- Mock dependencies at service boundaries instead of mocking domain logic.
- Validate failure paths, not only success paths.

## Practice Database

Database tests read `MTM_TEST_MYSQL_CONNECTION_STRING` (falling back to `MTM_MYSQL_CONNECTION_STRING`)
and skip when it is unset, so a machine without a server stays green. To run them:

```powershell
$env:MTM_TEST_MYSQL_CONNECTION_STRING = pwsh -NoProfile -File tools/practice-database/Start-Practice-Database.ps1 -Quiet
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
```

The script starts a MySQL 8.0 container on 127.0.0.1:3307 (a real local server on 3306 is left alone),
deploys `Database/Database_Deployment/Sql_Files` into `mtm_practice` in dependency order with foreign key
checks off, and prints the connection string. Stored-procedure tests deploy their own scratch schema; the
`mtm_practice` database exists for `ShippedSchemaDriftGuardTests`, which compares it against the shipped
tree. Re-running the script is safe. `docker rm -f mtm-mysql8` stops it.

## Validation

- Run the narrowest matching test filter first.
- Only widen to module or suite-level execution after the focused slice passes.