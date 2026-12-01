---
applyTo: "**/*.cs"
---

<!-- 
[DOC-META-START]
- File Name: csharp.instructions.md
- Description: C# development instructions covering latest language features, naming, formatting, nullable types, and ASP.NET Core patterns.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 30: # C# Development
  - Line 32: ## C# Instructions
  - Line 36: ## General Instructions (async void is for event handlers only, discard explicitly)
  - Line 50: ## Naming Conventions (field prefixes `_`/`s_`/`t_`, `[ObservableProperty]`, rename ripple)
  - Line 68: ## Formatting (file-scoped namespace rule, `.editorconfig` style)
  - Line 81: ## Project Setup and Structure
  - Line 89: ## Nullable Reference Types
  - Line 95: ## Data Access Patterns
  - Line 103: ## Authentication and Authorization
  - Line 111: ## Validation and Error Handling
  - Line 119: ## API Versioning and Documentation
  - Line 127: ## Logging and Monitoring
  - Line 135: ## Testing
  - Line 146: ## Performance Optimization
  - Line 154: ## Deployment and DevOps
- Critical Notes: Always use the latest C# (currently C# 14) and add XML doc comments to all public APIs.
[DOC-META-END]
-->

# C# Development

## C# Instructions
- Always use the latest version C#, currently C# 14 features.
- Write clear and concise comments for each function.

## General Instructions
- Make only high confidence suggestions when reviewing code changes.
- Write code with good maintainability practices, including comments on why certain design decisions were made.
- Handle edge cases and write clear exception handling.
- For libraries or external dependencies, mention their usage and purpose in comments.
- `async void` is correct only for an event handler: a method attached with `+=`, named in XAML
  markup, or overriding a framework event. Every other asynchronous method returns `Task` and ends
  with `Async`.
- A caller that cannot await, such as a constructor or a generated `partial void`, discards
  explicitly: `_ = DoWorkAsync();`. The method keeps its own `try`/`catch` so nothing escapes.
- A caller that can await does await. Do not discard from an `async Task` event handler.
- Renaming a `[RelayCommand]` target from `FooAsync` to `Foo` does not change the generated
  command name: the generator strips a trailing `Async`, so `FooCommand` is stable either way.

## Naming Conventions

- Follow PascalCase for component names, method names, and public members.
- Prefix interface names with "I" (e.g., IUserService).
- A private instance field is `_` followed by camelCase: `_receivingService`, `_isBusy`.
- A private static field is `s_` followed by camelCase: `s_navRoutes`, `s_defaultBrush`.
- A thread-static field is `t_` followed by camelCase.
- A `const` is PascalCase, with no prefix. `const` is not a field, so `s_` does not apply.
- A local variable and a parameter stay plain camelCase, with no prefix.
- A public, protected, or internal member keeps PascalCase and takes no prefix.
- An `[ObservableProperty]` backing field is `_camelCase`. The CommunityToolkit.Mvvm generator
  strips the leading underscore and capitalises the first letter, so `_preferredServer` generates
  the public property `PreferredServer`.
- A private static field referenced from a sibling file of the same partial class is renamed in
  every file of that class in the same change.
- A test that reaches a private field by name uses reflection, so a rename updates the string in
  `GetField("...")` too.

## Formatting

- Apply code-formatting style defined in `.editorconfig`.
- A file declares its namespace with the file-scoped form, `namespace My.Name.Space;`. Two namespace
  blocks in one file is the only exception, and it says why in a comment.
- Prefer single-line using directives, placed above the namespace declaration or directly below it,
  matching the file's existing order.
- Insert a newline before the opening curly brace of any code block (e.g., after `if`, `for`, `while`, `foreach`, `using`, `try`, etc.).
- Ensure that the final return statement of a method is on its own line.
- Use pattern matching and switch expressions wherever possible.
- Use `nameof` instead of string literals when referring to member names.
- Ensure that XML doc comments are created for any public APIs. When applicable, include `<example>` and `<code>` documentation in the comments.

## Project Setup and Structure

- Guide users through creating a new .NET project with the appropriate templates.
- Explain the purpose of each generated file and folder to build understanding of the project structure.
- Demonstrate how to organize code using feature folders or domain-driven design principles.
- Show proper separation of concerns with models, services, and data access layers.
- Explain the Program.cs and configuration system in ASP.NET Core 10 including environment-specific settings.

## Nullable Reference Types

- Declare variables non-nullable, and check for `null` at entry points.
- Always use `is null` or `is not null` instead of `== null` or `!= null`.
- Trust the C# null annotations and don't add null checks when the type system says a value cannot be null.

## Data Access Patterns

- Guide the implementation of a data access layer using Entity Framework Core.
- Explain different options (SQL Server, SQLite, In-Memory) for development and production.
- Demonstrate repository pattern implementation and when it's beneficial.
- Show how to implement database migrations and data seeding.
- Explain efficient query patterns to avoid common performance issues.

## Authentication and Authorization

- Guide users through implementing authentication using JWT Bearer tokens.
- Explain OAuth 2.0 and OpenID Connect concepts as they relate to ASP.NET Core.
- Show how to implement role-based and policy-based authorization.
- Demonstrate integration with Microsoft Entra ID (formerly Azure AD).
- Explain how to secure both controller-based and Minimal APIs consistently.

## Validation and Error Handling

- Guide the implementation of model validation using data annotations and FluentValidation.
- Explain the validation pipeline and how to customize validation responses.
- Demonstrate a global exception handling strategy using middleware.
- Show how to create consistent error responses across the API.
- Explain problem details (RFC 7807) implementation for standardized error responses.

## API Versioning and Documentation

- Guide users through implementing and explaining API versioning strategies.
- Demonstrate Swagger/OpenAPI implementation with proper documentation.
- Show how to document endpoints, parameters, responses, and authentication.
- Explain versioning in both controller-based and Minimal APIs.
- Guide users on creating meaningful API documentation that helps consumers.

## Logging and Monitoring

- Guide the implementation of structured logging using Serilog or other providers.
- Explain the logging levels and when to use each.
- Demonstrate integration with Application Insights for telemetry collection.
- Show how to implement custom telemetry and correlation IDs for request tracking.
- Explain how to monitor API performance, errors, and usage patterns.

## Testing

- Always include test cases for critical paths of the application.
- Guide users through creating unit tests.
- Do not emit "Act", "Arrange" or "Assert" comments.
- Copy existing style in nearby files for test method names and capitalization.
- Explain integration testing approaches for API endpoints.
- Demonstrate how to mock dependencies for effective testing.
- Show how to test authentication and authorization logic.
- Explain test-driven development principles as applied to API development.

## Performance Optimization

- Guide users on implementing caching strategies (in-memory, distributed, response caching).
- Explain asynchronous programming patterns and why they matter for API performance.
- Demonstrate pagination, filtering, and sorting for large data sets.
- Show how to implement compression and other performance optimizations.
- Explain how to measure and benchmark API performance.

## Deployment and DevOps

- Guide users through containerizing their API using .NET's built-in container support (`dotnet publish --os linux --arch x64 -p:PublishProfile=DefaultContainer`).
- Explain the differences between manual Dockerfile creation and .NET's container publishing features.
- Explain CI/CD pipelines for NET applications.
- Demonstrate deployment to Azure App Service, Azure Container Apps, or other hosting options.
- Show how to implement health checks and readiness probes.
- Explain environment-specific configurations for different deployment stages.
