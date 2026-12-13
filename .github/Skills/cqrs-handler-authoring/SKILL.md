---
name: cqrs-handler-authoring
description: 'Write a MediatR command, query, handler, or FluentValidation validator in this repository. Use when asked to add a CQRS handler, convert a service method to a command or query, register a pipeline behavior, or see working examples of the pattern. Keywords: CQRS, MediatR, handler, command, query, IRequest, FluentValidation, validator, pipeline behavior, Model_Dao_Result.'
license: MIT
---

# CQRS Handler Authoring

The rules live in
[`architecture/cqrs-behaviors-pipeline.instructions.md`](../../instructions/architecture/cqrs-behaviors-pipeline.instructions.md).
This skill carries the worked examples.

## Read the reference

[cqrs-how-to.md](./references/cqrs-how-to.md) has the full walkthrough: a query, its handler, a
command, a validator, the view-model call site, and the logging output each behavior produces.

## Workflow

1. Read the rules file above for the handler shape and the behavior order.
2. Check whether the target module already has handlers. If it does not and the task does not ask
   for CQRS, leave the existing Service path alone.
3. Create the request record, handler, and validator together — a command without a validator is an
   unfinished change.
4. Register handler and validator in `Infrastructure/DependencyInjection/CqrsInfrastructureExtensions.cs`.
5. Unit-test the validator and, for interface-only dependencies, the handler.

## Guardrails

- Return `Model_Dao_Result` / `Model_Dao_Result<T>`; do not throw for expected failures.
- `Handle` keeps its name; every other async method ends in `Async`.
- Do not register services in `App.xaml.cs`.
- Package versions in the reference are current as of 2026-12-04: MediatR 14.1.0,
  FluentValidation 12.2.0, Serilog 4.4.0.
