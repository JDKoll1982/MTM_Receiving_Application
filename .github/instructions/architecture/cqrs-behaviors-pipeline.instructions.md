---
description: 'CQRS rules for this repository: MediatR handler shape, FluentValidation placement, pipeline behavior order, and where registration lives.'
applyTo: 'Module_Core/Behaviors/**/*.cs,Infrastructure/DependencyInjection/**/*Cqrs*.cs,Module_*/Services/**/*.cs,Module_*/Handlers/**/*.cs,Module_*/Validators/**/*.cs'
---

<!-- 
[DOC-META-START]
- File Name: cqrs-behaviors-pipeline.instructions.md
- Description: CQRS rules for this repository — MediatR handler shape, FluentValidation placement, pipeline behavior order, and where registration lives.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 20: # CQRS Behaviors And Pipeline
  - Line 26: ## Handler Shape
  - Line 35: ## Pipeline Behaviors
  - Line 46: ## Validation
  - Line 51: ## Registration
  - Line 57: ## Rules
  - Line 62: ## Examples
- Critical Notes: Behavior registration order matters — validation should fail early and logging keeps enough context. Handlers return Model_Dao_Result, never throw for expected failures.
[DOC-META-END]
-->

# CQRS Behaviors And Pipeline

Use this file when adding a command, query, handler, validator, or pipeline behavior.

CQRS is live but not universal: `Module_Volvo` has handlers, most modules still go
ViewModel -> Service -> DAO. Do not convert a module to CQRS unless the task asks for it.

## Handler Shape

- A command or query is a `record` implementing `IRequest<Model_Dao_Result<T>>` (or
  `IRequest<Model_Dao_Result>` for a write with no payload).
- A handler implements `IRequestHandler<TRequest, TResponse>` and returns
  `Model_Dao_Result` / `Model_Dao_Result<T>`. Do not throw for an expected database failure.
- `Handle` is the one async method that does **not** end in `Async` - MediatR's interface dictates
  the name.
- Handlers own orchestration, not business rules that belong in a service.

## Pipeline Behaviors

Three behaviors run for every handler, registered in `CqrsInfrastructureExtensions.cs`:

| Behavior | Responsibility |
| --- | --- |
| `ValidationBehavior` | Runs FluentValidation validators before the handler; throws `ValidationException` on failure |
| `LoggingBehavior` | Logs request start and elapsed time with a correlation id |
| `AuditBehavior` | Logs user and machine context |

Order matters: validation first so a rejected request never reaches logging's completion path, then
audit, then logging wraps the handler.

## Validation

- One validator per command or query, in `Module_*/Validators/`.
- Validators hold input-shape rules only. Cross-entity decisions belong in the handler.
- A validator is unit-tested.

## Registration

- Handler, validator, and behavior registration lives in
  `Infrastructure/DependencyInjection/CqrsInfrastructureExtensions.cs` and
  `ModuleServicesExtensions.cs`. Never register app services in `App.xaml.cs`.
- A new behavior must be added to the registration chain in the same change that introduces it.

## Rules

- Keep business decisions in handlers or services, not in generic behaviors.
- Keep behaviors focused on one cross-cutting responsibility.
- Validate how a new behavior interacts with logging, validation, and audit flow.

## Examples

Worked command / query / handler / validator / view-model examples live in the
`cqrs-handler-authoring` skill, at `references/cqrs-how-to.md`.