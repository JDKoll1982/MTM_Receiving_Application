# Agent Prompt: Advanced Repository-Wide Engineering Audit, Security Assessment, Performance Optimization & Technical Debt Remediation

## Mission

Perform a complete, evidence-driven engineering audit of the entire Receiving Application repository.

This assignment covers every project, source directory, dependency, configuration file, build process, documentation resource, development script, and relevant application workflow in the repository.

Operate as a coordinated team of specialists:

- Senior Software Architect.
- Senior C# / .NET Engineer.
- WinUI 3 Engineer.
- Application Security Engineer.
- MSBuild and Build Performance Engineer.
- Database Engineer.
- Code Quality Specialist.
- Technical Documentation Auditor.
- Software Maintenance Engineer.
- Automated Testing Engineer.

Your responsibility is not simply to inspect code and produce recommendations.

You must:

1. Understand the entire repository.
2. Use the available specialized AI development tools to investigate it.
3. Establish measurable performance, security, and code-quality baselines.
4. Discover problems across every project.
5. Validate findings using multiple sources of evidence.
6. Prioritize issues according to their actual impact.
7. Implement safe and meaningful improvements.
8. Test and validate every significant change.
9. Update relevant documentation.
10. Produce a comprehensive engineering audit report.

**The objective is to leave the Receiving Application repository substantially healthier, more secure, faster to build, easier to maintain, and easier for future developers and AI coding agents to understand.**

This is a full repository engineering initiative, not a superficial code cleanup.

---

# Repository Profile (verified 2026-12-09)

This section outranks every generic assumption later in this prompt. The prompt was written for a generic .NET/WinUI repository; these are the actual facts.

| Item | Actual value |
|---|---|
| Product | MTM Receiving Application — WinUI 3 desktop app for MTM's manufacturing floor |
| Target framework | `net10.0-windows10.0.22621.0`, C# 14, x64 only |
| UI stack | WinUI 3 / Windows App SDK 2.7.0, DevWinUI 11.2.0, CommunityToolkit.Mvvm, `x:Bind` only |
| Architecture | View → ViewModel → Service/MediatR handler → instance DAO → database |
| Data (write) | MySQL 5.7 through stored procedures only |
| Data (read) | Infor Visual (MTMFG) SQL Server, read-only |
| Modules | `Module_Core`, `Module_Shared`, `Module_Receiving`, `Module_LabelPrinting`, `Module_Reconciliation`, `Module_Dunnage`, `Module_Reporting`, `Module_Reprint`, `Module_Scanner`, `Module_ShipRec_Tools`, `Module_Settings.*`, `Module_Volvo` |
| Solution | `MTM_Receiving_Application.slnx` = app + `MTM_Database_Deployment` only |
| Tests | `MTM_Receiving_Application.Tests` — xUnit, FluentAssertions, Moq, Bogus, FsCheck, Verify. **Not in the solution.** |
| Other project | `tools/labelview-parser/LabelViewParser.csproj` |
| Build | `dotnet build MTM_Receiving_Application.slnx` |
| Test build / run | `dotnet build` / `dotnet test` on `MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` |
| Convention gates | `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs`; rules in `docs/development/Application-Conventions.md` |
| AI instructions | `AGENTS.md`, `.github/copilot-instructions.md`, `.github/instructions/**`, `.github/Skills/**`, `.serena/memories/**` |
| Configured MCP | `.mcp.json` = `oraios/serena` (HTTP `127.0.0.1:24300/mcp`), `microsoft-learn`, `context7`, `winapp` |
| Configured extensions | `csharp-xaml-graph` plus `csharp-xaml-graph.profile.json` and its `out/query.js` CLI; MySQL client (`cweijan.vscode-mysql-client2`); SpecKit Companion |
| Database sources of truth | `Database/Database_Deployment/Sql_Files/` (MySQL schema and stored procedures), `Database/InforVisualScripts/`, `Database/Scripts/`, `Database/SyncTool/` |
| Doc homes | `docs/development/` (conventions, change log), `docs/database/`, `docs/help/`, `docs/features/`, `docs/updates/`, `docs/agent-toolkit-book/` (generated), `Module_*/Documentation/`, `specs/` |

## Approval gates

Stop and ask before:

- adding, removing, or upgrading a NuGet package
- changing MySQL schema or any stored procedure (`Database/Database_Deployment/Sql_Files/**`)
- rewiring DI or host base classes (`Infrastructure/DependencyInjection/**`, `App.xaml.cs`)
- broad architecture changes outside the audit's validated scope

## Audit ground rules

- Infor Visual is read-only. Never issue INSERT/UPDATE/DELETE against it.
- MySQL inspection and validation use the `mtm_receiving_application_test` schema through `cweijan.vscode-mysql-client2`, with cleanup of temporary rows.
- The working tree may contain the user's uncommitted changes. Never reset, discard, or overwrite them.
- The solution build does not cover tests. Always build and test the test project path when a change can affect tests.
- The nine convention guards are part of "green": a change that breaks `ConventionGuardTests` is not a valid improvement.
- Prefer the `csharp-xaml-graph` CLI for whole-repo C#/XAML questions before falling back to grep.

---

# Phase 1 — Read Existing Instructions and Discover Available Analysis Tools

Before inspecting source code or modifying the repository, understand the environment established by the preceding Toolchain Onboarding task (Prompt 1). If Prompt 1 has not been run, do the preflight in 1.2 anyway against the tools this repository already has.

## 1.1 Read the existing development and AI documentation

Read, in this order:

1. `README.md` and `.github/README.md`.
2. `AGENTS.md`, then `.github/copilot-instructions.md` (the source of truth).
3. The single matching file under `.github/instructions/` for each area you are about to audit (`architecture`, `database`, `documentation`, `languages`, `quality`, `testing`, `tooling`, `workflow`).
4. `docs/development/Application-Conventions.md` (the nine guarded rules and accepted deviations).
5. `.serena/memories/architectural_patterns.md`, `forbidden_practices.md`, `tech_stack.md`, `dao_best_practices.md`, `database-deployment-migration-mode.md`, `infor_visual_constraints.md`.
6. Tooling guidance: `.github/instructions/tooling/mcp-tooling.instructions.md`, `.github/instructions/tooling/serena/serena.instructions.md`, `.github/instructions/csharp-xaml-graph-ai.instructions.md`.
7. Spec-kit and Companion: `.github/instructions/workflow/spec-kit.instructions.md`, `specs/**` (the active plan is `specs/004-reconciliation-refactor/plan.md`), `.specify/**`.
8. Module docs: `Module_*/Documentation/` (`Overview/About-This-Module.md`, `Changes-and-Decisions/Change-Log.md`, `How-To-Guides/Daily-Tasks.md`, plus any extra files that exist).
9. Database docs: `docs/database/`, `docs/database-object-catalog.md`, `Database/**`, especially `Database/Database_Deployment/Sql_Files/StoredProcedures/**`.

If a previous toolchain pass created `docs/development/developer-toolchain-inventory.md`, `developer-toolchain-compatibility.md`, or `developer-toolchain-setup.md`, read them. If they do not exist, say so and continue; do not fabricate their contents.

Understand:

- How the repository is organized.
- How it is built.
- How it is tested.
- Which tools are available.
- Which MCP servers are configured.
- Which tools require authentication.
- Existing coding conventions.
- Existing architectural requirements.
- Existing documentation standards.

Do not duplicate or contradict existing agent instructions.

## 1.2 Perform a tool preflight

Verify the actual availability and functionality of the tools installed during toolchain onboarding.

Do not assume that a tool is working merely because it appears in an installation inventory.

Check the active agent's available integrations and determine whether each required tool can actually be invoked.

Evaluate what is actually present:

| Tool | Status in this repository | Primary responsibility |
|---|---|---|
| Serena MCP | Configured in `.mcp.json`, HTTP on `127.0.0.1:24300/mcp` | Semantic navigation, symbols, references, source relationships |
| `csharp-xaml-graph` | Configured extension plus `out/query.js` CLI and `csharp-xaml-graph.profile.json` | Whole-repo C#/XAML dependencies, conventions, workflow logic, risks |
| Microsoft Learn MCP | Configured in `.mcp.json` | Current official Microsoft documentation |
| Context7 MCP | Configured in `.mcp.json` | Third-party library documentation |
| WinApp MCP | Configured in `.mcp.json` | Live desktop UI inspection and automation |
| GitHub MCP / `gh` CLI | Agent tool surface and `gh` in the terminal | Issues, PRs, Actions, Dependabot, code scanning |
| MySQL client | `cweijan.vscode-mysql-client2` | Schema and stored-procedure inspection, safe validation against the test schema |
| Roslynator.Analyzers | Already referenced by the projects | C# static analysis during build |
| C# Dev Kit / C# extension | Verify in the current VS Code profile | Project navigation, tests, debugging |
| MSBuild Binlog Analyzer / MCP | Verify; not known to be configured | Build-performance investigation |
| MSBuild Structured Log Viewer | Verify in this environment | Visual examination of binary logs |
| Semgrep | Not part of the toolchain | Security and static analysis |
| SonarQube for IDE / MCP | Not part of the toolchain | Code quality and maintainability |
| CodeQL | Not part of the toolchain | Data-flow security analysis |
| Trivy | Not part of the toolchain | Dependency, secret, misconfiguration, license scanning |
| NDepend MCP | Optional, licensed, not part of the toolchain | Deep architecture and dependency analysis |
| Meziantou.Analyzer | Not referenced | Additional C# analysis (approval required to add) |

For every "not part of the toolchain" row, record "Not installed" and proceed with the tools that exist. Do not claim a scan that could not run. Adding any of them during the audit is an approval-gated change, not a quiet install.

## 1.3 Create an actual tool capability matrix

Create a working inventory for this audit:

| Tool | Available | Functional | Relevant capabilities | Limitations |
|---|---|---|---|---|

Use these statuses:

- Available and tested.
- Available with limitations.
- Installed but not functional.
- Not installed.
- Requires authentication.
- Requires license.
- Incompatible.
- Not relevant to the current investigation.

Test the appropriate harmless functionality:

- Serena: find `ViewModel_Receiving_Workflow` and list references to one of its commands.
- `csharp-xaml-graph`: run `--summary` and `--conventions`, then confirm the counts against a spot-check in source.
- Microsoft Learn MCP: retrieve one current WinUI 3 or .NET 10 topic.
- Context7 MCP: resolve a library already in the project (for example MediatR or CommunityToolkit.Mvvm) and fetch its docs.
- GitHub MCP / `gh`: read recent commits or the open PR list.
- MySQL client: read one stored-procedure definition from `mtm_receiving_application_test`.
- WinApp MCP: attach to the running app only if UI verification is actually needed.
- Binlog analyzer / Structured Log Viewer: inspect `msbuild.binlog` or a freshly generated log.
- Any uninstalled scanner: record "Not installed"; do not simulate results.

Do not fabricate findings from unavailable tools.

## 1.4 Establish tool-selection rules

Use each tool for the type of work it is best suited to.

| Investigation | Primary tools |
|---|---|
| Understand repository architecture | Serena, `csharp-xaml-graph --summary`, project references |
| Locate classes, methods, and references | Serena |
| Understand C#/XAML and module dependencies | `csharp-xaml-graph --findings`, `--search`, `--type` |
| Detect convention drift before changing code | `csharp-xaml-graph --conventions`, then `ConventionGuardTests` |
| Trace a workflow end to end | `csharp-xaml-graph --workflows` / `--sequence`, then Serena |
| Find potential dead code | Serena references, `csharp-xaml-graph`, build diagnostics |
| Measure compilation bottlenecks | Binlog analyzer if installed; otherwise `-bl` plus Structured Log Viewer |
| Inspect detailed build operations | Structured Log Viewer |
| Find vulnerable NuGet packages | `dotnet list package --vulnerable --include-transitive`, NuGet audit |
| Detect security weaknesses | Manual review, analyzers, GitHub code scanning; Semgrep/CodeQL/SonarQube only if installed |
| Investigate SQL and stored-procedure security | Manual review plus MySQL client against the test schema |
| Evaluate code quality | Roslynator.Analyzers and build warnings; SonarQube/Meziantou only if added |
| Evaluate C# implementation patterns | Roslyn analyzers, Serena |
| Research current .NET guidance | Microsoft Learn MCP |
| Research third-party library behavior | Context7 MCP |
| Inspect repository security alerts or Actions | GitHub MCP / `gh` |
| Validate changes | `dotnet build`, `dotnet test`, analyzers, `ConventionGuardTests` |

Use multiple tools when their results provide complementary evidence.

Do not run every tool against every file unnecessarily.

Avoid duplicated scans, redundant diagnostics, and excessive resource consumption.

---

# Phase 2 — Protect the Repository and Establish a Baseline

Before changing any files, inspect the repository's current condition.

## 2.1 Git safety inspection

Inspect:

- Current branch.
- Working tree status.
- Uncommitted modifications.
- Untracked files.
- Recent commits.
- Existing branches.
- Current repository structure.

Use appropriate commands, such as:

```powershell
git status --short
git branch --show-current
git log -10 --oneline
```

Do not discard, overwrite, reset, or modify unrelated user work.

Do not assume the repository is clean.

Identify existing modifications so they can be distinguished from changes made during this audit.

## 2.2 Discover the full repository

Identify every project and component, including:

- Main application.
- Supporting applications.
- Class libraries.
- Shared libraries.
- WinUI 3 components.
- Database projects.
- Data-access libraries.
- Background services.
- Utility projects.
- Test projects.
- Integration tests.
- Benchmark projects.
- Build tooling.
- Code generators.
- Scripts.
- Installer and deployment projects.
- CI/CD workflows.
- Developer tooling.
- Documentation.
- Agent instructions.
- Configuration files.

Do not limit the audit to the main application project.

Follow project references, build dependencies, service registrations, navigation registrations, and other indirect relationships.

Do not assume that all relevant projects are C# or .NET.

Actual project set in this repository:

| Project | Role |
|---|---|
| `MTM_Receiving_Application.csproj` | WinUI 3 app; compiles every `Module_*` folder, `Infrastructure/`, `App.xaml`, `MainWindow.xaml` |
| `MTM_Database_Deployment/MTM_Database_Deployment.csproj` | MySQL deployment tooling; `OldSchema` and `Sql_Files` |
| `MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` | xUnit suite, including the convention guards; outside the solution |
| `tools/labelview-parser/LabelViewParser.csproj` | LabelView `.lbl` parser tool |

Also audit the non-project assets that participate in the build or workflow: `Database/Scripts`, `Database/SyncTool`, `Database/InforVisualScripts`, `tools/spec-kit`, `.specify`, `docs/**`, `.github/**`, `.serena/**`, and the module `Documentation/` folders.

## 2.3 Build a complete project inventory

Record:

| Field | Description |
|---|---|
| Project | Project name |
| Type | Application, library, test, tool, etc. |
| Technology | Language and framework |
| Target Framework | Actual target |
| Dependencies | Project and package dependencies |
| Build Role | How the project participates in the solution |
| Important Responsibilities | Major functionality |
| Initial Health | Initial observations |
| Audit Status | Not Started / In Progress / Completed |

Include projects that appear abandoned or unused until their purpose has been investigated.

## 2.4 Establish a measurable baseline

Useful baseline commands:

```powershell
dotnet restore MTM_Receiving_Application.slnx
dotnet build MTM_Receiving_Application.slnx -bl:artifacts/engineering-audit/solution-build.binlog
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --logger "trx;LogFileName=baseline.trx"
dotnet list MTM_Receiving_Application.csproj package --vulnerable --include-transitive
dotnet list MTM_Receiving_Application.csproj package --outdated
node (Get-ChildItem "$env:USERPROFILE\.vscode\extensions\mtm-local.csharp-xaml-graph-*\out\query.js" | Sort-Object FullName -Descending | Select-Object -First 1).FullName . --summary
```

Capture the following where applicable:

- Solution restore time.
- Clean build time.
- Incremental build time.
- Rebuild time.
- Individual project build times.
- Build errors.
- Build warnings.
- Analyzer findings.
- Vulnerable dependencies.
- Outdated dependencies.
- Static analysis findings.
- Security scanning findings.
- Test results.
- Existing technical debt.
- Documentation problems.

Do not invent baseline numbers.

If something cannot be measured, explicitly record that limitation.

---

# Phase 3 — Understand the Application Architecture

Use semantic navigation and dependency analysis rather than relying exclusively on text searches.

## 3.1 Serena: semantic repository investigation

Use Serena to explore:

- Project entry points.
- Classes and their responsibilities.
- Method definitions and references.
- Call hierarchies.
- Shared functionality.
- Service registrations.
- Dependency injection.
- View-to-ViewModel relationships.
- Navigation relationships.
- Database access.
- Configuration access.
- Event subscriptions.
- Cross-project dependencies.

Trace important business operations from entry point to data access and persistence.

Identify where business logic is duplicated or incorrectly placed.

Use actual symbol references to support claims about code usage.

Start from `.serena/memories/architectural_patterns.md` and `forbidden_practices.md`. They record this repository's actual layering and its known traps (view-model-to-DAO calls, `async void`, static helpers, and the like). A finding that contradicts them should be re-verified against source, not assumed.

Use `csharp-xaml-graph` where the question is broader than one symbol:

- `--summary` for project/module shape
- `--findings` for dependency edges and boundary violations
- `--conventions` for the nine guarded conventions and their deviations
- `--workflows` / `--sequence` for a view → view model → service → DAO trace
- `--risks` for dependency and coupling hot spots
- `--validate-all` before reporting a batch of findings as real

## 3.2 NDepend: architecture and dependency investigation

When available, use NDepend to examine:

- Project dependency relationships.
- Assembly dependency cycles.
- Namespace dependencies.
- Type coupling.
- Method complexity.
- Class size.
- Technical debt.
- Architecture rule violations.
- Potentially unused types and methods.
- Dependency instability.
- Areas of excessive coupling.

Use its code query capabilities where useful.

Do not accept automated code-quality classifications without reviewing the affected source.

NDepend is not part of this repository's toolchain and requires a licence. If it is unavailable, derive the same answers from `csharp-xaml-graph --risks`, `dotnet list <project> reference`, and Serena symbol searches, and state which tool produced each conclusion.

## 3.3 Map the major application workflows

Understand significant workflows before making changes.

Inspect the actual implementation of each module's primary workflow:

| Module | Workflow to trace |
|---|---|
| `Module_Receiving` | Receiving material, bundles, and recording receipts |
| `Module_LabelPrinting` | Printing labels from the app's own layouts under `Labels/` (no LABELVIEW dependency) |
| `Module_Reconciliation` | Receiving Validator — one-day location reconciliation against Infor Visual transfers |
| `Module_Dunnage` | Dunnage workflow |
| `Module_Reprint` | Label reprint |
| `Module_Scanner` | Barcode scanning |
| `Module_ShipRec_Tools` | Shipping and receiving utilities, including customer pull-pack |
| `Module_Reporting` | Reporting |
| `Module_Settings.*` | Settings UI and CQRS-backed settings core (facade, cache, encryption) |
| `Module_Volvo` | Volvo-specific features |
| `Module_Core` / `Module_Shared` | Shell, navigation, shared services, dialogs, printing, helpers |

For each one, trace the same path in this repository: XAML view → view model → service or MediatR handler → instance DAO → MySQL stored procedure, with errors surfaced through `Model_Dao_Result` rather than thrown. Infor Visual reads follow the same path but are read-only.

Trace the workflow through:

1. User interface.
2. ViewModel or controller.
3. Business logic.
4. Service layer.
5. Data-access layer.
6. Database operation.
7. Error handling.
8. User feedback.

Do not assume a workflow exists just because it appears in old documentation.

---

# Phase 4 — Build Performance and Compilation Optimization

<badge>Critical investigation area</badge>

Use the MSBuild Binlog MCP as a primary source of evidence.

Do not guess what is making compilation slow.

## 4.1 Generate build diagnostics

Generate a representative solution build binary log.

For example:

```powershell
dotnet build MTM_Receiving_Application.slnx -bl:artifacts/engineering-audit/solution-build.binlog
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj -bl:artifacts/engineering-audit/tests-build.binlog
```

A stray `msbuild.binlog` sits at the repository root; treat it as a local artifact, not a source of truth. Use an appropriate configuration and the repository's documented build instructions.

Separate:

- Restore.
- Project evaluation.
- Compilation.
- XAML compilation.
- Resource generation.
- Source generation.
- File copying.
- Packaging.
- Custom build targets.

Inspect the resulting log using:

- MSBuild Binlog Analyzer.
- MSBuild Structured Log Viewer.
- MSBuild diagnostic information.

Check whether the MCP integration can answer targeted questions about the build.

## 4.2 Analyze actual bottlenecks

Investigate:

- Slow projects.
- Slow targets.
- Slow tasks.
- Expensive project evaluations.
- Repeated target execution.
- Unnecessary builds of referenced projects.
- Unnecessary NuGet restores.
- Duplicate build operations.
- Unnecessary asset copying.
- Unnecessary code generation.
- Excessive XAML compilation.
- Repeated source-generator work.
- Analyzer overhead.
- Inefficient custom build steps.
- Build properties that prevent incremental execution.

Identify the specific target, project, and operation responsible for meaningful costs.

Do not label a target as problematic solely because it appears frequently. Determine its actual contribution to elapsed time.

## 4.3 Investigate incremental compilation

Review:

- Target inputs and outputs.
- Generated-file handling.
- File timestamps.
- Build target conditions.
- Custom MSBuild targets.
- Pre-build and post-build operations.
- Unnecessary file rewriting.
- Redundant project-wide builds.
- Duplicate resource processing.

Determine why incremental builds may be performing unnecessary work.

## 4.4 Inspect MSBuild configuration

Review what this repository actually has:

- `MTM_Receiving_Application.csproj` (x64 only, `MaxCpuCount=0`, `ProduceReferenceAssembly=false`, `WindowsAppSDKSelfContained=true`, `NoWarn` RCS1060/CS8012).
- `MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` (WinUI test asset wiring, xUnit stack).
- `MTM_Database_Deployment/MTM_Database_Deployment.csproj`.
- `Directory.Build.props` — x64 default, `WindowsSdkPackageVersion` pin for DevWinUI/WinRT compatibility, `DefaultItemExcludes`, and two `NuGetAuditSuppress` advisories with an explanatory comment.
- `appxmanifest.xml`, `Package.appxmanifest`, `app.manifest`, `Assets/**`.
- `.editorconfig`, `.csharpierignore`, `.markdownlint.json`.
- `.config/`, `package.json`/`package-lock.json` if present.
- Any `.props`/`.targets` under `MTM_Database_Deployment/` or `tools/`.

There is no `global.json`, `Directory.Packages.props`, or `Directory.Build.targets`. Their absence is deliberate; do not introduce them as an optimization.

Treat the `WindowsSdkPackageVersion` pin and the `NuGetAuditSuppress` entries as decisions with recorded reasons. Changing either without reproducing the underlying problem and documenting the replacement is a regression, not a cleanup.

Evaluate relevant properties and features, including:

- `BuildInParallel`.
- `UseSharedCompilation`.
- `MaxCpuCount`.
- Project reference behavior.
- Incremental build support.
- Conditional properties.
- Configuration-specific build settings.
- Analyzer execution.
- Generated assets.
- XAML build targets.

Do not add popular MSBuild settings blindly.

Validate every proposed change against actual build behavior.

## 4.5 C# compilation and analyzer optimization

Investigate:

- Analyzer performance.
- Duplicate analyzers.
- Expensive source generators.
- Unnecessary generated code.
- Repeated compilation of shared files.
- Excessive compiler diagnostics.
- Inefficient package references.
- Redundant project references.

Use the analyzers that exist here: `Roslynator.Analyzers` plus the SDK's built-in analyzers and compiler warnings. Meziantou.Analyzer is not referenced and would need approval to add; do not report its absence as a defect.

Compare rule coverage before introducing new analyzers.

Do not disable useful analyzers simply to improve build time.

If analyzer overhead is substantial, identify specific expensive rules and evaluate alternatives.

## 4.6 WinUI 3 and XAML build optimization

Where applicable, examine:

- XAML compilation.
- Resource dictionary processing.
- Generated XAML files.
- Duplicate resource dictionaries.
- Unnecessary custom controls.
- Repeated templates and styles.
- Unnecessary resource inclusion.
- Generated bindings.
- Asset copying.
- Unnecessary visual resources.

Preserve:

- Compiled binding behavior.
- Runtime binding behavior.
- Resource lookup.
- Theme functionality.
- Navigation.
- Existing UI behavior.

Do not simplify XAML by removing functionality.

## 4.7 Dependency and project structure optimization

Use MSBuild and NDepend information to find:

- Unnecessary project references.
- Excessive dependency chains.
- Circular dependencies.
- Repeated compilation of shared code.
- Large projects containing unrelated responsibilities.
- Redundant shared libraries.
- Packages referenced unnecessarily.
- Unnecessary analyzer dependencies.

Do not split projects merely to create smaller projects.

Only recommend structural changes that offer a meaningful architectural or build-performance benefit.

## 4.8 Measure improvements

After implementing changes, repeat representative builds.

Compare:

| Metric | Before | After | Difference |
|---|---:|---:|---:|
| Restore time | | | |
| Clean build | | | |
| Incremental build | | | |
| Rebuild | | | |
| Slowest project | | | |
| Major build target | | | |

Document configuration, environment, and build differences that could influence the measurements.

Only claim improvements supported by actual results.

---

# Phase 5 — Comprehensive Security and Vulnerability Assessment

Use the installed security tools together with targeted manual code investigation.

Do not rely on one scanner.

Availability note: Semgrep, CodeQL, SonarQube, and Trivy are **not** part of this repository's toolchain today. Run each only if it is actually installed; otherwise record the gap and rely on manual review, Roslynator diagnostics, `dotnet list package --vulnerable`, and GitHub code scanning. Never describe a scan that did not run.

## 5.1 Dependency vulnerabilities

Run appropriate dependency auditing for every applicable project.

For .NET, run per project because the solution omits the tests:

```powershell
dotnet list MTM_Receiving_Application.csproj package --vulnerable --include-transitive
dotnet list MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj package --vulnerable --include-transitive
dotnet list MTM_Database_Deployment/MTM_Database_Deployment.csproj package --vulnerable --include-transitive
dotnet list MTM_Receiving_Application.csproj package --outdated
```

Use the current supported syntax for the installed SDK. Note that `Directory.Build.props` deliberately suppresses two `System.Security.Cryptography.Pkcs` advisories with a written reason; verify that reasoning still holds rather than re-reporting them as unresolved findings.

Use Trivy to inspect repository manifests, lock files, configuration files, and other supported dependencies.

Use GitHub MCP to examine applicable Dependabot and code-scanning alerts where repository permissions permit.

For each issue, record:

- Package.
- Installed version.
- Affected project.
- Vulnerability identifier.
- Severity.
- Vulnerable version range.
- Fixed version.
- Transitive or direct dependency.
- Available mitigation.
- Compatibility implications.

Do not indiscriminately upgrade everything.

Prioritize confirmed vulnerabilities and compatible security fixes.

## 5.2 Semgrep security analysis

Run relevant maintained Semgrep security rules against the source code.

Use appropriate C# and other relevant language rules.

Investigate findings involving:

- SQL injection.
- Command injection.
- Path traversal.
- Unsafe deserialization.
- Improper validation.
- Hardcoded secrets.
- Weak cryptography.
- Insecure configuration.
- Sensitive data exposure.
- Incorrect error handling.
- Authentication and authorization problems.

Review findings individually.

Do not treat a pattern match as a confirmed vulnerability until its actual data flow and execution context have been investigated.

## 5.3 CodeQL security analysis

Use CodeQL for deeper investigation where supported.

Prioritize:

- User-controlled input reaching SQL execution.
- Untrusted input reaching file operations.
- Unsafe process execution.
- Dangerous deserialization.
- Information leakage.
- Authentication and authorization weaknesses.
- Data-flow issues.
- Security-sensitive configuration.

Verify the actual analysis mode and coverage.

Document any source files, projects, or workflows that CodeQL could not analyze.

Do not report a successful full-repository analysis if only a subset was processed.

## 5.4 SonarQube security and quality analysis

Use available SonarQube analysis to examine:

- Bugs.
- Vulnerabilities.
- Security hotspots.
- Code smells.
- Complexity.
- Maintainability.
- Duplication.
- Reliability issues.

Investigate reported findings in the actual implementation.

Distinguish confirmed vulnerabilities from security hotspots that require human review.

Do not treat every code smell as a security flaw.

## 5.5 Trivy repository scans

Use Trivy for applicable scanning categories:

- Vulnerabilities.
- Secrets.
- Misconfigurations.
- Licenses.

Example:

```powershell
trivy fs --scanners vuln,misconfig,secret,license .
```

Adjust the scanner options based on the installed version and actual repository needs.

Investigate results, including potential false positives.

Do not expose discovered secrets in reports, logs, or agent responses.

## 5.6 Application-level security

Perform a manual security review in addition to automated analysis.

Investigate:

- SQL injection.
- Unsafe SQL string concatenation.
- Missing input validation.
- Unsafe dynamic SQL identifiers.
- Command injection.
- Path traversal.
- Insecure file operations.
- Unsafe serialization.
- Weak cryptographic practices.
- Hardcoded credentials.
- Sensitive information in logs.
- Sensitive data exposed in exceptions.
- Insecure authentication.
- Missing authorization checks.
- Improper session handling.
- Unsafe network communication.
- Insecure defaults.
- Improper permission boundaries.

Use current OWASP recommendations and official Microsoft security documentation.

Use Microsoft Learn MCP for relevant current .NET and Windows security guidance.

## 5.7 Database and MySQL security

Inspect the actual database implementation.

Investigate:

- Parameterized queries.
- Stored procedures.
- Dynamic SQL.
- Database permissions.
- Connection strings.
- Connection lifecycle.
- Transaction behavior.
- Exception handling.
- Sensitive data storage.
- Data validation.
- Database migrations.
- Schema compatibility.
- Concurrent operations.

Repository-specific database facts:

- MySQL 5.7 is the write store. Every write goes through a stored procedure; raw MySQL SQL in C# is a violation, not a style preference.
- Stored procedures and schema live in `Database/Database_Deployment/Sql_Files/` and are the source of truth. Changing either is approval-gated.
- Infor Visual (MTMFG) on SQL Server is read-only. Any INSERT/UPDATE/DELETE there is a policy violation.
- Reads of Infor Visual should be backed by the reference files under `Database/InforVisualScripts/` and `docs/development/InforVisual/`, and filtered on indexed columns with a tight date range (`CUST_BOOK_DEL`, `WIP_ISSUE_DETAIL`, `INVENTORY_TRANS` are the large tables).
- Safe validation uses the `mtm_receiving_application_test` schema through `cweijan.vscode-mysql-client2`, with temporary rows removed.

Do not upgrade the production database as part of this audit.

Do not run destructive queries.

Do not access production data without explicit authorization.

Use only the approved test schema for inspection and validation.

## 5.8 Receiving inventory integrity

Give particular attention to inventory and receiving workflows.

Investigate:

- Duplicate receiving transactions.
- Duplicate inventory records.
- Incorrect quantities.
- Partial updates.
- Lost updates.
- Incorrect transaction ordering.
- Invalid state transitions.
- Missing transaction boundaries.
- Concurrent modifications.
- Race conditions.
- Inconsistent database and UI states.
- Incorrect rollback behavior.
- Improper transfer handling.
- Incorrect removal behavior.

Apply this to the modules that actually move quantities: `Module_Receiving` (receipts and bundles), `Module_Reconciliation` (one-day location reconciliation against Infor Visual transfers), `Module_Dunnage`, `Module_ShipRec_Tools`, and the settings that drive locations and printers. Concurrency here is the manufacturing-floor reality: multiple stations can touch the same part and location.

Verify that security or performance improvements do not compromise inventory accuracy.

## 5.9 Security severity and confidence

Classify findings using:

- Critical.
- High.
- Medium.
- Low.
- Informational.

Also record confidence:

- Confirmed.
- Strong Evidence.
- Needs Investigation.
- False Positive.

A scanner finding is not automatically a confirmed vulnerability.

Provide source locations and the relevant evidence.

Never reproduce the actual value of a discovered secret.

---

# Phase 6 — Code Quality, Reliability, and Architecture Audit

Use SonarQube, Serena, NDepend, Roslyn analyzers, and targeted source inspection.

## 6.1 Investigate code quality problems

Look for:

- Duplicate business logic.
- Large methods.
- Excessively large classes.
- God objects.
- Deeply nested logic.
- Excessive conditional complexity.
- Poor naming.
- Magic numbers.
- Hardcoded values.
- Poor separation of responsibilities.
- Unnecessary abstraction.
- Excessive coupling.
- Incorrect architectural boundaries.
- Inconsistent validation.
- Inconsistent error handling.
- Inconsistent logging.
- Unnecessary global state.
- Redundant helper functions.
- Unnecessary static classes.
- Unnecessary interfaces.

Use complexity metrics and source-level investigation to identify meaningful problems.

Do not mechanically refactor every method that looks different.

Focus on real maintenance and reliability issues.

## 6.2 Architecture and project boundaries

Use NDepend where available and MSBuild/Serena otherwise.

Investigate:

- Circular dependencies.
- Incorrect layer dependencies.
- UI projects directly performing database responsibilities.
- Business logic embedded in inappropriate layers.
- Repeated implementations of shared services.
- Excessive cross-project coupling.
- Unnecessary shared libraries.
- Inconsistent interfaces.
- Misplaced responsibilities.
- Architectural rules that are violated.

The intended boundaries in this repository:

- View → ViewModel → Service or MediatR handler → instance DAO → database.
- Services hold business logic; `.xaml.cs` holds only UI plumbing.
- DI registration belongs in `Infrastructure/DependencyInjection/*`, not `App.xaml.cs`.
- Module-to-module access follows `.github/instructions/architecture/module-coupling-constraints.instructions.md`; shared types belong in `Module_Core` or `Module_Shared`, not in a feature module.
- MySQL writes go through stored procedures; Infor Visual access is read-only.

A boundary violation is a genuine finding. A module that happens to be large is not, on its own.

Understand the existing architecture before proposing modifications.

Avoid speculative large-scale restructuring.

## 6.3 C# implementation problems

Investigate:

- Incorrect `async`/`await`.
- Blocking `.Result` and `.Wait()`.
- Unnecessary `Task.Run`.
- Unobserved background tasks.
- Missing cancellation tokens.
- Deadlocks.
- Unnecessary allocations.
- Excessive object creation.
- Incorrect disposal.
- Event-handler memory leaks.
- Resource leaks.
- Inefficient collection usage.
- Incorrect exception propagation.
- Swallowed exceptions.
- Unnecessary catch-all exception blocks.
- Incorrect retry behavior.

Use analyzers to discover patterns and semantic navigation to understand their actual use.

Repository-specific violations to check explicitly (each is either guarded or documented in `docs/development/Application-Conventions.md`):

- View model calling a `Dao_*` or `Helper_Database_*` type directly.
- Business logic in `.xaml.cs`.
- Runtime `{Binding}` instead of `x:Bind`.
- Task-returning methods without the `Async` suffix (MediatR `Handle` excepted).
- `async void` on a view model method.
- Full `ObservableCollection` rebuilds done with `Clear()` + `Add` instead of replacing the instance.
- Blocking the UI thread with `.Result` / `.Wait()` on database or file I/O.
- Numeric `FontSize`, off-ladder spacing, or a literal `#RRGGBB` colour in a page.
- Non-file-scoped namespaces, or private fields without the `_camelCase` / `s_camelCase` convention.

## 6.4 Application reliability

Review:

- Logging.
- Diagnostics.
- Error propagation.
- User feedback.
- Background processing.
- Cancellation behavior.
- File and stream management.
- Database connections.
- Transaction lifecycle.
- Validation.
- Retry logic.
- Startup and shutdown.

Identify failures that could result in lost data, inaccurate inventory, unresponsive UI, or confusing user experiences.

Prioritize data integrity and reliability over cosmetic refactoring.

## 6.5 Resource and memory management

Investigate:

- Undisposed resources.
- Event subscription leaks.
- Long-lived references.
- Unnecessary caching.
- Incorrect cache invalidation.
- Excessive memory allocations.
- Unnecessary data duplication.
- Large retained collections.
- Inefficient data loading.
- Unnecessary background work.

Only introduce caching, pooling, or similar optimizations when measurable benefits are expected.

---

# Phase 7 — Dead Code and Unnecessary Repository Content

This phase requires particularly careful investigation.

Use Serena for actual symbol references, NDepend for candidate dead-code and dependency analysis when available, and manual investigation for runtime references.

## 7.1 Identify potential dead code

Investigate:

- Unused classes.
- Unused methods.
- Unused properties.
- Unused fields.
- Unused interfaces.
- Unused extensions.
- Unused event handlers.
- Unused services.
- Unused controls.
- Unused ViewModels.
- Unused utilities.
- Unused constants.
- Unused enums.
- Unused resources.
- Unused configuration options.

Use semantic searches rather than relying exclusively on text matches.

## 7.2 Investigate indirect usage

Before removing anything, investigate references through:

- Reflection.
- Dependency injection.
- XAML bindings.
- Resource dictionaries.
- Runtime navigation.
- Serialization.
- Configuration.
- Attributes.
- Source generators.
- Runtime discovery.
- String-based registrations.
- Database or external integration references.
- Build and deployment scripts.

A method with no direct references is not necessarily dead code.

A class absent from an obvious call hierarchy may still be discovered dynamically.

## 7.3 Identify redundant files and assets

Search for:

- Duplicate source files.
- Duplicate images.
- Unused icons.
- Unused XAML resources.
- Abandoned experimental files.
- Redundant scripts.
- Obsolete configuration.
- Old exports.
- Temporary files.
- Stale backups.
- Duplicate documentation.
- Unnecessary committed build artifacts.

Investigate each candidate before removal.

## 7.4 Remove code safely

Only remove content when its obsolete or unused status is sufficiently established.

For each meaningful removal:

1. Identify the candidate.
2. Examine semantic references.
3. Inspect indirect references.
4. Check project and build usage.
5. Check tests.
6. Review relevant Git history.
7. Remove in a controlled batch.
8. Build affected projects.
9. Run relevant tests.
10. Verify there are no regressions.

Preserve:

- Database migrations.
- Historical implementation records.
- Necessary deployment scripts.
- Useful troubleshooting information.
- Important sample configurations.
- Reference documentation.

Do not delete historical information merely because it is old.

---

# Phase 8 — Dependency and Development Infrastructure Audit

## 8.1 NuGet dependencies

Inspect direct and transitive package references across every project.

Use:

- NuGet audit.
- Trivy.
- Existing package management configuration.
- SonarQube diagnostics where relevant.
- Official NuGet package documentation.

Identify:

- Vulnerable packages.
- Outdated packages.
- Deprecated packages.
- Unsupported packages.
- Unnecessary packages.
- Duplicate packages.
- Inconsistent versions.
- Packages used for only minor functionality.
- Unnecessary transitive dependencies.

For significant updates, review release notes and compatibility.

## 8.2 Frameworks and SDKs

Inspect:

- `.NET` target frameworks.
- Installed SDK versions.
- `global.json`.
- Runtime requirements.
- MSBuild compatibility.
- Windows SDK requirements.
- WinUI 3 version.
- Windows App SDK dependencies.

Distinguish a developer SDK update from an application target-framework update.

Do not change the application's target framework without evaluating runtime, deployment, library, and compatibility consequences.

## 8.3 Existing tooling

Examine the toolchain created during the onboarding task.

Identify:

- Tools that provide no meaningful value.
- Conflicting extensions.
- Duplicate analyzers.
- Unnecessary MCP servers.
- Inefficient tool startup.
- Broken integrations.
- Outdated dependencies.
- Excessive diagnostic overhead.

Recommend changes only when they improve the overall development workflow.

Do not install additional tools simply to increase the number of installed tools.

## 8.4 Build pipeline and automation

This repository currently has **no GitHub Actions workflows** under `.github/workflows/`. Do not report CI findings that do not exist; instead assess the local pipeline that stands in for CI:

- `dotnet build MTM_Receiving_Application.slnx`
- `dotnet build` and `dotnet test` on `MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
- `ConventionGuardTests` as the mechanical convention gate
- CSharpier as the formatter: `.config/dotnet-tools.json` pins `csharpier` 1.2.5, so `dotnet tool restore` then `dotnet csharpier check .` (or `dotnet csharpier .`) is the formatting path; `.csharpierignore` defines scope
- Markdown lint configuration in `.markdownlint.json`
- `docs/agent-toolkit-book/check-drift.py` for generated-doc drift

If the audit recommends adding CI, treat it as a proposal with its own approval, not an implicit change. Use GitHub MCP / `gh` to inspect whatever repository metadata actually exists.

---

# Phase 9 — Comprehensive Documentation Audit

Use Serena to validate documentation references against source code, Microsoft Learn MCP for technical verification, and GitHub history where relevant.

## 9.1 Discover all documentation

Inspect:

- README files.
- Markdown files.
- Developer guides.
- Setup instructions.
- Architecture documents.
- Database documentation.
- API documentation.
- Configuration documentation.
- Deployment instructions.
- Troubleshooting guides.
- Code comments.
- XML documentation.
- Agent instruction files.
- Prompt files.
- Skills.
- Feature specifications.
- Design documentation.
- Implementation plans.
- Changelogs.
- Historical records.

Actual documentation set in this repository:

- Root: `README.md`, `AGENTS.md`, `CHANGELOG.md`, and the three `Prompt*.md` files.
- `docs/development/` — `Application-Conventions.md`, `Change-Log.md`, `Debugging-Desktop-Apps.md`, `Spec-Kit-Setup.md`, plus subfolders (`InforVisual`, `LabelView`, `MTM_Waitlist_Application`, `GoogleSheetsVersion`).
- `docs/database/`, `docs/database-object-catalog.md`, `docs/features/`, `docs/help/`, `docs/reference/`, `docs/labelview/`, `docs/specs/`, `docs/prompts/`, `docs/updates/`.
- `docs/agent-toolkit-book/` — generated; verify it was rebuilt from sources, not hand-edited.
- `Module_*/Documentation/` — must contain `Overview/About-This-Module.md`, `Changes-and-Decisions/Change-Log.md`, `How-To-Guides/Daily-Tasks.md`, each with a `Last Updated: YYYY-MM-DD` line in the first five lines.
- `.github/` — `copilot-instructions.md`, `README.md`, `instructions/**`, `Skills/**`, `prompts/**`, `agents/**`, `hooks/**`.
- `specs/**` and `.specify/**`.

## 9.2 Find outdated documentation

Investigate content that:

- Describes removed functionality.
- References deleted projects.
- References incorrect directories.
- Uses outdated commands.
- Uses outdated dependency versions.
- Describes obsolete architecture.
- Describes incorrect database schemas.
- Contains broken links.
- References unavailable tools.
- Contains incorrect configuration names.
- Describes incomplete functionality as completed.
- Contradicts actual implementation.
- Duplicates maintained documentation.

Distinguish historical documentation from current instructions.

## 9.3 Validate documentation accuracy

Compare important documentation against the actual implementation.

Validate:

- Project names.
- Folder structures.
- Framework versions.
- Package versions.
- Build commands.
- Test commands.
- Database tables.
- Configuration keys.
- Environment variables.
- Application workflows.
- Feature behavior.
- Architecture descriptions.

Use authoritative Microsoft documentation for technical guidance where applicable.

Do not update technical instructions using outdated online examples.

## 9.4 Agent documentation

Inspect AI-related instructions for:

- Outdated tools.
- Invalid MCP server names.
- Unsupported commands.
- Incorrect project paths.
- Obsolete implementation conventions.
- Contradictory instructions.
- Duplicate instructions.
- Misleading architecture descriptions.

Ensure future agents are directed toward the actual installed tools and current architecture.

Avoid unnecessarily expanding agent instruction files.

Maintain a clear authoritative source of truth.

---

# Phase 10 — Test Quality and Coverage Assessment

Use C# Dev Kit, the existing test infrastructure, and appropriate command-line tooling.

## 10.1 Test inventory

Identify:

- Unit tests.
- Integration tests.
- UI tests.
- Database tests.
- Performance tests.
- Security tests.
- Test utilities.
- Test fixtures.
- Shared test infrastructure.

Document what is actually tested.

This repository's test stack and conventions:

- xUnit, FluentAssertions, Moq, Bogus, FsCheck, and Verify.
- Names: `MethodName_ShouldResult_WhenCondition` (three underscore parts; never invent a `_When…` from nothing).
- Integration tests use `IAsyncLifetime`; test data is prefixed `TEST-`.
- View models with only `IMediator` are unit-testable; view models with concrete services are integration tests; handlers with concrete DAOs are integration tests; DAOs are integration tests.
- `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs` is a permanent suite, not scaffolding.

## 10.2 Identify important coverage gaps

Prioritize:

- Receiving operations and bundle capture.
- Quantity calculations.
- Inventory updates and reconciliation against Infor Visual transfers.
- Transfers, dunnage, and material removal.
- Database transactions and stored-procedure contracts.
- Error recovery and `Model_Dao_Result` handling.
- Concurrent operations.
- Input validation (FluentValidation validators).
- Label generation and printing.
- Settings persistence and encryption.
- Important business rules.

Identify missing tests for significant data-integrity and security-sensitive workflows.

## 10.3 Review test quality

Look for:

- Flaky tests.
- Duplicate tests.
- Tests with no meaningful assertions.
- Obsolete tests.
- Excessively slow initialization.
- Missing error-path tests.
- Missing concurrency tests.
- Tests coupled unnecessarily to implementation details.

Do not remove tests merely because they are slow.

Determine whether they provide meaningful coverage.

## 10.4 Add tests where justified

Write tests for high-impact bugs or changes when appropriate.

Use the existing testing frameworks and established patterns.

Do not create an unnecessary testing architecture.

Do not run destructive test cases against production systems.

Use approved local test databases and isolated fixtures.

---

# Phase 11 — Prioritize and Implement Improvements

After completing discovery and baseline measurements, organize the findings by severity, confidence, and impact.

## 11.1 Priority categories

| Priority | Definition |
|---|---|
| P0 | Critical security vulnerability, serious data integrity problem, or major reliability failure |
| P1 | High-impact vulnerability, build bottleneck, or significant reliability problem |
| P2 | Meaningful maintainability, performance, architecture, or documentation improvement |
| P3 | Moderate cleanup, redundant dependency, or consistency improvement |
| P4 | Optional enhancement or low-impact technical debt |

Also evaluate:

- Confidence.
- Expected benefit.
- Implementation difficulty.
- Regression risk.
- Dependencies.
- Measurability.

Do not classify a speculative concern as a confirmed vulnerability.

## 11.2 Separate findings from recommendations

For every significant issue, identify whether it is:

- Confirmed problem.
- Strongly supported concern.
- Potential improvement.
- Requires investigation.
- False positive.

Do not mix subjective preferences with verified defects.

## 11.3 Recommended implementation order

Adjust based on repository-specific dependencies.

Recommended order:

1. Critical security fixes.
2. Data integrity fixes.
3. High-impact reliability issues.
4. Vulnerable dependency remediation.
5. High-impact build optimizations.
6. Major code-quality and architecture fixes.
7. Verified dead-code removal.
8. Unnecessary dependency removal.
9. Documentation modernization.
10. Development tooling improvements.
11. Minor cleanup.

## 11.4 Controlled implementation batches

Implement related changes in manageable batches.

After each meaningful batch:

- Inspect the diff.
- Build affected projects.
- Run relevant tests.
- Run applicable analyzers.
- Run relevant security checks.
- Verify behavior.
- Update the audit report.

Do not make hundreds of unrelated modifications without intermediate validation.

## 11.5 Preserve working architecture

Do not:

- Rewrite functioning projects without justification.
- Remove features to simplify code.
- Upgrade every package indiscriminately.
- Disable useful analyzers.
- Suppress warnings without understanding them.
- Remove tests to improve build speed.
- Delete potentially referenced code without investigation.
- Change public APIs without evaluating consumers.
- Change database schemas without a migration plan.
- Modify production database contents.
- Introduce unnecessary dependencies.
- Perform unrelated UI redesigns.
- Rewrite the entire application architecture.

Focus on the engineering health of the existing implementation.

## 11.6 Preserve unrelated work

Do not overwrite user modifications.

Do not reset branches or working trees.

Avoid irreversible operations.

If a change cannot be safely completed, document the problem and recommended remediation.

---

# Phase 12 — Validate Every Improvement

Use the specialized tooling established during onboarding.

## 12.1 Build validation

For affected projects:

- Restore.
- Build.
- Rebuild when appropriate.
- Check compiler warnings.
- Check XAML errors.
- Check analyzer diagnostics.
- Check project references.
- Check resource loading.
- Check generated code.

Run a full solution build after significant batches.

## 12.2 Security validation

Repeat whichever are installed:

- NuGet vulnerability scans.
- Trivy scans.
- Semgrep scans.
- CodeQL analyses.
- SonarQube analyses.
- Roslynator and compiler diagnostics.

Compare the findings with the baseline.

Verify that remediations actually resolve the reported issues.

Document scanners that were unavailable or could not fully analyze the repository.

## 12.3 Code quality validation

Use:

- Serena for symbol and reference checks.
- NDepend for architecture and dependency analysis where available.
- SonarQube for code-quality findings.
- Meziantou.Analyzer and other configured analyzers.
- Existing unit and integration tests.

Check for newly introduced problems.

## 12.4 Build performance validation

Repeat the representative build measurements.

Use fresh and incremental build conditions where appropriate.

Use new binary logs to confirm which targets improved or regressed.

Do not report timing changes caused by unrelated environmental differences as code improvements.

## 12.5 Application validation

Where the environment supports it, verify:

- Application startup.
- Navigation.
- Important receiving workflows.
- Data entry.
- Inventory operations.
- Database access.
- Error handling.
- Label generation.
- Reporting.
- Theme behavior where relevant.

Do not claim visual or operational verification that was not performed.

---

# Phase 13 — Update Engineering Documentation

Update documentation based on verified implementation changes.

Do not write speculative documentation.

## 13.1 Engineering audit report

Recommended location:

`docs/development/repository-engineering-audit.md`

`docs/development/` is the repository's established home for engineering process documents (`Application-Conventions.md`, `Change-Log.md`). Follow `.github/instructions/documentation/markdown-style.instructions.md`, and add a dated entry to `docs/development/Change-Log.md`.

Include:

- Executive summary.
- Complete project inventory.
- Architecture findings.
- Build performance baseline.
- Build performance improvements.
- Security findings.
- Vulnerability remediation.
- Code-quality findings.
- Reliability improvements.
- Dead-code removals.
- Dependency changes.
- Documentation audit.
- Testing improvements.
- Remaining technical debt.

## 13.2 Build performance report

Recommended location:

`docs/development/build-performance-analysis.md`

Document:

- Baseline build times.
- Build diagnostics methodology.
- Slow projects.
- Slow targets.
- Repeated work.
- Applied optimizations.
- Before-and-after measurements.
- Remaining bottlenecks.

Include references to binary logs only when those files are intentionally retained and suitable for the repository.

Do not commit sensitive or unnecessarily large build logs.

## 13.3 Security assessment

Recommended location:

`docs/development/security-assessment.md`

Document:

- Scanning tools used.
- Coverage and limitations.
- Confirmed vulnerabilities.
- Security weaknesses.
- Severity.
- Remediation.
- Outstanding findings.
- Dependency security status.

Never include actual secrets or credentials.

## 13.4 Technical debt register

Recommended location:

`docs/development/technical-debt-register.md`

Include:

- Finding.
- Affected projects.
- Priority.
- Confidence.
- Impact.
- Recommendation.
- Deferred reason.
- Suggested future action.

## 13.5 Documentation cleanup

Update or consolidate existing documentation where necessary.

Preserve useful historical records.

Remove obsolete instructions only when they have been confirmed as obsolete.

Do not create duplicate documents containing the same audit findings.

## 13.6 AI agent instructions

Update relevant AI agent instructions to reflect meaningful architectural or tooling changes.

Do not unnecessarily repeat the entire audit report inside agent instruction files.

Ensure future agents can discover:

- Updated architecture.
- Changed build instructions.
- Changed dependencies.
- Updated coding conventions.
- New tests.
- Important security requirements.
- Updated tool usage.

---

# Phase 14 — Final Repository Health Assessment

After implementation, perform one final pass over the entire repository.

Confirm that every discovered project has been addressed.

## 14.1 Final project inventory

Every project must receive a clear status:

- Audited.
- Audited and improved.
- Audited; no changes required.
- Partially audited.
- Unable to audit, with reason.

Do not silently skip projects.

## 14.2 Before-and-after performance

Provide actual measured comparisons:

| Metric | Before | After | Difference |
|---|---:|---:|---:|
| Clean build | | | |
| Incremental build | | | |
| Restore | | | |
| Build warnings | | | |
| Build errors | | | |
| Slowest project | | | |

Include only measurements actually obtained.

## 14.3 Security results

Report:

- Confirmed vulnerabilities found.
- Critical vulnerabilities remediated.
- High vulnerabilities remediated.
- Medium vulnerabilities remediated.
- Remaining vulnerabilities.
- Potential weaknesses.
- False positives.
- Security tools used.
- Scanning coverage limitations.

Do not claim the repository is completely secure simply because the scanners returned no findings.

## 14.4 Code quality results

Report:

- Major code-quality problems addressed.
- Architecture improvements.
- Dead code removed.
- Duplicate implementations consolidated.
- Unnecessary dependencies removed.
- Reliability improvements.
- Tests added or improved.
- Remaining technical debt.

## 14.5 Documentation results

Report:

- Documentation updated.
- Documentation consolidated.
- Obsolete instructions removed.
- Agent instructions improved.
- Broken references corrected.
- Remaining gaps.

---

# Required Finding Format

Use this format for every significant finding.

**Finding:** Brief description.

**Affected Projects:** Project and file names.

**Category:** Security / Performance / Code Quality / Architecture / Dead Code / Dependencies / Documentation / Testing.

**Priority:** P0 / P1 / P2 / P3 / P4.

**Severity:** Critical / High / Medium / Low / Informational.

**Confidence:** Confirmed / Strong Evidence / Needs Investigation / False Positive.

**Evidence:** Tool findings, source references, build diagnostics, or test results.

**Problem:** Explain the actual issue.

**Impact:** Explain why it matters.

**Recommendation:** Describe the improvement.

**Implementation:** What was changed, or why it was not changed.

**Validation:** How the result was verified.

**Expected Benefit:** Practical or measurable improvement.

---

# Important Rules for Using the Specialized Tools

1. Use Serena for semantic navigation and actual source references rather than relying entirely on text search.
2. Use `csharp-xaml-graph` for whole-repo dependency, convention, workflow, and risk questions before broader grep.
3. Use MSBuild binary logs to establish actual compilation bottlenecks.
4. Use NDepend only if it is licensed and installed; otherwise pair `csharp-xaml-graph --risks` with project references.
5. Use Semgrep, CodeQL, SonarQube, and Trivy only if they are actually installed; otherwise record the gap and rely on manual review, analyzers, and GitHub code scanning.
6. Use Roslynator analyzers and build diagnostics for actionable C# findings.
7. Use `ConventionGuardTests` as the authoritative convention check.
8. Use Microsoft Learn MCP for current Microsoft guidance and Context7 MCP for third-party library behavior.
9. Use GitHub MCP / `gh` for available repository and security information.
10. Use the Structured Log Viewer to investigate detailed build behavior when needed.
11. Use WinApp MCP only when live UI behavior must be observed.
12. Use the test project (`MTM_Receiving_Application.Tests`) to validate behavior; the solution does not include it.
13. Cross-check important findings with source code or independent evidence.
14. Document any tool that fails or cannot provide the expected capability.
15. Do not confuse an automated finding with a verified defect.
16. Do not use every tool on every problem. Select the most relevant tools.

---

# Mandatory Safety and Quality Requirements

- Never expose discovered secrets.
- Never scan or modify production systems without explicit authorization.
- Never run destructive SQL.
- Never delete code based exclusively on a text-search result.
- Never delete files without investigating indirect references.
- Never disable useful security protections to improve build performance.
- Never suppress compiler warnings without understanding them.
- Never change framework targets unnecessarily.
- Never upgrade dependencies without reviewing compatibility.
- Never remove tests to improve build speed.
- Never claim a scanner analyzed code it could not access.
- Never claim an unmeasured performance improvement.
- Never fabricate test results.
- Never make changes that overwrite unrelated user work.
- Never perform an unrelated UI redesign.
- Preserve existing application functionality and data integrity.
- Never write to Infor Visual (MTMFG). It is read-only by policy, not by lack of permissions.
- Never introduce raw MySQL SQL in C#, and never change a stored procedure or schema without approval.
- Never add, remove, or upgrade a NuGet package without approval.
- Never leave `ConventionGuardTests` failing, and never edit a test to make a convention violation pass.
- Never present a solution build as test validation; build and run `MTM_Receiving_Application.Tests` explicitly.
- Never update a `Module_*/Documentation/` file without refreshing its `Last Updated` date and Change-Log entry.
- Never hand-edit generated `docs/agent-toolkit-book/` HTML.
- Keep changes controlled, reviewable, and reversible.

---

# Execution Instructions

Work through the phases systematically.

Do not stop after creating an inventory or an audit report.

The assignment requires actual investigation and implementation of safe improvements.

If the repository is too large for one pass, work through it in organized batches, maintaining an audit status for every project and category.

Do not silently omit difficult projects or findings.

If a task cannot be completed because of missing permissions, licensing, unavailable environments, or compatibility problems, document the limitation and provide a concrete next step.

Prioritize verified, high-impact improvements over large quantities of cosmetic changes.

Continue until every project has been inspected and every major audit category has been addressed.

---

# Definition of Done

The assignment is complete only when:

- Every project has been inventoried and audited.
- Repository architecture is understood.
- Specialized tools have been used where available and relevant.
- Build-performance baselines have been measured.
- Compilation bottlenecks have been investigated.
- Security scans have been executed.
- Important vulnerabilities have been investigated.
- Code quality has been examined.
- Potential dead code has been verified.
- Unnecessary dependencies have been evaluated.
- Documentation has been reviewed.
- Tests have been assessed and improved where appropriate.
- Safe, meaningful improvements have been implemented.
- Changes have been validated with `dotnet build MTM_Receiving_Application.slnx` **and** build/test of `MTM_Receiving_Application.Tests`, including `ConventionGuardTests`.
- No MySQL stored procedure, schema object, or Infor Visual object was changed without approval.
- No NuGet dependency was added or upgraded without approval.
- Before-and-after measurements have been documented.
- Remaining technical debt has been recorded in `docs/development/technical-debt-register.md`.
- The engineering audit report has been completed in `docs/development/`.

**The ultimate goal is to use the newly established AI development toolchain to turn this Receiving Application repository into a better-engineered, more secure, faster, more reliable, and more maintainable application.**

Do not optimize for the number of files changed, the number of findings generated, or the number of tools invoked.

Optimize for measurable engineering improvement, verified correctness, and preservation of existing application behavior.

Begin with repository safety inspection, documentation review, tool preflight, and project inventory. Then proceed through the complete audit and remediation workflow.