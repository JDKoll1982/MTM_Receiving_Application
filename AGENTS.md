---
description: "Entry point for coding agents working in this repository: where the rules live, and the handful that must not be broken."
---

<!-- 
[DOC-META-START]
- File Name: AGENTS.md
- Description: Entry point for coding agents: where the repository rules live, plus the non-negotiable rules stated inline.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 14: # MTM Receiving Application
  - Line 18: ## Where The Rules Live
  - Line 28: ## Non-Negotiables
  - Line 40: ## Commands
- Critical Notes: .github/copilot-instructions.md is the source of truth; this file only orients and states the rules that must never be missed.
[DOC-META-END]
-->

# MTM Receiving Application

WinUI 3 (Windows App SDK) desktop application on .NET 10 / C# 14, MVVM via
CommunityToolkit.Mvvm, MySQL for reads and writes (8.0-compatible; the server on this machine reports
26.10.0), Infor Visual SQL Server read-only,
xUnit + FluentAssertions for tests.

## Where The Rules Live

Read in this order; stop as soon as you have what the task needs.

1. `.github/copilot-instructions.md` — the repository source of truth. Everything below that is not
   repeated there lives in it.
2. `.github/README.md` — map of the customization surfaces.
3. The single matching file under `.github/instructions/` for the files you are about to touch.
4. `.github/Skills/` — when a task matches a skill description (CQRS handlers, Serena, WinApp UI
   automation, LabelView parsing, spec-kit flows).

## Non-Negotiables

These are repeated here because breaking one is expensive to detect later. The full text, and the
reason for each, is in `.github/copilot-instructions.md`.

- Keep the flow View -> ViewModel -> Service -> DAO -> Database. A view model never calls a `Dao_*`
  or `Helper_Database_*` type.
- Use `x:Bind`. Do not add runtime `{Binding}`.
- Business logic stays out of `.xaml.cs`.
- DAOs are instance based and return `Model_Dao_Result` / `Model_Dao_Result<T>` for expected failures.
- MySQL writes go through stored procedures. No raw MySQL SQL in C#.
- Infor Visual SQL Server is read only. Never INSERT/UPDATE/DELETE there.
- Task-returning methods end with `Async` (MediatR's `Handle` is the exception).
- A view model method is never `async void`.
- Observable state is an `[ObservableProperty]` partial property, never a field: the field form raises
  `MVVMTK0045` in this WinUI project because the generated code is not AOT compatible across WinRT.
- Every file you open must leave the Problems panel clean for its own findings, task-related or not.
  SonarQube for IDE and the WinUI generators report as you read a file; those findings are part of the
  file's work.
- Ask before changing schema or stored procedures, adding a NuGet package, or rewiring the DI host.

## Commands

```powershell
dotnet build MTM_Receiving_Application.slnx                       # app + deployment; tests are NOT in the solution
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
```

`MTM_Receiving_Application.slnx` contains the application and `MTM_Database_Deployment` only.
Building or testing the solution therefore says nothing about the test project — use the test
project path when the change can affect tests.