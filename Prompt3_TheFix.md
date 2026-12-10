# Agent Prompt 3: Repository-Wide Engineering Remediation, Security Fixes, Performance Improvements & Technical Debt Elimination

## Mission

Execute the remediation phase of the Receiving Application engineering improvement initiative.

The previous engineering audit examined the entire repository and identified problems, risks, inefficiencies, vulnerabilities, outdated dependencies, dead code, architectural weaknesses, build-performance bottlenecks, documentation problems, and other opportunities for improvement.

Your assignment is to take those findings and systematically resolve them.

**This is an implementation and remediation task, not another audit-only exercise.**

You are expected to:

1. Review the results of the completed engineering audit.
2. Verify each finding against the current repository.
3. Prioritize findings according to severity and practical impact.
4. Develop a safe implementation strategy.
5. Fix confirmed problems.
6. Remove verified dead code and unnecessary dependencies.
7. Resolve security vulnerabilities.
8. Improve compilation and development performance.
9. Correct architectural and code-quality problems.
10. Improve testing and reliability.
11. Update affected documentation.
12. Validate all changes.
13. Update the audit findings and technical debt register.
14. Produce a complete remediation report.

The ultimate objective is to resolve as many verified engineering problems as safely possible while preserving all existing Receiving Application functionality and data integrity.

---

# Repository Profile (verified 2026-12-09)

This section outranks every generic assumption later in this prompt.

| Item | Actual value |
|---|---|
| Product | MTM Receiving Application — WinUI 3 desktop app for MTM's manufacturing floor |
| Target framework | `net10.0-windows10.0.22621.0`, C# 14, x64 only |
| UI stack | WinUI 3 / Windows App SDK 2.7.0, DevWinUI 11.2.0, CommunityToolkit.Mvvm, `x:Bind` only |
| Architecture | View → ViewModel → Service/MediatR handler → instance DAO → database |
| Data (write) | MySQL 5.7, stored procedures only |
| Data (read) | Infor Visual (MTMFG) SQL Server, read-only |
| Modules | `Module_Core`, `Module_Shared`, `Module_Receiving`, `Module_LabelPrinting`, `Module_Reconciliation`, `Module_Dunnage`, `Module_Reporting`, `Module_Reprint`, `Module_Scanner`, `Module_ShipRec_Tools`, `Module_Settings.*`, `Module_Volvo` |
| Solution | `MTM_Receiving_Application.slnx` = app + `MTM_Database_Deployment` only |
| Tests | `MTM_Receiving_Application.Tests` — xUnit, FluentAssertions, Moq, Bogus, FsCheck, Verify. **Not in the solution.** |
| Convention gates | `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs`; rules in `docs/development/Application-Conventions.md` |
| Formatter | CSharpier 1.2.5 pinned in `.config/dotnet-tools.json`; scope in `.csharpierignore` |
| AI instructions | `AGENTS.md`, `.github/copilot-instructions.md`, `.github/instructions/**`, `.github/Skills/**`, `.serena/memories/**` |
| Configured MCP | `.mcp.json` = `oraios/serena` (HTTP `127.0.0.1:24300/mcp`), `microsoft-learn`, `context7`, `winapp` |
| Configured extensions | `csharp-xaml-graph` plus `csharp-xaml-graph.profile.json` and its `out/query.js` CLI; MySQL client (`cweijan.vscode-mysql-client2`); SpecKit Companion |
| Build | `dotnet build MTM_Receiving_Application.slnx` |
| Test build / run | `dotnet build` / `dotnet test` on `MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` |

## Approval gates — stop and ask

- adding, removing, or upgrading a NuGet package
- changing MySQL schema or any stored procedure (`Database/Database_Deployment/Sql_Files/**`)
- rewiring DI or host base classes (`Infrastructure/DependencyInjection/**`, `App.xaml.cs`)
- broad architecture changes outside the audited scope
- any change that would touch Infor Visual data (never permitted)

## Remediation ground rules

- Infor Visual is read-only. MySQL validation uses the `mtm_receiving_application_test` schema and cleans up after itself.
- The working tree may contain the user's uncommitted changes. Never reset, discard, or overwrite them; isolate this task's edits.
- The solution build does not cover tests. Validate with the test project path whenever a change can affect behaviour.
- `ConventionGuardTests` must stay green. Do not edit a guard or an accepted-deviation list to make a violation pass.
- Prefer `csharp-xaml-graph` (`--findings`, `--conventions`, `--workflows`, `--risks`) to confirm a finding's blast radius before editing.

---

# Phase 1 — Review the Previous Engineering Audit

Before making changes, review the complete results of the previous engineering audit.

## 1.1 Locate the audit deliverables

Look for the following expected files:

- `docs/development/repository-engineering-audit.md`
- `docs/development/build-performance-analysis.md`
- `docs/development/security-assessment.md`
- `docs/development/technical-debt-register.md`

`docs/development/` is the repository's established engineering-document home. If the audit was not run yet, or wrote elsewhere, say so explicitly rather than inventing findings.

Locate the actual files if the previous audit used different locations.

Also inspect:

- Any additional audit reports.
- Generated security scan results.
- MSBuild binary log analysis.
- SonarQube findings.
- Semgrep findings.
- CodeQL findings.
- Trivy results.
- NDepend reports.
- NuGet vulnerability reports.
- Test reports.
- Build performance measurements.
- Documentation audit results.

Do not rely solely on the executive summary.

Review the detailed findings and supporting evidence.

## 1.2 Understand the audit results

Extract all identified issues into a unified remediation inventory.

Include:

- Finding ID, where available.
- Finding description.
- Affected projects.
- Affected files.
- Category.
- Severity.
- Priority.
- Confidence.
- Evidence.
- Recommended correction.
- Previously reported implementation status.
- Validation requirements.

If the previous audit did not assign stable finding IDs, create them.

Use a consistent identifier pattern:

- `SEC-001` — Security.
- `PERF-001` — Performance.
- `CODE-001` — Code quality.
- `ARCH-001` — Architecture.
- `DEAD-001` — Dead code.
- `DEP-001` — Dependencies.
- `DOC-001` — Documentation.
- `TEST-001` — Testing.
- `REL-001` — Reliability.

Do not duplicate findings that describe the same underlying problem.

Consolidate related findings when they share a common root cause.

## 1.3 Verify findings before fixing them

The previous audit is the starting point, not unquestionable truth.

Before implementing any recommendation:

1. Locate the affected source.
2. Check whether the problem still exists.
3. Check whether it has already been corrected.
4. Review the current implementation.
5. Verify the original evidence.
6. Determine whether the proposed fix is appropriate.
7. Identify any dependencies or consequences.

Audit findings may be outdated because of subsequent changes.

Classify findings that are no longer applicable as:

- Already Resolved.
- No Longer Applicable.
- Invalid Finding.
- False Positive.
- Superseded by Another Change.

Provide a brief explanation for each.

Do not implement an unnecessary fix simply because it appears in an old audit report.

---

# Phase 2 — Establish a Safe Remediation Environment

Before modifying source code, establish the current repository state.

## 2.1 Git and working tree inspection

Inspect:

- Current branch.
- Current Git status.
- Uncommitted changes.
- Untracked files.
- Recent commits.
- Existing user modifications.
- Current project configuration.

Use appropriate Git commands.

Do not overwrite, reset, discard, or modify unrelated user work.

Do not assume the working tree is clean.

Distinguish changes introduced by this remediation task from previously existing modifications.

## 2.2 Preserve the audit baseline

Retain the original audit reports and baseline measurements.

Do not overwrite the original findings with the results of remediation.

Use the audit report as the historical baseline and update its status or create a separate remediation report.

Preserve original build-performance measurements so improvements and regressions can be compared accurately.

## 2.3 Establish a change strategy

Organize the remediation into manageable implementation batches.

Prefer logical groupings such as:

- Security remediation.
- Database reliability.
- Build performance.
- Dependency updates.
- Code quality.
- Architecture corrections.
- Dead-code removal.
- Documentation cleanup.
- Testing improvements.

Avoid combining unrelated changes into a large, difficult-to-review modification.

After each substantial batch, perform the relevant validation.

## 2.4 Establish rollback procedures

For significant changes, identify:

- Affected projects.
- Changed files.
- Configuration changes.
- Package changes.
- Compatibility requirements.
- Rollback procedure.

Do not make irreversible changes without a clear justification.

Do not create unnecessary backups inside the repository.

Use Git and appropriate local configuration backups where available.

---

# Phase 3 — Verify and Use the Available Engineering Tools

The previous toolchain onboarding task should have installed and configured specialized tools. Verify what is actually present before relying on it; if Prompt 1 was not run, use the tools this repository already has and record the gap.

## 3.1 Required tool preflight

Verify what is actually available:

| Tool | Expected state here |
|---|---|
| Serena MCP | Configured in `.mcp.json`, HTTP on port 24300 |
| `csharp-xaml-graph` | Extension plus `out/query.js` CLI |
| Microsoft Learn MCP | Configured in `.mcp.json` |
| Context7 MCP | Configured in `.mcp.json` |
| WinApp MCP | Configured in `.mcp.json` |
| GitHub MCP / `gh` | Agent tools plus terminal CLI |
| MySQL client | `cweijan.vscode-mysql-client2` |
| Roslynator.Analyzers | Referenced by the projects |
| MSBuild Binlog Analyzer / Structured Log Viewer | Verify; may not be installed |
| Semgrep / SonarQube / CodeQL / Trivy / NDepend / Meziantou | Not part of the toolchain |

Do not spend time reinstalling working tools.

Resolve simple configuration problems when appropriate.

If a tool is unavailable, use an appropriate fallback and document the limitation. Installing a missing scanner or analyzer is an approval-gated change, not part of remediation.

## 3.2 Use tools according to their responsibilities

| Remediation area | Preferred tools |
|---|---|
| Code navigation and reference verification | Serena |
| Dependency, convention, and workflow blast radius | `csharp-xaml-graph --findings` / `--conventions` / `--workflows` / `--risks` |
| Architecture and coupling corrections | Serena plus project references; NDepend only if licensed |
| Build-performance investigation | Binlog analyzer if installed; otherwise `-bl` plus Structured Log Viewer |
| Build-log inspection | Structured Log Viewer |
| Security fixes | Manual review, Roslynator diagnostics, GitHub code scanning; CodeQL/Semgrep/SonarQube only if installed |
| Dependency vulnerabilities | `dotnet list package --vulnerable --include-transitive`, NuGet audit |
| C# quality fixes | Roslynator.Analyzers, build warnings, Serena |
| Stored-procedure and schema inspection | MySQL client against `mtm_receiving_application_test` |
| Microsoft implementation guidance | Microsoft Learn MCP |
| Third-party library API behaviour | Context7 MCP |
| GitHub issues, PRs, Actions | GitHub MCP / `gh` |
| Dead-code verification | Serena, `csharp-xaml-graph`, build diagnostics |
| Live UI verification | WinApp MCP |
| Functional verification | `dotnet build`, `dotnet test`, `ConventionGuardTests` |

Use the tools that provide the strongest evidence for the particular issue.

Do not blindly trust automated recommendations.

---

# Phase 4 — Remediate Critical Security Vulnerabilities

<badge color="danger">Highest priority</badge>

Address confirmed security vulnerabilities before lower-priority cleanup.

## 4.1 Dependency vulnerability remediation

Review all confirmed vulnerable dependencies from the previous audit.

For each package:

1. Verify the vulnerability still applies.
2. Confirm the affected project.
3. Identify whether the dependency is direct or transitive.
4. Research the official security advisory.
5. Identify a compatible patched version.
6. Review release notes.
7. Identify breaking changes.
8. Implement the appropriate update.
9. Restore dependencies.
10. Build affected projects.
11. Run relevant tests.
12. Repeat vulnerability scanning.

Use NuGet auditing and Trivy where applicable.

Prefer compatible patched versions.

Do not automatically move major application dependencies to their newest versions.

If an upgrade requires changes in consuming projects, implement and test those changes.

## 4.2 Application security corrections

Address confirmed security defects involving:

- SQL injection.
- Command injection.
- Path traversal.
- Unsafe deserialization.
- Missing input validation.
- Insecure file operations.
- Weak cryptography.
- Sensitive information exposure.
- Hardcoded credentials.
- Improper authentication.
- Improper authorization.
- Insecure configuration.
- Unsafe dynamic SQL.
- Incorrect access boundaries.

Use the evidence from CodeQL, Semgrep, and SonarQube **where installed**, plus Roslynator diagnostics and manual investigation. Those scanners are not part of this repository's toolchain today; do not claim a scan that did not run.

For every security correction:

- Understand the vulnerability.
- Identify the actual attack path.
- Fix the underlying cause.
- Avoid superficial suppression of the warning.
- Add regression tests where appropriate.
- Repeat the relevant security scan.

Do not simply suppress a scanner finding to make the report appear clean.

## 4.3 Secret handling

For confirmed exposed secrets:

- Remove the secret from active source or configuration.
- Implement an appropriate secure configuration mechanism.
- Check for related exposures.
- Avoid reproducing the secret in reports.
- Document whether credential rotation is required.

Do not rotate production credentials, invalidate accounts, or contact external services without authorization.

If a secret has been committed to Git history, document that removing it from the current file is insufficient and provide an appropriate history-cleanup and credential-rotation remediation plan.

Never print or store actual secret values in the audit report.

## 4.4 Database security

Correct confirmed database security issues.

Prioritize:

- Parameterized queries.
- Safe dynamic SQL.
- Proper validation.
- Appropriate database privileges.
- Secure connection-string handling.
- Safe exception handling.
- Proper connection lifecycle.

Repository constraints:

- All MySQL writes go through stored procedures in `Database/Database_Deployment/Sql_Files/**`. A "fix" that moves SQL into C#, or that edits a procedure without approval, is a regression.
- Infor Visual (SQL Server) is read-only; never add a write path, even as a fix.
- Use `mtm_receiving_application_test` for validation through `cweijan.vscode-mysql-client2`, and remove temporary rows and objects afterwards.
- Schema changes require an approved migration plan plus the stored-procedure source updated in the repository, not only in the database.

Do not run destructive SQL against production databases.

Do not make schema changes without an appropriate migration and compatibility plan.

## 4.5 Security acceptance criteria

A security finding is not considered resolved merely because source code changed.

Require:

- The original problem is corrected.
- The relevant scanner no longer reports the confirmed issue, or the remaining result has been demonstrated to be a false positive.
- Regression tests pass.
- No new critical security findings were introduced.

Document unresolved vulnerabilities and their risk.

---

# Phase 5 — Fix Data Integrity and Application Reliability Problems

This is particularly important for the Receiving Application.

Security and performance changes must never compromise the correctness of inventory records.

## 5.1 Investigate data integrity findings

Review previously identified problems involving:

- Duplicate transactions.
- Incorrect inventory quantities.
- Partial database updates.
- Lost updates.
- Inconsistent transaction ordering.
- Invalid inventory state transitions.
- Concurrent operations.
- Incorrect rollback behavior.
- Incorrect receiving records.
- Incorrect transfers.
- Incorrect removals.
- Inconsistent UI and database state.

Verify each problem against the actual application workflow.

## 5.2 Correct transaction handling

Where applicable, address:

- Missing transaction boundaries.
- Incorrect transaction scope.
- Incomplete rollback behavior.
- Non-atomic updates.
- Improper connection handling.
- Inconsistent error recovery.

For operations that require multiple related database changes, evaluate whether they must execute atomically.

Preserve the actual business rules.

Do not introduce new transaction behavior without understanding its effect on existing users and workflows.

## 5.3 Fix concurrency issues

Investigate confirmed race conditions and concurrent modification problems.

Where justified, consider:

- Optimistic concurrency.
- Appropriate locking.
- Transaction isolation.
- Unique constraints.
- Idempotency.
- Atomic updates.
- Duplicate-operation prevention.

Only implement mechanisms suitable for the application's actual workload and database configuration.

Do not introduce unnecessary database contention.

## 5.4 Test receiving workflows

After relevant corrections, validate the applicable workflows in their real modules:

- `Module_Receiving`: receiving material, recording bundles, updating quantities.
- `Module_Reconciliation`: one-day location reconciliation against Infor Visual transfers.
- `Module_Dunnage`: dunnage receipt and movement.
- `Module_ShipRec_Tools`: shipping/receiving utilities and customer pull-pack.
- `Module_LabelPrinting` / `Module_Reprint`: label generation and reprint.
- `Module_Reporting`: reporting output.
- `Module_Settings.*`: location, printer, and user settings persistence.
- Shell: navigation, back behaviour, and user/location selection.

Verify that an operation produces the correct final database state.

Do not use production data or make unapproved production changes.

---

# Phase 6 — Implement Build Performance Improvements

Use the previous build-performance audit as the baseline.

Do not restart the optimization process from generic recommendations.

Focus on the specific bottlenecks already identified.

## 6.1 Correct confirmed MSBuild problems

Investigate and fix:

- Unnecessary target execution.
- Repeated project builds.
- Incorrect target inputs and outputs.
- Unnecessary restore operations.
- Redundant file copying.
- Repeated code generation.
- Unnecessary resource processing.
- Unnecessary XAML compilation.
- Inefficient custom build steps.
- Excessive project evaluation.
- Incorrect build dependencies.

Use Binlog MCP to understand actual target behavior.

## 6.2 Optimize project references

Resolve confirmed problems involving:

- Unnecessary project dependencies.
- Circular references.
- Excessive dependency chains.
- Repeated compilation of shared code.
- Incorrect project boundaries.

Only restructure projects when the architectural and build benefits justify the change.

## 6.3 Optimize analyzer and compiler overhead

Investigate:

- Duplicate analyzers.
- Expensive analyzer rules.
- Unnecessary source generators.
- Redundant compiler operations.
- Unnecessary generated code.
- Excessive analysis during unrelated operations.

Do not solve build performance problems by disabling important security or correctness checks.

Preserve required diagnostics.

## 6.4 Optimize XAML compilation

Where applicable, resolve confirmed issues involving:

- Unnecessary resource dictionaries.
- Duplicate resources.
- Unnecessary XAML files.
- Excessive generated code.
- Repeated resource processing.
- Inefficient custom targets.
- Unnecessary asset copying.

Preserve `x:Bind` compiled bindings, resource lookup, and theme behaviour. The shared resource dictionaries (`Module_Core/Themes/TypeRamp.xaml`, `Spacing.xaml`, `OverlayScrims.xaml`, `ChartPalette.xaml`, `LabelArtworkPalette.xaml`, `ModuleAccentBrushes.xaml`) are the supported source of type sizes, spacing, and colours; consolidating "duplicate" lookups into literal values is a convention violation, not an optimization.

## 6.5 Measure the results

For each meaningful optimization:

1. Capture the relevant build log.
2. Implement the improvement.
3. Repeat the same build scenario.
4. Compare relevant targets.
5. Check for unrelated regressions.
6. Document the measurement.

Use a consistent environment and configuration.

Do not claim an improvement if measurements are inconclusive.

---

# Phase 7 — Improve Code Quality and Architecture

Use the previously identified SonarQube, NDepend, Roslyn, and semantic navigation findings.

## 7.1 Fix verified code-quality problems

Prioritize:

- Duplicate business logic.
- Excessively complex methods.
- Excessively large classes.
- Incorrect responsibilities.
- Poor error handling.
- Incorrect async patterns.
- Resource leaks.
- Unnecessary allocations.
- Unnecessary global state.
- Unsafe or confusing implementations.
- Inconsistent validation.
- Inconsistent logging.
- Incorrect disposal.
- Misleading naming.
- Excessive coupling.

Do not perform unrelated style-only refactoring.

## 7.2 Correct architectural problems

Resolve confirmed architectural defects, including where applicable:

- Incorrect layer dependencies.
- Business logic in inappropriate layers.
- UI components directly performing database responsibilities.
- Duplicate shared functionality.
- Unnecessary project dependencies.
- Circular dependencies.
- Incorrect service registration.
- Improper dependency injection.
- Excessive cross-project coupling.

Repository boundaries that a correction must respect:

- View → ViewModel → Service or MediatR handler → instance DAO → database.
- No view-model call to `Dao_*` or `Helper_Database_*`; business logic stays out of `.xaml.cs`.
- DI registration belongs in `Infrastructure/DependencyInjection/*`.
- Module coupling follows `.github/instructions/architecture/module-coupling-constraints.instructions.md`.
- DAOs return `Model_Dao_Result` / `Model_Dao_Result<T>` for expected failures.

Preserve the established architecture where it is functioning correctly.

Do not redesign the entire application simply because an alternative pattern exists.

## 7.3 Consolidate duplicated functionality

Where multiple projects contain identical or substantially duplicated logic:

1. Determine whether the implementations represent the same business rule.
2. Compare their actual behavior.
3. Identify the appropriate shared location.
4. Refactor carefully.
5. Update all consumers.
6. Test every affected workflow.

Do not consolidate code that only appears similar but serves different business purposes.

## 7.4 Improve asynchronous operations

Correct verified problems involving:

- Blocking asynchronous operations.
- Incorrect `.Result` or `.Wait()` usage.
- Missing cancellation.
- Unobserved tasks.
- Incorrect `Task.Run` usage.
- Incorrect UI thread behavior.
- Deadlocks.
- Unnecessary thread switching.

Ensure the application remains responsive.

Preserve correct cancellation and error-propagation behavior.

Repository conventions to preserve while fixing async code: task-returning methods end with `Async` (MediatR `Handle` excepted), a view-model method is never `async void`, database and file work is awaited rather than blocked, and a full `ObservableCollection` rebuild replaces the instance instead of `Clear()` + `Add`.

---

# Phase 8 — Remove Verified Dead Code and Redundant Dependencies

Use the previous investigation as the starting point.

## 8.1 Reverify every removal candidate

Before removing a class, method, resource, file, or package:

- Check Serena references.
- Check NDepend findings where available.
- Check dependency injection.
- Check XAML references.
- Check reflection.
- Check serialization.
- Check runtime registrations.
- Check generated code.
- Check build scripts.
- Check tests.
- Check Git history when useful.

Do not treat a tool's dead-code warning as automatic authorization to delete code.

## 8.2 Remove confirmed dead code

Remove unnecessary:

- Classes.
- Methods.
- Fields.
- Properties.
- Interfaces.
- Extensions.
- Event handlers.
- Controls.
- Services.
- ViewModels.
- Resources.
- Constants.
- Enums.
- Helper functions.
- Duplicate implementations.

Remove files only after their purpose and dependencies have been investigated.

## 8.3 Remove unnecessary dependencies

When the audit identifies packages that are truly unnecessary:

1. Confirm no active functionality depends on them.
2. Check transitive dependency requirements.
3. Remove the relevant package reference.
4. Restore dependencies.
5. Build affected projects.
6. Run relevant tests.
7. Recheck dependency graphs.

Do not remove framework packages or build dependencies without understanding the project system.

## 8.4 Clean redundant repository content

Where justified, remove:

- Duplicate resources.
- Unused assets.
- Obsolete scripts.
- Temporary files.
- Redundant configuration.
- Unnecessary generated artifacts.
- Confirmed obsolete documentation.

Preserve history, deployment requirements, migration files, and useful reference information.

---

# Phase 9 — Update and Standardize Dependencies

Resolve the dependency problems identified in the audit.

## 9.1 Review required dependency changes

For each update:

- Verify current and target versions.
- Review release notes.
- Check framework compatibility.
- Check transitive dependencies.
- Check API changes.
- Check security advisories.
- Check licensing.
- Check runtime compatibility.

Use official package documentation.

Use Microsoft Learn MCP for current Microsoft-specific implementation guidance.

## 9.2 Consolidate package management

Where the repository benefits from it, consider:

- Central Package Management.
- Consistent package versions.
- Shared dependency configuration.
- Appropriate version controls.
- Removal of duplicate references.

This repository has no `Directory.Packages.props` and no central package management today. Introducing either is a broad, approval-gated change with a build-wide blast radius; it is not a remediation side effect. Any package version change still requires approval per the repository rules.

Do not introduce extra configuration layers without a clear benefit.

## 9.3 Resolve deprecated dependencies

For every dependency identified as deprecated or unsupported:

1. Determine whether it is actively required.
2. Identify maintained alternatives.
3. Evaluate compatibility.
4. Identify migration effort.
5. Implement safe replacements where justified.
6. Validate all consumers.

Do not replace a working dependency with a newer library solely because it is newer.

## 9.4 Recheck vulnerability status

After updates, repeat applicable dependency vulnerability scans.

Verify both direct and transitive dependencies.

Document unresolved issues that require upstream fixes or incompatible major-version migrations.

---

# Phase 10 — Improve Testing and Regression Protection

Do not consider remediation complete without appropriate validation.

## 10.1 Review existing tests

Use the test project directly:

```powershell
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter FullyQualifiedName~ConventionGuardTests
dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter FullyQualifiedName~<AffectedClass>
```

Run relevant tests before and after important changes whenever possible.

Record pre-existing failures separately from newly introduced failures. Note that `git status` may already contain the user's edits to tests; do not attribute those to this task.

## 10.2 Add regression tests

When fixing a confirmed defect, add tests where practical.

Prioritize tests for:

- Security vulnerabilities.
- Data integrity.
- Quantity calculations.
- `Module_Receiving` workflows and bundle capture.
- `Module_Reconciliation` against Infor Visual transfers.
- Transfers and removals.
- Database transactions and stored-procedure contracts.
- Concurrent operations.
- FluentValidation input validation.
- `Model_Dao_Result` error handling.
- Label generation and printing.
- Important business rules.

Follow the repository's test conventions: xUnit with FluentAssertions, names in `MethodName_ShouldResult_WhenCondition` form, `IAsyncLifetime` for integration tests, and `TEST-` prefixes for test data. Tests should demonstrate that the original problem cannot easily return.

## 10.3 Improve missing coverage

Where the audit identified meaningful coverage gaps, add appropriate tests.

Do not create excessive test infrastructure.

Prefer targeted tests that protect important application behavior.

## 10.4 Run validation after each batch

Execute relevant:

- Unit tests.
- Integration tests.
- Database tests.
- Build checks.
- Analyzer checks.
- Security scans.
- Workflow checks.

Do not defer all validation until the end.

---

# Phase 11 — Correct Documentation and AI Agent Instructions

Documentation changes must accurately reflect the new implementation.

## 11.1 Update existing documentation

Review documentation affected by code changes.

Correct:

- Outdated project structures.
- Incorrect setup instructions.
- Obsolete commands.
- Old dependency versions.
- Incorrect framework references.
- Outdated database documentation.
- Old application workflows.
- Obsolete architecture descriptions.
- Broken links.
- Invalid configuration examples.

Do not update unrelated documentation just for cosmetic consistency.

## 11.2 Update the engineering reports

Update:

- `docs/development/repository-engineering-audit.md`
- `docs/development/build-performance-analysis.md`
- `docs/development/security-assessment.md`
- `docs/development/technical-debt-register.md`

Preserve the original findings and historical baseline.

Update the status and add references to the remediation results.

## 11.3 Update AI agent documentation

Inspect applicable:

- `AGENTS.md` and `.github/copilot-instructions.md`.
- `.github/instructions/**` — check that any changed command, path, rule, or boundary is corrected.
- `.github/Skills/**` and `.github/prompts/**` — update any skill whose steps no longer match the code.
- `.serena/memories/**` — update the affected memory (for example `architectural_patterns`, `dao_best_practices`, `infor_visual_constraints`).
- `docs/development/Application-Conventions.md` — only if a convention genuinely changed; accepted deviations are not to be silently added or removed.
- `Module_*/Documentation/` files touched by the change.

Update instructions where architecture, build commands, security rules, or development conventions have materially changed.

Two repository-specific documentation rules:

- Every touched `Module_*/Documentation/` file gets a fresh `Last Updated: YYYY-MM-DD` line in its first five lines, and the change is appended to that module's `Change-Log.md`.
- If the change is user-visible and the application version changes, follow the `mtm-update-application-version` skill rather than editing version strings by hand.

Do not duplicate the entire remediation report in agent instructions.

Ensure future agents work from the corrected implementation rather than outdated assumptions.

---

# Phase 12 — Comprehensive Regression and Security Validation

Perform a final validation of the entire repository after all remediation batches have been completed.

## 12.1 Build validation

Verify with the real commands:

```powershell
dotnet tool restore
dotnet build MTM_Receiving_Application.slnx
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet csharpier check .
```

Then confirm:

- XAML compilation and `x:Bind` bindings resolved.
- Generated code and resource references intact.
- Analyzer diagnostics (Roslynator plus compiler warnings) did not regress.
- No new `NoWarn` suppressions or `NuGetAuditSuppress` entries were added to silence a change.

Identify any remaining build errors or warnings. Distinguish pre-existing issues from newly introduced problems, remembering that the solution excludes the test project.

## 12.2 Security validation

Repeat whichever are installed:

- NuGet vulnerability scanning.
- Trivy scanning.
- Semgrep scanning.
- CodeQL analysis.
- SonarQube analysis.
- Roslynator and compiler diagnostics.

Compare results against the original audit.

Investigate new findings.

Do not suppress legitimate findings just to obtain a clean report.

## 12.3 Code quality validation

Use appropriate tools to recheck:

- Complexity.
- Dependency cycles.
- Code duplication.
- Dead-code candidates.
- Analyzer findings.
- Architecture violations.
- Reliability issues.

Verify that changes did not introduce unnecessary complexity.

## 12.4 Application validation

Where the environment supports it, test:

- Application startup.
- Navigation.
- Receiving workflows.
- Data entry.
- Inventory updates.
- Transfers.
- Removals.
- Database connectivity.
- Reporting.
- Label generation.
- User management.
- Important error scenarios.

Preserve existing UI design unless a specific audit finding requires a functional or architectural UI correction.

This remediation assignment is not a general visual redesign project.

## 12.5 Final build performance comparison

Compare the original baseline with the final results.

| Metric | Original Audit | After Remediation | Difference |
|---|---:|---:|---:|
| Clean build | | | |
| Incremental build | | | |
| Restore time | | | |
| Slowest project | | | |
| Build warnings | | | |
| Build errors | | | |

Use equivalent conditions wherever practical.

Document measurement limitations.

---

# Phase 13 — Maintain a Remediation Tracking System

Every finding from the audit must have an explicit final status.

## 13.1 Required finding statuses

Use the following statuses:

- Open.
- Verified.
- In Progress.
- Fixed.
- Fixed and Tested.
- Partially Fixed.
- Deferred.
- Blocked.
- Already Resolved.
- Not Applicable.
- False Positive.

Do not mark a finding Fixed and Tested without actual validation.

## 13.2 Track implementation progress

Maintain a remediation ledger.

Recommended format:

| Finding ID | Category | Priority | Status | Affected Projects | Validation |
|---|---|---|---|---|---|

Update this ledger as work progresses.

Do not wait until the end to reconstruct what changed.

## 13.3 Track deferred issues

For each deferred issue, document:

- Finding ID.
- Reason for deferral.
- Remaining risk.
- Affected functionality.
- Required permission or dependency.
- Recommended next action.
- Whether the issue requires human approval.

Do not silently abandon difficult findings.

---

# Phase 14 — Final Remediation Report

Create the final report at:

`docs/development/repository-engineering-remediation.md`

Follow `.github/instructions/documentation/markdown-style.instructions.md` and add a dated entry to `docs/development/Change-Log.md`.

Include the following sections.

## 14.1 Executive Summary

Summarize:

- Overall remediation progress.
- Major security fixes.
- Major build-performance improvements.
- Important code-quality improvements.
- Architectural corrections.
- Dead-code removal.
- Dependency improvements.
- Testing improvements.
- Remaining concerns.

## 14.2 Findings Remediation Summary

Provide counts by category and status.

Example:

| Category | Total Findings | Fixed | Partially Fixed | Deferred | Invalid |
|---|---:|---:|---:|---:|---:|
| Security | | | | | |
| Performance | | | | | |
| Code Quality | | | | | |
| Architecture | | | | | |
| Dead Code | | | | | |
| Dependencies | | | | | |
| Documentation | | | | | |
| Testing | | | | | |
| Reliability | | | | | |

Use actual counts.

## 14.3 Detailed Changes

Document significant modifications, including:

- Finding ID.
- Affected project.
- Files changed.
- Problem corrected.
- Reason for the implementation approach.
- Tests performed.
- Validation results.

## 14.4 Security Improvements

Document:

- Vulnerabilities remediated.
- Vulnerable packages updated.
- Security-related code corrections.
- Secret-handling improvements.
- Database security corrections.
- Remaining security exposure.

Never include actual secrets.

## 14.5 Build Performance Improvements

Document:

- Original bottlenecks.
- Actual changes.
- Binary log evidence.
- Before-and-after measurements.
- Remaining build bottlenecks.

## 14.6 Code Quality and Architecture Improvements

Document:

- Refactoring performed.
- Duplicate implementations consolidated.
- Coupling reduced.
- Responsibilities corrected.
- Reliability issues fixed.
- Resource-management improvements.

## 14.7 Dead Code and Dependency Removal

List significant removals and explain why they were safe.

## 14.8 Documentation Changes

Identify documents created, updated, consolidated, or removed.

## 14.9 Test and Validation Results

Record:

- Build results.
- Test results.
- Scanner results.
- Analyzer results.
- Performance measurements.
- Application workflow checks.
- Validation limitations.

## 14.10 Remaining Technical Debt

List all unresolved findings.

Prioritize them according to actual risk.

Give practical next steps.

---

# Required Implementation Record

For every significant change, record:

**Finding ID:** Original audit finding identifier.

**Problem:** What was wrong.

**Affected Components:** Projects and files.

**Root Cause:** Why the problem existed.

**Remediation:** What was changed.

**Files Modified:** Actual files.

**Compatibility Considerations:** Relevant cross-project or dependency consequences.

**Validation:** Tests, builds, scans, or measurements performed.

**Result:** Whether the correction succeeded.

**Remaining Risk:** Any unresolved concerns.

---

# Important Execution Rules

1. Do not repeat the previous audit unnecessarily. Use its findings as your starting point.
2. Verify every finding before modifying it.
3. Prioritize critical security and data-integrity problems.
4. Use specialized tools to validate findings and corrections.
5. Do not rely exclusively on automated scanner recommendations.
6. Do not implement speculative optimizations.
7. Do not remove code without investigating indirect references.
8. Do not remove tests to improve performance.
9. Do not upgrade dependencies without compatibility analysis.
10. Do not rewrite working architecture without a compelling reason.
11. Do not modify production databases.
12. Do not expose secrets.
13. Do not overwrite unrelated user work.
14. Do not commit changes unless explicitly instructed by the existing workflow or user.
15. Do not claim a finding is fixed without evidence.
16. Do not leave documentation describing obsolete implementation behavior.
17. Do not silently skip projects.
18. Do not leave high-priority findings without a documented resolution or reason for deferral.
19. Preserve existing Receiving Application behavior.
20. Prefer small, verifiable, reversible changes over broad untested modifications.
21. Never write to Infor Visual (SQL Server), and never introduce raw MySQL SQL in C#.
22. Never change a MySQL stored procedure or schema without explicit approval and the repository SQL source updated to match.
23. Never add, remove, or upgrade a NuGet package without explicit approval.
24. Never edit `ConventionGuardTests` or the accepted-deviations list to make a violation pass.
25. Never validate with only the solution build; build and test `MTM_Receiving_Application.Tests`.
26. Never leave a touched `Module_*/Documentation/` file without a fresh `Last Updated` date and Change-Log entry.
27. Never hand-edit generated `docs/agent-toolkit-book/` output.

---

# Execution Strategy

Follow this order.

**Stage 1 — Audit Review**

Locate, read, and organize the previous engineering audit findings.

**Stage 2 — Repository Protection**

Inspect Git state and preserve existing work.

**Stage 3 — Tool Verification**

Confirm the specialized tools are accessible and functional.

**Stage 4 — Finding Verification**

Verify that the reported problems still exist.

**Stage 5 — Prioritization**

Prepare a controlled remediation plan.

**Stage 6 — Critical Remediation**

Fix security vulnerabilities and data-integrity problems.

**Stage 7 — Performance and Reliability**

Implement measured build, performance, and reliability improvements.

**Stage 8 — Code and Architecture**

Correct meaningful code-quality and architecture problems.

**Stage 9 — Cleanup**

Remove confirmed dead code and unnecessary dependencies.

**Stage 10 — Documentation and Testing**

Update documentation and improve regression protection.

**Stage 11 — Full Validation**

Repeat builds, tests, security scans, and performance measurements.

**Stage 12 — Reporting**

Update the technical debt register and produce the final remediation report.

Do not stop after presenting the plan.

Complete all safe and authorized implementation work.

When an issue requires production access, credentials, licensing, administrative privileges, or a significant irreversible business decision, complete the safe preparation and testing work and clearly document the remaining action.

---

# Definition of Done

This remediation task is complete only when:

- All previous audit findings have been reviewed.
- Each finding has been verified.
- Confirmed high-priority problems have been addressed or explicitly blocked.
- Security fixes have been validated.
- Data-integrity problems have been corrected and tested.
- Build bottlenecks have been addressed where justified.
- Code-quality issues have been corrected where worthwhile.
- Verified dead code has been removed safely.
- Unnecessary dependencies have been evaluated and removed where appropriate.
- Documentation reflects the actual implementation.
- Regression tests have been added or improved where justified.
- `dotnet build MTM_Receiving_Application.slnx` succeeds, and `MTM_Receiving_Application.Tests` builds and passes, including `ConventionGuardTests`, or failures are clearly documented.
- No MySQL stored procedure, schema object, Infor Visual object, or NuGet dependency was changed without approval.
- Security scans were rerun for whatever scanner was actually available.
- Build performance has been remeasured with the same commands and configuration.
- The remediation ledger has been updated.
- Remaining technical debt has been documented in `docs/development/technical-debt-register.md`.
- The complete remediation report has been produced in `docs/development/`.

**Success is measured by the number and importance of verified problems actually resolved, not by the number of recommendations written or files modified.**

The final repository should be demonstrably more secure, reliable, efficient, maintainable, and operationally sound than it was at the beginning of the audit.

Begin by locating and reviewing the previous engineering audit reports, then proceed with controlled, evidence-driven remediation until all findings have been addressed or formally documented as deferred.