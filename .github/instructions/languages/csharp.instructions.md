---
applyTo: "**/*.cs"
description: "C# conventions for this WinUI 3 solution: language level, async rules, field and command naming, formatting, nullability, and how much to comment."
---

<!-- 
[DOC-META-START]
- File Name: csharp.instructions.md
- Description: C# conventions for this WinUI 3 solution — language level, async rules, field and command naming, formatting, nullability, and comment policy.
- Last Updated: 2026-12-13
- Quick TOC:
  - Line 25: # C# Development
  - Line 27: ## C# Instructions
  - Line 32: ## General Instructions (async void is for event handlers only, discard explicitly)
  - Line 46: ## Naming Conventions (field prefixes `_`/`s_`/`t_`, `[ObservableProperty]`, rename ripple)
  - Line 64: ## Formatting (file-scoped namespace rule, `.editorconfig` style)
  - Line 77: ## Nullable Reference Types
  - Line 83: ## Data Access
  - Line 89: ## Related Files
- Critical Notes: C# 14 on .NET 10; `[ObservableProperty]` goes on partial properties, never on fields. Be sparing with comments — the repo standard is self-explanatory code, with XML docs only on public service and DAO contracts.
[DOC-META-END]
-->

# C# Development

## C# Instructions
- Always use the latest version C#, currently C# 14 features.
- Be sparing with comments. Follow
  `.github/instructions/quality/self-explanatory-code-commenting.instructions.md`: comment WHY, not
  WHAT, and never restate the code. Add XML doc comments only to public service interfaces and DAOs,
  where an external caller needs the contract.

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
- `[ObservableProperty]` belongs on a **partial property**, not on a field:

  ```csharp
  [ObservableProperty]
  public partial string Title { get; set; } = "Batch Edit";
  ```

  A field-based `[ObservableProperty]` raises `MVVMTK0045` in this WinUI project, because the generated
  code is not AOT compatible across the WinRT boundary. An initializer **is** allowed on the partial
  property and the generator moves it into the constructor, so defaults stay beside the declaration.
  The public surface is unchanged: the generated property has the same name either way.
- An `OnXChanged` / `OnXChanging` hook repeats the property type **exactly**, nullability included: a
  `T?` parameter on a non-nullable property is `CS8826`, because the generator declares the hook from
  the property type verbatim.
- After the conversion a constructor assignment runs the hooks, where a field assignment did not. Gate
  a hook that starts async work or resets state behind an `_isInitialising` flag cleared at the end of
  the constructor.
- A view model never re-declares `StatusMessage`, `Title`, `IsBusy`, `StatusSeverity` or
  `IsStatusOpen`; `ViewModel_Shared_Base` owns them. A duplicate hides the base property (`CS0108`) and
  breaks the inherited `ShowStatus(...)`. Seed the initial value in the constructor instead.
- A collection expression that lands in WinRT-generated code must have a concrete target type. Prefer
  `(string[])["a", "b"]` or a `List<T>`; a bare `[...]` against an interface such as `IEnumerable<T>`
  raises `CsWinRT1032`.

## Naming Conventions

- Follow PascalCase for component names, method names, and public members.
- Prefix interface names with "I" (e.g., IUserService).
- A private instance field is `_` followed by camelCase: `_receivingService`, `_isBusy`.
- An `[ObservableProperty]` member is a **partial property**, so it is PascalCase with no prefix:
  `public partial bool IsBusy { get; set; } = true;`. The `_camelCase` rule describes real fields only;
  it is what a property must not look like.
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
- Add XML doc comments to public service interfaces and DAOs, where an external caller needs the
  contract. Internal helpers do not need them.

## Nullable Reference Types

- Declare variables non-nullable, and check for `null` at entry points.
- Always use `is null` or `is not null` instead of `== null` or `!= null`.
- Trust the C# null annotations and don't add null checks when the type system says a value cannot be null.

## Data Access

- DAO rules live in `architecture/dao-pattern.instructions.md`.
- MySQL writes go through stored procedures only; never build raw MySQL SQL strings in C#.
- Infor Visual SQL Server is read only.
- Return `Model_Dao_Result` / `Model_Dao_Result<T>` for expected failures instead of throwing.

## Related Files

- MVVM layering and code-behind boundaries: `architecture/mvvm-pattern.instructions.md`
- DAO contract: `architecture/dao-pattern.instructions.md`
- Error flow: `architecture/error-handling.instructions.md`
- Comment policy: `quality/self-explanatory-code-commenting.instructions.md`
- Test naming and fixtures: `testing/testing-strategy.instructions.md`
