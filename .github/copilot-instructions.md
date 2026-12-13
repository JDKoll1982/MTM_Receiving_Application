<!-- 
[DOC-META-START]
- File Name: copilot-instructions.md
- Description: Repository-wide source of truth for coding agents: MVVM/DAO/DB rules, workflow, module map, build/test commands.
- Last Updated: 2026-12-19
- Quick TOC:
  - Line 31-33: # MTM Receiving Application Instructions
  - Line 35-40: ## Reply Style
  - Line 42-47: ## Directive Priority
  - Line 49-60: ## Read Order
  - Line 62-76: ## Non-Negotiables
  - Line 78-100: ## Convention Guardrails
  - Line 102-109: ## Major Assumptions
  - Line 111-118: ## Required Workflow
  - Line 120-136: ## Problems Panel
  - Line 138-144: ## Ask User Before
  - Line 146-150: ## Validation
  - Line 152-156: ## Key Architecture Rules
  - Line 158-165: ## Database Rules
  - Line 167-178: ## Testing Rules
  - Line 180-194: ## Module Map
  - Line 196-205: ## Quick Debug Checklist
  - Line 207-209: ## Docs Maintenance
  - Line 211-218: ## Build/Test Commands
  - Line 220-223: ## Environment Notes
  - Line 225-235: ## Azure Notes
- Critical Notes: Non-negotiable rules apply to all modules; nine convention rules are guarded by ConventionGuardTests; every file you open must have its Problems findings cleared, task-related or not.
[DOC-META-END]
-->

# MTM Receiving Application Instructions

Repository-wide source of truth for coding agents.

## Reply Style

- Default to code-only or bullets unless the user asks for explanation.
- Keep replies short and direct.
- Be sparing with comments in code. Comment WHY, not WHAT; add XML docs only to public service
  interfaces and DAOs.

## Directive Priority

1. An explicit instruction from the user wins over any rule below.
2. When a fact is version-dependent, time-sensitive, or about external library behaviour, check it
   with a tool rather than answering from memory.
3. Everything else in this file is subordinate to those two.

## Read Order

1. README.md
2. .github/README.md
3. This file
4. Only the smallest matching file under .github/instructions/

Portable conventions — language rules, testing strategy, documentation style, review and security
guidance — are **not** in this repository. They live at user scope, in
`%USERPROFILE%\.copilot\instructions\`, named `{Platform}_{Convention}` and loaded automatically in
every repository. `conventions-manifest.json` beside that folder records what came from where. What
stays under `.github/instructions/` is facts: this module map, this schema, this design system.

## Non-Negotiables

- Keep MVVM flow: View -> ViewModel -> Service -> DAO -> Database.
- No ViewModel direct calls to Dao_* or Helper_Database_*.
- Use x:Bind in XAML. Do not add runtime {Binding}.
- Keep business logic out of .xaml.cs.
- DAOs are instance-based and return Model_Dao_Result / Model_Dao_Result<T> for expected failures.
- MySQL writes must use stored procedures. No raw MySQL SQL in C#.
- Infor Visual SQL Server is read-only. Never INSERT/UPDATE/DELETE there.
- Async methods end with Async.
- Observable state is an `[ObservableProperty]` partial property (PascalCase), never a field; the field
  form raises `MVVMTK0045` in this WinUI project.
- A collection expression assigned to `IEnumerable<T>`, `IReadOnlyCollection<T>` or `IReadOnlyList<T>`
  carries an array cast — `(string[])[a, b]` — because a bare `[...]` raises `CsWinRT1032`.
- For full ObservableCollection rebuilds, replace collection instance instead of Clear()+Add loop.

## Convention Guardrails

Nine rules are enforced by `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs`,
so breaking one fails `dotnet test` with the offending file and line. Before writing markup, C#, or a
test, follow these:

- **Text size names a ramp rung**, never a number: `FontSize="{StaticResource FontSizeBody}"`. Home:
  `Module_Core/Themes/TypeRamp.xaml`.
- **Spacing comes from one ladder**: `0, 4, 8, 12, 16, 24, 32, 40, 48`. 20 and 28 are off-scale. Home:
  `Module_Core/Themes/Spacing.xaml`.
- **A colour is a theme resource or a palette rung** — never `#RRGGBB` in a page. Homes:
  `OverlayScrims.xaml` (ThemeResource), `ChartPalette.xaml` and `LabelArtworkPalette.xaml`
  (StaticResource).
- **Namespaces are file-scoped**: `namespace X.Y.Z;`.
- **Private static fields are `s_camelCase`; private instance fields are `_camelCase`.**
- **Test names have three underscore parts**: `Method_ShouldResult_WhenCondition`. Never invent a
  `_When…` condition — read the arrange block, or use a scope form such as `_ForEachExpression`.
- **Task-returning methods end with `Async`**, except MediatR's `Handle`.
- **A view model method is never `async void`.**

Do not "fix" a rule recorded as an accepted deviation in
`docs/development/Application-Conventions.md`, and do not remove one of those entries. Full detail
per rule: `docs/development/Application-Conventions.md`.

## Major Assumptions

Pause and ask via chat approval flow when a major assumption is needed, including:

- choosing among valid architecture paths
- inferring missing contracts/SPs
- cross-module ownership decisions
- scope changes not stated by user

## Required Workflow

1. Read minimal relevant instructions.
2. Inspect owning code path before edits.
3. Clear the Problems panel for every file you open, not only the files you change. See below.
4. Make smallest grounded change.
5. Run narrowest useful validation.
6. Update active docs/metadata if code change invalidates them.

## Problems Panel

SonarQube for IDE (connected mode) and the WinUI source generators report into Problems as soon as a
file is opened. **Those findings are part of the file's work, even when they have nothing to do with
the task.** Opening a file is what puts them in front of you; leaving them there is a decision to keep
broken code.

- Fix every error and warning the file reports before you move on, including ones that were there
  before your change. A file you opened must be left with an empty Problems list for its own entries.
- The usual offenders in this repository are `MVVMTK0045` (`[ObservableProperty]` on a field instead of
  a partial property), `CsWinRT1030`/`CsWinRT1032` (a generic collection crossing generated WinRT
  marshalling; type the collection concretely), and SonarQube's `S2325`, `S4487` and `S1186`.
- A finding that is genuinely wrong for this codebase is recorded in
  `docs/development/Application-Conventions.md` under "Known false findings" or "SonarQube false
  findings", and marked false positive on the server. It is never left unexplained.
- When a fix would change behaviour or scope beyond the request, stop and report it instead of leaving
  the warning silent: say which file, which rule, and what the fix would touch.

## Ask User Before

- adding NuGet packages
- changing schema or stored procedures
- changing base classes / app host DI wiring
- adding third-party dependencies
- broad architectural changes outside task scope

## Validation

- Prefer narrow checks over full solution runs.
- Use focused tests/build for changed slice.
- For docs-only changes, verify paths/links/consistency.

## Key Architecture Rules

- Services hold business logic.
- DI registration belongs in Infrastructure/DependencyInjection/*.
- Do not register app services directly in App.xaml.cs.

## Database Rules

- MySQL: stored procedures only.
- SQL Server (Infor Visual): read-only.
- Never write raw MySQL SQL in C#.
- Use the VS Code extension `cweijan.vscode-mysql-client2` for MySQL read/write validation against `mtm_receiving_application_test` before or during MySQL-related code changes.
- Keep SQL files in `Database/` as source-of-truth artifacts; use extension queries for immediate validation and safe iteration.
- Run extension-side tests with a non-destructive pattern: target the test schema explicitly and clean up any temporary rows/tables created during validation.

## Testing Rules

- FluentValidation validators -> unit tests.
- ViewModel with IMediator only -> unit tests.
- ViewModel with concrete services -> integration tests.
- Handler with concrete DAOs -> integration tests.
- Handler with interfaces only -> unit tests.
- DAO -> integration tests.
- Use FluentAssertions.
- Naming: MethodName_ShouldResult_WhenCondition.
- Integration tests use IAsyncLifetime.
- Prefix test data with TEST-.

## Module Map

- Module_Core: shared infra/helpers/base services.
- Module_Shared: shared views/viewmodels/models.
- Module_Receiving: receiving workflow + labels.
- Module_LabelPrinting: prints labels from the app's own layouts (one sub-module per label under
  `Labels/`), so a label no longer needs LABELVIEW.
- Module_Reconciliation: Receiving Validator — one-day location reconciliation against Infor Visual transfers.
- Module_Dunnage: dunnage workflow.
- Module_Reporting: reporting.
- Module_Reprint: label reprint.
- Module_Scanner: barcode scanning.
- Module_ShipRec_Tools: shipping/receiving utilities.
- Module_Settings.*: settings UI + settings core.
- Module_Volvo: Volvo features.

## Quick Debug Checklist

- DI registration exists.
- ViewModel is partial and inherits ViewModel_Shared_Base.
- XAML uses x:Bind.
- No ViewModel -> DAO calls.
- DAO returns Model_Dao_Result patterns.
- MySQL uses stored procedures.
- No SQL Server writes.
- Async naming and error handling are present.

## Docs Maintenance

If code changes invalidate source-of-truth docs, update matching files under .github/, specs/, or docs/.

## Build/Test Commands

- dotnet build MTM_Receiving_Application.slnx — app + MTM_Database_Deployment only
- dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
- dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj

The solution does not include the test project, so building or testing the `.slnx` proves nothing
about tests. Use the test project path whenever the change can affect tests.

## Environment Notes

- Prefer non-terminal validation when terminal use is disruptive.
- For XLSX multi-user access, use shared file access (FileShare.ReadWrite or equivalent).

## Azure Notes

- For Azure tasks, use Azure tools.
- If azmcp_bestpractices_get exists, run it first.
- If not available, ask user to enable it.

<!-- SPECKIT START -->
For additional context about technologies to be used, project structure,
shell commands, and other important information, read the current plan
at specs/004-reconciliation-refactor/plan.md
<!-- SPECKIT END -->
