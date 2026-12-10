# Agent Prompt: Complete AI Developer Toolchain Research, Installation, Compatibility Audit, Configuration & Validation

## Mission

Perform a comprehensive research, installation, updating, configuration, and validation project for the AI development environment used to develop this Receiving Application.

The goal is to equip the AI coding agent with the best compatible tools available for:

- Understanding large codebases.
- Navigating relationships between projects, classes, methods, and dependencies.
- Improving compilation and build performance.
- Finding security vulnerabilities.
- Identifying bad code and potential bugs.
- Finding verified dead code and unused dependencies.
- Evaluating architecture and technical debt.
- Analyzing project dependencies.
- Reviewing documentation.
- Researching current development practices.
- Improving code quality.
- Testing and validating changes.
- Keeping the development environment healthy and current.

This assignment includes both:

1. Installing and configuring the recommended new tools.
2. Auditing and improving the tools, extensions, MCP servers, SDKs, packages, configurations, and AI-agent instructions that already exist in the environment and repository.

**Do not assume the existing development environment is current, correctly configured, compatible, or complete. Investigate it before making changes.**

The end result should be an optimized, documented, tested, and maintainable development environment that future AI coding agents can use automatically.

---

# Repository Profile (verified 2026-12-09)

This section outranks every generic assumption later in this prompt. The rest of the prompt was written for a generic .NET/WinUI repository; the facts below are what this repository actually contains.

| Item | Actual value |
|---|---|
| Product | MTM Receiving Application — WinUI 3 desktop app for MTM's manufacturing floor |
| Target framework | `net10.0-windows10.0.22621.0`, C# 14 |
| UI stack | WinUI 3 / Windows App SDK 2.7.0, DevWinUI 11.2.0, `x:Bind` only, no runtime `{Binding}` |
| Architecture | MVVM (CommunityToolkit.Mvvm) → MediatR CQRS → services → instance DAOs |
| Data (write) | MySQL 5.7, stored procedures only — no raw MySQL SQL in C# |
| Data (read) | Infor Visual (MTMFG) SQL Server, read-only — never INSERT/UPDATE/DELETE |
| Modules | `Module_Core`, `Module_Shared`, `Module_Receiving`, `Module_LabelPrinting`, `Module_Reconciliation`, `Module_Dunnage`, `Module_Reporting`, `Module_Reprint`, `Module_Scanner`, `Module_ShipRec_Tools`, `Module_Settings.*`, `Module_Volvo` |
| Solution | `MTM_Receiving_Application.slnx` contains the app plus `MTM_Database_Deployment` only |
| Tests | `MTM_Receiving_Application.Tests` (xUnit, FluentAssertions, Moq, Bogus, FsCheck, Verify) — **not part of the solution** |
| Other project | `tools/labelview-parser/LabelViewParser.csproj` |
| Build | `dotnet build MTM_Receiving_Application.slnx` |
| Test build / run | `dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj` and `dotnet test` on the same path |
| Convention gates | `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs` fails on nine convention breaks; rules live in `docs/development/Application-Conventions.md` |
| Platform | x64 only (`Platforms=x64`), `WindowsAppSDKSelfContained=true`, no ARM64/x86 targets |
| AI instructions | `AGENTS.md`, `.github/copilot-instructions.md`, `.github/instructions/**`, `.github/Skills/**`, `.serena/memories/**` |
| Configured MCP | `.mcp.json` = `oraios/serena` (HTTP `127.0.0.1:24300/mcp`), `microsoft-learn`, `context7`, `winapp` |
| Configured extensions | `csharp-xaml-graph` (`mtm-local.csharp-xaml-graph`) with `csharp-xaml-graph.profile.json` and its `out/query.js` CLI; MySQL client (`cweijan.vscode-mysql-client2`); SpecKit Companion |
| Database sources of truth | `Database/Database_Deployment/Sql_Files/` (MySQL schema and stored procedures), `Database/InforVisualScripts/`, `Database/Scripts/`, `Database/SyncTool/` |
| Doc homes | `docs/development/` (conventions, change log), `docs/database/`, `docs/help/`, `docs/updates/`, `docs/agent-toolkit-book/` (generated), `Module_*/Documentation/`, `specs/` |

## Approval gates

Ask the user before doing any of these:

- adding a NuGet or third-party dependency
- changing MySQL schema or any stored procedure
- rewiring DI or base classes (`Infrastructure/DependencyInjection/**`, `App.xaml.cs` host wiring)
- broad architecture changes outside the stated scope

## Ground rules

- Never write to Infor Visual. MySQL validation uses the `mtm_receiving_application_test` schema and cleans up its own rows.
- The working tree may hold the user's uncommitted changes. Never discard, reset, or overwrite them.
- Apply the matching file-scoped rule from `.github/instructions/**` before editing C#, XAML, SQL, or Markdown.
- Prefer the `csharp-xaml-graph` index over ad-hoc grep for whole-repo C#/XAML questions:

  ```powershell
  $q = (Get-ChildItem "$env:USERPROFILE\.vscode\extensions\mtm-local.csharp-xaml-graph-*\out\query.js" | Sort-Object FullName -Descending | Select-Object -First 1).FullName
  node $q . --summary
  node $q . --findings
  node $q . --conventions
  node $q . --workflows
  node $q . --risks
  ```

- Serena is already registered. Its project memories in `.serena/memories/` (especially `architectural_patterns`, `forbidden_practices`, `tech_stack`, `suggested_commands`) are repository truth; read them before structural work.

---

# Phase 1 — Discover the Existing Development Environment

Before installing anything, thoroughly inspect the current machine, developer environment, repository, and active AI agent configuration.

The known development environment has historically included:

- Windows 11.
- Visual Studio Code.
- GitHub.
- PowerShell.
- C# and .NET.
- WinUI 3.
- MySQL.
- An AI coding agent workflow.

These are starting assumptions, not guaranteed facts. Verify the current environment.

## 1.1 Inspect the operating environment

Collect information about:

- Windows version and build.
- System architecture.
- PowerShell version.
- Available shells.
- Administrative privileges.
- Available disk space.
- Available memory, where relevant.
- Network connectivity.
- Proxy configuration, where relevant.
- Installed package managers.

Identify whether the agent is running:

- Directly on the Windows host.
- Inside a VS Code integrated environment.
- Inside WSL.
- Inside a development container.
- On a remote development host.
- In another isolated execution environment.

Do not install tools into the wrong environment.

A tool installed on the Windows host may not be available to an AI agent running inside WSL, a container, or a remote environment.

## 1.2 Inspect VS Code

Identify:

- Installed VS Code version.
- Stable versus Insiders channel.
- Installed extensions.
- Extension versions.
- Disabled extensions.
- Extension update availability.
- Existing extension conflicts.
- Existing workspace settings.
- User-level settings.
- Workspace recommendations.
- Existing tasks.
- Existing debug configurations.
- Existing MCP configurations.
- Existing AI-agent configurations.

Useful discovery commands include:

```powershell
code --version

code --list-extensions --show-versions
```

Inspect the actual configuration files rather than relying exclusively on command-line output.

## 1.3 Inspect installed developer tools

Identify and record versions of applicable tools, including:

- .NET SDKs.
- .NET runtimes.
- MSBuild.
- Git.
- GitHub CLI.
- Node.js.
- npm.
- Python.
- uv.
- Docker.
- NuGet tooling.
- Code analysis tools.
- Security scanners.
- Database utilities.
- Build and testing tools.

Useful commands include:

```powershell
dotnet --info
dotnet --list-sdks
dotnet --list-runtimes

msbuild -version

git --version

gh --version

node --version
npm --version

python --version
uv --version

docker --version
```

Only run commands for tools that are present or relevant.

Do not assume that every tool must be installed.

## 1.4 Inspect existing AI-agent configuration

Identify which AI coding agents are actually being used.

Investigate:

- GitHub Copilot Chat.
- GitHub Copilot Agent.
- GitHub Copilot CLI.
- Claude Code.
- Cursor.
- Windsurf.
- Other installed coding agents.

Determine the actual active agent host and its MCP configuration format.

Inspect:

- Workspace-level MCP configuration.
- User-level MCP configuration.
- Agent-specific configuration.
- Existing server registrations.
- Existing credentials references.
- Existing agent instructions.
- Existing tool permissions.
- Existing tool-discovery mechanisms.

Do not assume that all AI agents share the same MCP configuration format.

Follow current official VS Code and agent-host documentation.

Avoid configuring the same MCP server multiple times through overlapping configuration systems.

## 1.5 Inspect the repository's existing development tooling

Search all projects and folders for:

- Analyzer packages.
- Security packages.
- Build extensions.
- Roslyn analyzers.
- Source generators.
- Code formatting tools.
- Static analysis configuration.
- `.editorconfig`.
- `Directory.Build.props`.
- `Directory.Build.targets`.
- `Directory.Packages.props`.
- `global.json`.
- NuGet configuration.
- Build scripts.
- PowerShell scripts.
- CI/CD workflows.
- GitHub Actions.
- Dependency update configuration.
- Security scanning workflows.
- Agent instruction files.
- MCP configuration.
- VS Code workspace configuration.
- Tool configuration files.

Identify existing versions and their compatibility with the actual repository.

Known files in this repository that must be inspected rather than assumed:

- `Directory.Build.props` (x64 default, `WindowsSdkPackageVersion` pin for DevWinUI/WinRT, two deliberate `NuGetAuditSuppress` entries with explanatory comments — do not delete them without re-verifying the advisories).
- `MTM_Receiving_Application.csproj` (compilation settings, `Roslynator.Analyzers`, `WindowsAppSDKSelfContained`).
- `MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`.
- `MTM_Database_Deployment/MTM_Database_Deployment.csproj`.
- `.editorconfig`, `.csharpierignore`, `.markdownlint.json`.
- `.mcp.json`, `.vscode/settings.json`, `.vscode/tasks.json` (app/deployer builds plus Serena lifecycle tasks), `.vscode/launch.json`, `.vscode/mcp.json` (empty `servers` object). There is no `.vscode/extensions.json`.
- `csharp-xaml-graph.profile.json`, `.serena/project.yml`, `.serena/memories/**`.
- `AGENTS.md`, `.github/copilot-instructions.md`, `.github/instructions/**`, `.github/Skills/**`, `.github/prompts/**`, `.github/agents/**`, `.github/hooks/**`.
- `.specify/**`, `specs/**`, `tools/spec-kit/**`, `tools/labelview-parser/**`.
- `Database/**` scripts and stored procedures (source of truth; not build tooling, but part of the toolchain they consume).

There is no committed `global.json`. Do not add one as a side effect of installing a tool; if SDK pinning is genuinely required, treat it as an approval-gated change.

---

# Phase 2 — Research Current Tools and Available Updates

This phase is mandatory.

Before installing, updating, or configuring any tool, research its current status and compatibility.

**Do not rely on remembered instructions, old tutorials, old blog posts, or outdated installation commands.**

## 2.1 Research official sources

Prioritize:

1. Official product documentation.
2. Official GitHub repositories.
3. Official GitHub releases.
4. Official VS Code Marketplace.
5. Official NuGet package pages.
6. Microsoft Learn.
7. Official security advisories.
8. Official vendor installation guides.

Use GitHub release history to verify maintenance activity.

Check whether a repository is:

- Actively maintained.
- Archived.
- Deprecated.
- Replaced by another implementation.
- Superseded by a newer product.
- No longer compatible with current releases.

Investigate release dates and supported versions.

## 2.2 Determine current releases

For every candidate tool and every relevant tool already installed, determine:

- Installed version.
- Latest stable version.
- Latest compatible version.
- Release date.
- Whether the installed version is outdated.
- Whether security fixes are available.
- Whether the tool has breaking changes.
- Whether a newer alternative exists.
- Whether the tool is still actively maintained.

Distinguish:

- Stable releases.
- Preview releases.
- Beta releases.
- Experimental features.
- Archived implementations.
- Development builds.

Prefer current stable releases.

Use preview or experimental functionality only when it provides a meaningful benefit and there is no suitable stable alternative.

## 2.3 Check compatibility before installing

For every candidate, investigate compatibility with:

- Windows 11.
- System architecture.
- Current VS Code release.
- Current AI agent host.
- MCP protocol and supported transports.
- Current .NET SDKs.
- Existing application target frameworks.
- PowerShell.
- Node.js.
- Python.
- uv.
- Docker, where applicable.
- Existing analyzer packages.
- Existing extensions.
- Existing project configuration.

Record minimum and recommended versions.

Identify unsupported combinations and known conflicts.

Do not assume that a tool working in VS Code means it will work with every VS Code-based AI agent.

## 2.4 Investigate overlapping functionality

Identify tools that perform similar jobs.

Examples:

- SonarQube and Semgrep.
- CodeQL and Semgrep.
- Meziantou.Analyzer and Microsoft .NET analyzers.
- Roslynator and other Roslyn-based analyzers.
- Serena and built-in C# language services.
- NDepend and other code dependency analyzers.
- MSBuild Binlog Analyzer and Structured Log Viewer.

Determine whether their functionality is complementary or redundant.

Avoid unnecessarily installing multiple tools that produce the same findings while increasing startup time, compilation time, or maintenance overhead.

---

# Phase 3 — Evaluate and Configure the Recommended Tool Collection

Research and evaluate every tool listed below.

Do not assume every tool is appropriate for the current environment.

For each tool, determine whether to:

- Install.
- Update.
- Reconfigure.
- Retain as-is.
- Replace.
- Defer.
- Reject because of incompatibility or lack of value.

Document the reasoning.

## 3.1 VS Code extensions

### A. C# Dev Kit

Extension ID:

`ms-dotnettools.csdevkit`

Purpose:

- C# project navigation.
- Solution management.
- Test discovery.
- Debugging.
- Project system integration.
- Improved C# development experience.

Investigate compatibility with the existing C# extension and .NET SDK configuration.

Pay particular attention to `global.json` and SDK selection.

### B. MSBuild Binlog Analyzer

Extension ID:

`ms-dotnettools.msbuild-binlog-analyzer`

Purpose:

- Analyze MSBuild binary logs.
- Identify slow build targets.
- Investigate project build behavior.
- Analyze repeated operations.
- Investigate compilation and restore problems.
- Allow AI agents to ask targeted questions about builds.

Investigate its current release and requirements.

Determine whether the current extension automatically installs and manages its own `Microsoft.AITools.BinlogMcp` MCP server.

Do not create a duplicate server registration if the extension already manages it.

Verify its dependency on GitHub Copilot Chat and any other current prerequisites.

If the extension is experimental or in preview, document that fact.

### C. Semgrep for VS Code

Extension ID:

`Semgrep.semgrep`

Purpose:

- Static code analysis.
- Security findings.
- Vulnerability detection.
- Code pattern searches.
- Inline diagnostic feedback.

Investigate the current Windows prerequisites and supported scanning capabilities.

Determine whether signing into Semgrep Cloud is necessary or optional for the intended local scanning workflow.

Do not place Semgrep tokens in repository files.

### D. SonarQube for IDE

Extension ID:

`SonarSource.sonarlint-vscode`

Purpose:

- Code quality inspection.
- Bug detection.
- Security analysis.
- Maintainability findings.
- Code smell detection.

Investigate the current product name, extension ID, runtime requirements, and AI integration capabilities.

Determine whether the currently available extension supports a SonarQube MCP integration.

If its current release includes an AI integrations panel, evaluate its supported setup workflow.

Check whether a separate CLI or MCP server is available and whether it adds functionality beyond the IDE extension.

### E. CodeQL

Extension ID:

`GitHub.vscode-codeql`

Purpose:

- Advanced static security analysis.
- Data-flow analysis.
- Vulnerability investigation.
- Security query execution.

Investigate:

- Current extension compatibility.
- Current CodeQL CLI requirements.
- C# support.
- Build-mode requirements.
- GitHub account and repository restrictions.
- Local versus GitHub-hosted scanning.

Do not assume every CodeQL capability is available for every repository or licensing arrangement.

Determine whether the Receiving Application can be analyzed effectively in its current configuration.

---

## 3.2 MCP servers and integrations

### A. Serena MCP

Official repository:

`https://github.com/oraios/serena`

Purpose:

- Semantic code navigation.
- Symbol discovery.
- Reference discovery.
- Code structure understanding.
- Cross-file relationships.
- Better large-codebase analysis.

Serena is already registered in `.mcp.json` as a shared HTTP server on `http://127.0.0.1:24300/mcp`, started by `.serena/start-serena-http.ps1`. This repository already targets .NET 10, so the Roslyn requirement is met; verify the server starts and answers rather than reinstalling it.

Verify, do not reconfigure blindly:

1. Check which SDKs and runtimes are installed.
2. Confirm the HTTP server responds and the agent can list its tools.
3. Confirm `git status` is clean enough that indexing will not capture half-finished edits.
4. Confirm `.serena/project.yml` points at this repository, not at a neighbouring checkout.

Rules:

- Do not change the application's target framework to accommodate a tool.
- Do not add or overwrite a `global.json`; the repository intentionally has none.
- Do not add a second Serena registration in another configuration file.
- Do not commit machine-specific absolute paths or secrets.

Read `.serena/memories/architectural_patterns.md`, `forbidden_practices.md`, `tech_stack.md`, and `suggested_commands.md` before indexing or structural changes; they are the repository's own knowledge base. If the index is stale after a large refactor, re-index with:

```powershell
uvx --from git+https://github.com/oraios/serena serena project index
```

### B. Official GitHub MCP Server

Official repository:

`https://github.com/github/github-mcp-server`

Purpose:

- Repository investigation.
- Pull request context.
- GitHub Actions.
- Repository security information.
- Dependabot information.
- Code scanning findings where supported.

Investigate remote and local installation approaches.

Use the least privileged configuration appropriate for the task.

Prefer read-only mode during repository audits.

Enable only the necessary toolsets.

Investigate the current availability of:

- Repositories.
- Actions.
- Code security.
- Dependabot.
- Secret protection.
- Pull requests.

Do not automatically enable every GitHub toolset.

Use existing GitHub authentication mechanisms where possible.

Do not store personal access tokens in the repository.

### C. Microsoft Learn MCP

Official endpoint:

`https://learn.microsoft.com/api/mcp`

Purpose:

- Current Microsoft documentation.
- .NET guidance.
- C# documentation.
- MSBuild documentation.
- WinUI 3 guidance.
- NuGet documentation.
- Microsoft security guidance.
- Code sample research.

Investigate its current supported transport and VS Code configuration requirements.

Verify that the active agent can connect and use its tools.

Prefer this official documentation source when researching Microsoft technologies.

### D. Semgrep MCP

Official project:

`https://github.com/semgrep`

Investigate the currently maintained Semgrep MCP integration.

Important:

The previous standalone repository `https://github.com/semgrep/mcp` was archived and its functionality was moved into the main Semgrep project.

Do not install an archived implementation merely because an older tutorial references it.

Determine the current recommended installation method from Semgrep's official documentation.

Evaluate:

- Local execution.
- Remote MCP endpoint.
- Authentication requirements.
- Windows compatibility.
- Available scanning tools.
- Language coverage.
- Supported transport.
- Security implications.

Prefer local execution for repository scanning when practical.

### E. SonarQube MCP Server

Investigate the currently supported SonarQube MCP integration.

Determine whether the MCP server:

- Runs locally or remotely.
- Requires a SonarQube account.
- Requires a SonarQube Server or Cloud instance.
- Requires a license.
- Requires SonarQube CLI.
- Provides functionality beyond the IDE extension.

Avoid creating multiple integrations with redundant functionality.

### F. NDepend MCP Server — Optional Advanced Tool

Official website:

`https://www.ndepend.com/`

Official MCP documentation:

`https://www.ndepend.com/docs/mcp-server`

Purpose:

- Deep .NET architecture analysis.
- Dependency analysis.
- Code quality assessment.
- Dead-code investigation.
- CQLinq code queries.
- Architecture rules.
- Technical debt investigation.

Investigate its current licensing requirements, redistribution requirements, runtime prerequisites, and installation process.

The currently documented implementation requires .NET 10 and an appropriate NDepend redistribution and evaluation or licensed installation. Reverify these requirements.

Do not bypass licensing restrictions.

If a valid license or evaluation is unavailable, document the installation prerequisites and provide a manual setup procedure.

Do not introduce this tool solely for the sake of having an additional MCP server.

Evaluate whether it provides substantial additional value over the tools already installed.

### G. Tools already present in this repository — do not duplicate them

Audit these before proposing anything new. Each has an existing owner document; update it rather than inventing a parallel one.

| Tool | Current form | Owner document |
|---|---|---|
| Serena | `.mcp.json` HTTP registration on port 24300 | `.github/Skills/serena/SKILL.md`, `.github/instructions/tooling/serena/serena.instructions.md` |
| Microsoft Learn MCP | `.mcp.json` → `https://learn.microsoft.com/api/mcp` | `.github/instructions/tooling/mcp-tooling.instructions.md` |
| Context7 MCP | `.mcp.json` local `npx` server | `.github/instructions/tooling/mcp-tooling.instructions.md` |
| WinApp MCP | `.mcp.json` local `npx` server (live UI automation) | `.github/Skills/winapp-ui-automation/` |
| GitHub MCP / `gh` CLI | Agent tool surface plus `gh` in the terminal | `AGENTS.md` |
| `csharp-xaml-graph` | VS Code extension plus headless CLI, profile in `csharp-xaml-graph.profile.json` | `.github/instructions/csharp-xaml-graph-ai.instructions.md`, `.github/Skills/csharp-xaml-graph-*/` |
| MySQL client | `cweijan.vscode-mysql-client2` | `.github/instructions/tooling/mcp-tooling.instructions.md` |
| SpecKit Companion | `.vscode/settings.json` + `.specify/` + `.github/Skills/speckit-*` | `.github/instructions/workflow/spec-kit.instructions.md` |
| Roslynator analyzers | `Roslynator.Analyzers` package reference, evaluated through builds | `Directory.Build.props` / project file |

Semgrep, SonarQube, CodeQL, Trivy, NDepend, and the MSBuild Binlog MCP are **not** part of this repository's toolchain today. Treat each as a Category C/D decision unless the audit proves a specific gap that no existing tool covers.

---

# Phase 4 — Install and Update Supporting Developer Tools

Evaluate the following tools.

## 4.1 MSBuild Structured Log Viewer

Official repository:

`https://github.com/KirillOsenkov/MSBuildStructuredLog`

Website:

`https://msbuildlog.com/`

Purpose:

- Graphical examination of MSBuild binary logs.
- Build target inspection.
- Task timing.
- Project evaluation.
- Import inspection.
- Duplicate build operation investigation.

Install the current appropriate release if it provides value.

Verify that the viewer opens and analyzes a binary log generated from the Receiving Application.

Configure a suitable local location for generated logs.

## 4.2 Trivy

Official website:

`https://trivy.dev/`

Purpose:

- Vulnerability scanning.
- Misconfiguration scanning.
- Secret detection.
- License scanning.
- Repository and filesystem analysis.

Investigate current Windows installation instructions.

Determine whether the installed version supports all required scanners.

Verify that the Receiving Application repository can be scanned.

Pay attention to which scanners are enabled by default.

Investigate applicable commands such as:

```powershell
trivy fs --scanners vuln,misconfig,secret,license .
```

Do not assume default scanning includes every scanner.

## 4.3 Meziantou.Analyzer

Official repository:

`https://github.com/meziantou/Meziantou.Analyzer`

Purpose:

- C# static analysis.
- Bug detection.
- Security-related diagnostics.
- Coding standard enforcement.
- Maintenance improvements.

Investigate:

- Current NuGet version.
- Supported frameworks.
- Roslyn compatibility.
- Existing analyzer overlap.
- Performance impact.

Determine whether to use:

- A project-level package reference.
- Central Package Management.
- A GlobalPackageReference.
- A different analyzer distribution.

Do not automatically add the analyzer to every project.

Determine which projects would benefit and whether the rules overlap with existing analyzers.

Adding Meziantou.Analyzer to a project is an approval-gated NuGet change in this repository. Propose it with measured evidence (diagnostics found vs build-time cost) and wait for approval; do not add it silently.

## 4.4 Roslynator — Compatibility Evaluation

Official repository:

`https://github.com/dotnet/roslynator`

This repository already references `Roslynator.Analyzers` (currently 4.15.0) and suppresses `RCS1060` in the app project. The question is not whether to install Roslynator; it is whether the current analyzer version and rule set are appropriate and whether the VS Code extension would add value.

Evaluate:

- Whether the package version is current and compatible with the installed SDK.
- Which rule categories produce actionable findings on this codebase.
- Whether the suppressed rule set still makes sense.
- Whether the VS Code Roslynator extension is needed at all (it may require legacy OmniSharp and conflict with a C# Dev Kit setup). Prefer the NuGet analyzers over the extension if the extension is not required.

Do not enable unnecessary overlapping analyzer rules, and do not remove the analyzer package as a "build performance" change without approval.

---

# Phase 5 — Audit Existing Tools for Updates and Compatibility Problems

This phase is particularly important.

**Installing new tools without examining existing tools would be an incomplete result.**

Investigate all existing developer tools and update opportunities across the machine and repository.

## 5.1 Existing VS Code extensions

For every installed extension:

- Identify its current version.
- Check the latest stable release.
- Check its publisher.
- Check maintenance status.
- Check current VS Code compatibility.
- Check any known conflicts.
- Check whether it is redundant.
- Check whether it is disabled.
- Check whether it is still needed.

Classify each extension:

| Status | Meaning |
|---|---|
| Current | Latest appropriate compatible release |
| Update Available | Compatible update recommended |
| Needs Investigation | Version or compatibility unclear |
| Conflicting | Conflicts with another installed tool |
| Redundant | Functionality is already sufficiently covered |
| Obsolete | No longer maintained or replaced |
| Unnecessary | No meaningful value to current development workflow |

Update extensions where a stable compatible release is available.

Do not blindly update all extensions without checking compatibility.

## 5.2 Existing MCP servers

Inventory every configured server.

For each one, inspect:

- Server name.
- Installation source.
- Runtime.
- Installed version.
- Latest version.
- Transport.
- Configuration location.
- Authentication requirements.
- Enabled tools.
- Permissions.
- Last known health.
- Compatibility with the current agent host.

Check whether the server repository is archived or deprecated.

Look for:

- Broken package references.
- Old npm packages.
- Old Python packages.
- Obsolete Docker images.
- Unsupported MCP transports.
- Invalid configuration keys.
- Duplicate registrations.
- Incorrect environment variables.
- Missing dependencies.
- Outdated startup commands.
- Servers that no longer initialize.

Update or replace outdated servers when an appropriate compatible release exists.

Do not blindly overwrite existing configurations.

## 5.3 Existing .NET tools and SDKs

Inspect:

- Installed SDK versions.
- Runtime versions.
- SDK pinning.
- `global.json`.
- MSBuild versions.
- Existing analyzers.
- Existing compiler configurations.
- Existing project framework targets.
- Existing NuGet dependency management.

Check for outdated or unsupported versions.

Distinguish SDK upgrades from application target-framework upgrades.

Do not change the application's target framework simply because a newer SDK is available.

Determine whether an SDK can be installed side by side.

Ensure existing projects still build using their intended SDK.

## 5.4 Existing repository dependencies

Inspect every project's package references.

Investigate:

- Vulnerable dependencies.
- Outdated packages.
- Deprecated packages.
- Unsupported packages.
- Duplicate package references.
- Package version inconsistencies.
- Unnecessary analyzers.
- Unnecessary build dependencies.
- Transitive dependency problems.

Update compatible packages when appropriate.

For major version upgrades:

1. Review release notes.
2. Identify breaking changes.
3. Inspect consumers.
4. Check framework compatibility.
5. Make controlled updates.
6. Build affected projects.
7. Run appropriate tests.

Do not make major application dependency upgrades just to obtain the latest version number.

## 5.5 Existing build and development scripts

Inspect all scripts related to:

- Building.
- Testing.
- Restoring.
- Publishing.
- Packaging.
- Generating code.
- Formatting.
- Analyzing.
- Deploying.
- Setting up the development environment.

Identify:

- Outdated commands.
- Deprecated arguments.
- Obsolete tool versions.
- Duplicated operations.
- Incorrect paths.
- Hardcoded machine-specific settings.
- Unnecessary external dependencies.

Update scripts where appropriate.

## 5.6 Existing AI development instructions

Inspect the existing AI agent configuration and instructions.

Check whether the agent is being directed to:

- Use old tools.
- Use obsolete MCP servers.
- Follow outdated workflows.
- Ignore available analysis tools.
- Perform manual searches instead of semantic navigation.
- Build inefficiently.
- Use outdated C# patterns.
- Ignore security scanners.
- Skip documentation updates.

Correct these instructions after confirming the actual available tools.

---

# Phase 6 — Perform a Full Tool Compatibility Audit

Create an explicit compatibility assessment.

Do not leave compatibility as an informal assumption.

## 6.1 Compatibility matrix

Create a matrix similar to this:

| Tool | OS | VS Code | AI Agent | .NET | Runtime | Status |
|---|---|---|---|---|---|---|
| C# Dev Kit | | | | | | |
| MSBuild Binlog Analyzer | | | | | | |
| Serena (already configured) | | | | | | |
| csharp-xaml-graph (already configured) | | | | | | |
| GitHub MCP / `gh` CLI | | | | | | |
| Microsoft Learn MCP (already configured) | | | | | | |
| Context7 MCP (already configured) | | | | | | |
| WinApp MCP (already configured) | | | | | | |
| MySQL client extension (already configured) | | | | | | |
| SpecKit Companion (already configured) | | | | | | |
| Semgrep | | | | | | |
| SonarQube IDE | | | | | | |
| SonarQube MCP | | | | | | |
| CodeQL | | | | | | |
| NDepend | | | | | | |
| Trivy | | | | | | |
| Structured Log Viewer | | | | | | |
| Meziantou.Analyzer | | | | | | |
| Roslynator.Analyzers (already referenced) | | | | | | |

Use actual version numbers.

Use these status values:

- Fully Compatible.
- Compatible With Configuration.
- Compatible With Additional Runtime.
- Partially Compatible.
- Incompatible.
- Not Evaluated.
- Optional / Not Installed.

## 6.2 Cross-tool conflicts

Investigate interactions between tools.

Examples:

- Multiple Roslyn language servers.
- Duplicate C# diagnostics.
- Overlapping security rules.
- Multiple analyzers running during every compilation.
- Conflicting formatting providers.
- Conflicting code actions.
- Multiple MCP registrations for one server.
- Competing extension settings.
- Multiple tools trying to manage the same build logs.
- Duplicate dependency scanners.
- Conflicting runtime versions.
- Conflicting authentication mechanisms.

Do not optimize one tool independently while creating a problem for another.

## 6.3 Performance impact

Evaluate the effect of the tool collection on:

- VS Code startup.
- Workspace loading.
- Solution discovery.
- IntelliSense.
- Background analysis.
- Compilation.
- Memory usage.
- CPU consumption.
- MCP startup.
- Agent response speed.

Avoid enabling expensive scans on every file save unless justified.

Prefer targeted or on-demand scans for tools that have significant resource costs.

Separate continuous diagnostics from deep repository audits.

---

# Phase 7 — Installation and Updating Strategy

Once research is complete, prepare a controlled installation and update plan.

## 7.1 Classify the proposed changes

Use these categories:

### Category A — Install or update immediately

Tools that are:

- Compatible.
- Well-maintained.
- Security-relevant.
- Useful to the existing workflow.
- Low risk to install.

### Category B — Install with additional configuration

Tools requiring:

- Additional runtimes.
- Authentication.
- MCP registration.
- IDE configuration.
- Project-specific configuration.

### Category C — Optional tools

Tools that:

- Require commercial licenses.
- Duplicate other functionality.
- Provide benefits only to certain projects.
- Have limited compatibility.
- Are not essential.

### Category D — Do not install

Tools that:

- Are archived.
- Are deprecated.
- Are unmaintained.
- Are incompatible.
- Introduce unnecessary security exposure.
- Duplicate installed functionality without meaningful benefit.

Provide the reasoning for Category C and D.

## 7.2 Safe installation rules

Prefer:

- Official VS Code Marketplace installations.
- Official Microsoft installers.
- Official project installation instructions.
- Official package managers.
- Trusted package repositories.
- Verified vendor downloads.
- Reproducible package versions.

Avoid:

- Unverified executable downloads.
- Random GitHub forks.
- Unmaintained repositories.
- Obsolete installation scripts.
- Unnecessary administrator privileges.
- Installing global packages when local packages suffice.

Check publisher identity and package provenance.

Where applicable, verify digital signatures and checksums.

## 7.3 Installation order

Use a logical order:

1. Update essential existing tools.
2. Confirm the required .NET SDK environment.
3. Update VS Code and essential language extensions.
4. Install C# Dev Kit if needed.
5. Install MSBuild Binlog Analyzer.
6. Configure GitHub MCP.
7. Configure Microsoft Learn MCP.
8. Install and configure Serena.
9. Configure Semgrep.
10. Configure SonarQube.
11. Configure CodeQL where appropriate.
12. Install Trivy (optional for this repository; skip with a recorded reason if not justified).
13. Install MSBuild Structured Log Viewer.
14. Evaluate Meziantou.Analyzer (approval required before adding it).
15. Evaluate NDepend (optional, licensed).
16. Evaluate the existing Roslynator analyzer version and rule set.
17. Configure agent instructions and workspace settings.

Steps 5–12 only apply where the tool is genuinely missing. Serena, Microsoft Learn, Context7, WinApp, the `csharp-xaml-graph` extension, the MySQL client extension, and SpecKit Companion are already configured; verify them instead of reinstalling.

Adjust this order when dependencies require it.

## 7.4 Change control

Before modifications:

- Inspect the Git working tree.
- Identify uncommitted changes.
- Record existing configuration.
- Preserve existing user settings.
- Create configuration backups where appropriate.
- Record installed tool versions.

Do not overwrite unrelated user changes.

Do not expose tokens or passwords in logs.

Do not write machine-specific absolute paths into shared configuration.

Do not change application database schemas or production application configuration as part of this tooling assignment.

For operations that require account authorization, a paid license, administrator approval, or secret entry, complete all safe preparation steps and clearly document the remaining user action.

Do not bypass licensing or security restrictions.

---

# Phase 8 — Configure VS Code and Workspace Settings

Once the tools are installed and tested, configure the repository's development workspace.

## 8.1 VS Code workspace settings

Inspect and update applicable files:

- `.vscode/settings.json`
- `.vscode/extensions.json`
- `.vscode/tasks.json`
- `.vscode/launch.json`
- Workspace MCP configuration.
- Other relevant workspace settings.

Do not create every file just because it is listed.

Only introduce configuration that provides meaningful value.

Consider:

- C# extension settings.
- C# Dev Kit behavior.
- SDK selection.
- Analyzer configuration.
- Formatting conventions.
- Build task integration.
- Test task integration.
- Security scanner integration.
- MCP server configuration.
- Appropriate file exclusions.
- Generated file exclusions.
- Search exclusions.
- Binary log exclusions.
- Relevant extension recommendations.

Preserve existing settings that are unrelated.

## 8.2 Extension recommendations

Update `.vscode/extensions.json` where appropriate.

`.vscode/extensions.json` does not exist yet. Create it only if recommendations are genuinely useful, and add only extensions this workflow needs: the C# extension/C# Dev Kit, `cweijan.vscode-mysql-client2`, and any extension published for this repository. `mtm-local.csharp-xaml-graph` is a locally installed extension (extension folder `mtm-local.csharp-xaml-graph-0.8.2`); do not advertise a Marketplace identifier that does not exist — link its install instructions instead.

Do not turn optional commercial tools into mandatory recommendations.

Avoid recommending incompatible extensions.

Document why each important extension is recommended.

## 8.3 MCP configuration

Configure the actual active agent host.

For this repository the workspace server registrations live in `.mcp.json` (Copilot CLI and the Agent Host read it). `.vscode/mcp.json` currently holds an empty `servers` object; do not duplicate registrations there. Current entries: `oraios/serena` (HTTP), `microsoft-learn` (HTTP), `context7` (local `npx`), `winapp` (local `npx`).

Use the appropriate current configuration format.

Determine whether a server belongs in:

- Workspace-level configuration.
- User-level configuration.
- Agent-specific configuration.
- Extension-managed configuration.

Avoid creating duplicate registrations.

Use environment variables or secure credential providers for sensitive values.

Do not embed actual access tokens, credentials, passwords, or license keys in:

- `.mcp.json`
- `.vscode/settings.json`
- Markdown documentation.
- Source files.
- PowerShell scripts.
- GitHub workflows.

Use read-only permissions where possible.

Configure only the tools necessary for the current development workflow.

## 8.4 Build and analysis tasks

`.vscode/tasks.json` already defines `build-app-debug`, `build-deployer-debug`, and three Serena lifecycle tasks (`ensure`, `restart`, `stop`). Preserve those and extend them rather than creating parallel tasks.

Use these existing commands, not placeholders:

```powershell
dotnet build MTM_Receiving_Application.slnx
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter FullyQualifiedName~ConventionGuardTests
dotnet build MTM_Receiving_Application.slnx -bl:artifacts/tooling-test/build.binlog
dotnet list MTM_Receiving_Application.csproj package --vulnerable --include-transitive
dotnet list MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj package --vulnerable --include-transitive
```

Notes specific to this repository:

- The solution deliberately excludes the test project. A solution build proves nothing about tests; always use the test project path when a change can affect tests.
- Heavy security scanning is optional here; do not wire it into every build.

Make tasks understandable to a developer.

## 8.5 Search and indexing configuration

Evaluate whether workspace search exclusions would improve performance.

Potential exclusions may include:

- `bin`
- `obj`
- `.git`
- Generated artifacts.
- Package caches.
- Temporary scan output.
- Large build logs.

Preserve any existing exclusions required by the development workflow.

Be careful not to exclude source directories or files needed for code navigation.

---

# Phase 9 — Configure the AI Agent to Use the New Tools

This is one of the most important deliverables.

Installing tools is not sufficient.

The AI agent must understand when and how to use them.

## 9.1 Inspect existing agent instruction files

This repository's agent instruction set is already deep. Inspect and extend it; do not replace it.

Authoritative surfaces:

- `AGENTS.md` — short orientation plus the non-negotiables.
- `.github/copilot-instructions.md` — repository source of truth (MVVM, DAO, database, testing, module map).
- `.github/instructions/**` — file-scoped rules by folder (`architecture`, `database`, `documentation`, `languages`, `quality`, `testing`, `tooling`, `workflow`).
- `.github/Skills/**` — Agent Skills, including `serena`, `csharp-xaml-graph-*`, `winapp-ui-automation`, `speckit-*`, `mtm-*`.
- `.github/prompts/**` and `.github/agents/**` — prompt and custom-agent definitions.
- `.github/hooks/**` — repository hooks.
- `.specify/**` and `specs/**` — spec-kit templates and the active feature specs.
- `.serena/memories/**` — Serena's project knowledge base.
- `.vscode/settings.json` — Copilot and SpecKit Companion settings.

`CLAUDE.md`, `GEMINI.md`, and `.cursor/rules/` are not part of this repository. Do not create them for agents nobody uses.

Do not create redundant files for agents that are not used.

Update existing authoritative instructions where possible.

## 9.2 Create or update a centralized tool usage guide

Prefer the existing homes over a new document:

- `.github/instructions/tooling/mcp-tooling.instructions.md` — the always-loaded, token-friendly tool-selection guidance.
- `.github/Skills/serena/` — Serena detail.
- `.github/instructions/csharp-xaml-graph-ai.instructions.md` — dependency-graph CLI and tool usage.
- `docs/agent-toolkit-book/` — the published agent toolkit book, **generated** from sources by `build-pages.py`; `check-drift.py` detects when the HTML is stale. Never hand-edit the generated HTML.

If a longer narrative guide is genuinely needed, place it at `docs/development/ai-agent-tooling-guide.md`, follow `.github/instructions/documentation/markdown-style.instructions.md`, and link it from the files above instead of duplicating their content.

The guide must explain:

- Available tools.
- Their purpose.
- How to invoke them.
- When to use them.
- Which tools are optional.
- Which operations are read-only.
- Which tools require authentication.
- Which tools require special runtimes.
- How to verify tool availability.
- How to handle tool failures.
- Known compatibility restrictions.
- Recommended workflows.

## 9.3 Establish tool selection rules

Teach the agent which tools to use for specific tasks.

Use the following as an initial mapping, then adjust it according to the verified capabilities of the installed tools.

| Task | Preferred Tools |
|---|---|
| Understand project structure | Serena, `csharp-xaml-graph --summary`, C# Dev Kit |
| Find symbol definitions and references | Serena (`find_symbol`, `find_referencing_symbols`) |
| Find XAML→C# and module dependency edges | `csharp-xaml-graph --findings`, `--search`, `--type` |
| Check convention drift (type ramp, spacing, palette, naming) | `csharp-xaml-graph --conventions`, then `ConventionGuardTests` |
| Trace a workflow (view → view model → service → DAO) | `csharp-xaml-graph --workflows`, `--sequence`, then Serena |
| Inspect an existing build binary log | MSBuild Structured Log Viewer, MSBuild Binlog Analyzer |
| Investigate build performance | MSBuild Binlog Analyzer (if installed); otherwise `dotnet build -bl` plus Structured Log Viewer |
| Analyze architecture and coupling | NDepend where licensed; otherwise `csharp-xaml-graph --risks` and project references |
| Find potential dead code | Serena references, `csharp-xaml-graph`, analyzer output |
| Find vulnerable packages | `dotnet list package --vulnerable --include-transitive`, NuGet audit |
| Detect application security issues | Manual review, analyzers, GitHub code scanning; Semgrep/CodeQL/SonarQube only if installed and justified |
| Review code quality | Roslynator.Analyzers plus build warnings; SonarQube/Meziantou only if added |
| Inspect MySQL objects or stored procedures | `cweijan.vscode-mysql-client2` against `mtm_receiving_application_test` |
| Inspect Infor Visual schema or data | Read-only SQL via the Infor Visual reference files under `Database/InforVisualScripts/` / `docs/development/InforVisual/` |
| Research current Microsoft guidance | Microsoft Learn MCP |
| Research a third-party library | Context7 MCP |
| Inspect GitHub issues, PRs, Actions, security alerts | GitHub MCP / `gh` CLI |
| Drive or inspect the running desktop app | WinApp MCP |
| Validate implementation | Build, tests, analyzers, `ConventionGuardTests` |
| Review documentation accuracy | Serena, `csharp-xaml-graph`, Microsoft Learn MCP |

## 9.4 Define mandatory agent behaviors

Update agent instructions so that future agents:

1. Inspect available tools before beginning substantial repository work.
2. Use semantic code navigation where practical.
3. Use actual build diagnostics when investigating slow compilation.
4. Use the security scanners that are actually installed (plus `dotnet list package --vulnerable`) rather than relying entirely on visual review; state the gap when a scanner is unavailable.
5. Check direct and transitive package vulnerabilities.
6. Investigate potential dead code before removing it.
7. Verify architecture assumptions using actual project references.
8. Research current official documentation before major technology changes.
9. Avoid redundant tools and overlapping analyzer packages.
10. Report which specialized tools were used.
11. Report tools that were unavailable or failed.
12. Validate significant changes with builds and tests.

## 9.5 Define tool fallback behavior

When an MCP server or extension is unavailable:

- Identify the failure.
- Attempt a supported alternative.
- Use the corresponding command-line tool where appropriate.
- Do not fabricate tool results.
- Do not claim an analysis was performed if it was not.
- Document the limitation.

An agent should remain productive even when one MCP server is unavailable.

## 9.6 Add a tool preflight procedure

For substantial tasks, agent instructions should include a short preflight:

1. Determine which tools are available.
2. Check their health.
3. Verify relevant MCP connections.
4. Identify the repository's projects and technologies.
5. Select tools suitable for the task.
6. Continue with the implementation.

Do not require every tool to execute on every request.

Only invoke tools relevant to the current task.

---

# Phase 10 — Test Every Installed Tool

This phase is mandatory.

**Installation does not count as successful onboarding. Every tool must be tested.**

Create an individual test plan for each installed tool.

## 10.1 VS Code extension tests

For each extension:

- Confirm installation.
- Confirm the installed version.
- Confirm it is enabled.
- Confirm its dependencies.
- Confirm its activation.
- Confirm it works in the current workspace.
- Check its output or diagnostic panels.
- Check for initialization errors.
- Check for conflicts with other extensions.

Do not mark an extension as tested solely because it appears in the installed extensions list.

## 10.2 MCP server tests

For each MCP server:

1. Verify its runtime.
2. Verify its executable or endpoint.
3. Verify its configuration.
4. Initialize an MCP connection.
5. Enumerate available tools.
6. Inspect tool descriptions and permissions.
7. Execute an appropriate harmless test operation.
8. Verify the response.
9. Check logs for startup and runtime errors.
10. Verify that the active AI agent can actually access the tools.

Use the appropriate MCP inspector or host diagnostics where available.

For remote servers, verify connectivity and tool discovery.

For locally hosted servers, verify the startup command and required environment.

Do not expose authentication secrets while testing.

## 10.3 Serena tests

Verify that Serena can:

- Start.
- Connect to the repository.
- Understand the workspace.
- Find a known class.
- Find a known method.
- Find references to a known symbol.
- Navigate relevant source relationships.

Test against real code in this repository, for example:

- a module view model such as `ViewModel_Receiving_Workflow`
- an instance DAO under `Module_*/Data/`
- a convention test: `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs`
- the shell: `MainWindow.xaml` and `MainWindow.xaml.cs`

## 10.4 MSBuild Binlog tests

Create a legitimate build binary log using the actual solution.

For example:

```powershell
dotnet build MTM_Receiving_Application.slnx -bl:artifacts/tooling-test/build.binlog
```

A stray `msbuild.binlog` exists at the repository root. Treat it as a local artifact, not a committed source file; if logging becomes routine, ensure `.gitignore` covers `*.binlog` and write logs under `artifacts/`.

Then verify that:

- The binary log exists.
- It opens in the analyzer.
- The analyzer can identify projects.
- The analyzer can identify targets.
- Build timing information is accessible.
- The MCP integration can answer a meaningful build question.

Do not include sensitive properties or credentials in shared logs.

Treat binary logs as potentially sensitive development artifacts.

## 10.5 Security scanner tests

These scanners are not currently part of this repository's toolchain. Test only the ones actually installed; record the rest as "not installed" rather than performing a paper exercise.

Verify:

**Semgrep**
- Can initialize.
- Can scan the repository.
- Identifies supported source files.
- Returns structured findings.

**SonarQube**
- Can analyze a supported project.
- Provides meaningful diagnostics.
- Does not conflict with existing analyzers.

**CodeQL**
- Can initialize its database or connect to a configured analysis environment.
- Recognizes C#.
- Reports its actual analysis coverage.
- Identifies any unsupported build or repository requirements.

**Trivy**
- Can scan the repository.
- Can identify package manifests and lock files.
- Can perform the intended vulnerability scan.
- Can perform secret and misconfiguration scanning.
- Can perform license scanning when configured.

Do not create fake vulnerabilities in the actual Receiving Application.

If safe test fixtures are necessary, create temporary isolated samples that cannot affect the production source tree and remove them after testing.

Do not automatically fix scanner findings during onboarding.

## 10.6 NDepend tests

When licensed or in an authorized evaluation:

- Confirm the NDepend runtime.
- Confirm the API distribution.
- Confirm the analysis can run.
- Confirm the MCP server starts.
- Confirm tools are discoverable.
- Run a harmless analysis query.
- Verify that the server can retrieve architecture or code analysis information.

If unavailable due to licensing, document the missing prerequisites.

## 10.7 Analyzer tests

Verify:

- NuGet restore.
- Analyzer package loading.
- Compatibility with the project's Roslyn version.
- Diagnostic generation.
- Rule overlap.
- Build performance impact.
- Compatibility with the `net10.0-windows10.0.22621.0` target.
- That the nine convention guards still pass:

  ```powershell
  dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter FullyQualifiedName~ConventionGuardTests
  ```

Do not enable all optional analyzer rules without review. Analyzer changes that alter diagnostics are approval-gated because they touch project files.

---

# Phase 11 — Update Documentation and Repository Instructions

Documentation is a core deliverable.

## 11.1 Create a toolchain inventory

Recommended location:

`docs/development/developer-toolchain-inventory.md`

Include:

- Tool name.
- Version.
- Installation source.
- Official documentation URL.
- Primary purpose.
- Installation type.
- Runtime requirements.
- MCP availability.
- Current status.
- License requirements.
- Relevant agent workflows.

## 11.2 Create a compatibility report

Recommended location:

`docs/development/developer-toolchain-compatibility.md`

Include:

- Current environment versions.
- Tool compatibility matrix.
- Runtime requirements.
- Known conflicts.
- Unsupported combinations.
- Required workarounds.
- Deferred installations.
- Recommended update procedures.

## 11.3 Create an installation and maintenance guide

Recommended location:

`docs/development/developer-toolchain-setup.md`

Document:

- How each tool was installed.
- How to update it.
- How to verify it.
- How to configure it.
- How to troubleshoot it.
- How to remove it.
- Where its configuration is maintained.

Do not include secrets.

Use placeholders for credentials.

## 11.4 Update AI agent instructions

Update the existing surfaces, not new ones:

- `.github/instructions/tooling/mcp-tooling.instructions.md` — tool order, MCP specifics, MySQL extension, WinApp.
- `.github/instructions/csharp-xaml-graph-ai.instructions.md` — CLI flags and when to prefer the graph over grep.
- `.github/Skills/serena/SKILL.md` — Serena availability, health check, re-index command.
- `.github/copilot-instructions.md` and `AGENTS.md` — only if a rule or command materially changed.
- `.serena/memories/*` — update the relevant memory rather than adding a new one.

Add or refresh: tool availability, tool-selection rules, MCP usage, preflight, security requirements, build analysis, fallback behavior, and limitations. Keep each file short; link to the detailed reference instead of copying it.

Documentation style is enforced: follow `.github/instructions/documentation/markdown-style.instructions.md`, keep the `DOC-META` header in `.instructions.md` files, and record notable changes in `docs/development/Change-Log.md`.

## 11.5 Update workspace recommendations

Update `.vscode/extensions.json` if appropriate.

Ensure recommended extensions are:

- Current.
- Compatible.
- Relevant.
- Officially published.
- Not redundant.

## 11.6 Update .gitignore

Inspect existing ignore rules.

Where appropriate, exclude:

- Binary logs.
- Temporary scanner output.
- Tool caches.
- Temporary analysis databases.
- Generated diagnostic reports.
- Local environment files.
- Local credentials.
- Temporary installer files.
- Unnecessary generated artifacts.

Repository-specific items worth confirming in `.gitignore`: `bin/`, `obj/`, `artifacts/`, `*.binlog`, `logs/`, `.playwright-mcp/`, `.vs/`, `obj_verify/`, and any local tool caches. Do not ignore `Database/`, `docs/`, `specs/`, `.github/`, or `.serena/memories/` — all are intentional, committed sources of truth.

Do not blanket-ignore files that future developers need.

Do not commit large generated tool output unless there is a deliberate reason.

---

# Phase 12 — Establish Repeatable Tool Maintenance

The environment should remain maintainable after this initial setup.

Investigate opportunities to make tool maintenance repeatable.

## 12.1 Version tracking

Document the expected versions of important tools.

Distinguish:

- Required tools.
- Recommended tools.
- Optional tools.
- Commercial tools.
- Machine-level dependencies.
- Repository-level dependencies.

Prefer version control or lock files where supported.

Avoid unnecessary global version pinning.

## 12.2 Update procedures

Document how developers can:

- Check for updates.
- Update VS Code extensions.
- Update local MCP servers.
- Update CLI utilities.
- Update analyzers.
- Update project packages.
- Update .NET SDKs.
- Verify compatibility after upgrades.

## 12.3 Automated update checks

Evaluate suitable automation for:

- NuGet dependencies.
- GitHub Actions.
- Developer tool versions.
- MCP server dependencies.
- Security advisories.
- Tool documentation.

Do not configure automatic major-version upgrades without an appropriate validation process.

Prefer notifying developers of available updates and applying tested updates in controlled changes.

## 12.4 Health-check procedure

Create a reusable health-check procedure that can be run periodically.

It should verify:

- Required executables.
- Tool versions.
- MCP connections.
- Extension availability.
- SDK compatibility.
- Build functionality.
- Analyzer availability.
- Scanner functionality.
- Documentation consistency.

Where useful, implement a lightweight PowerShell script such as:

`tools/development/Test-DeveloperToolchain.ps1`

It should:

- Detect available tools.
- Report missing tools.
- Report outdated tools where version checking is practical.
- Check required runtimes.
- Check important configurations.
- Check repository-specific requirements.
- Produce a readable report.

Do not make the health check install or update software automatically unless explicitly configured to do so.

Avoid hardcoded machine-specific paths.

---

# Phase 13 — Final Validation and Regression Prevention

Before declaring the work complete, verify the entire environment.

## 13.1 Repository validation

Run at minimum:

```powershell
dotnet build MTM_Receiving_Application.slnx
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
```

Then check:

- Analyzer diagnostics and build warnings introduced by tool changes.
- Security scans, for whatever scanner is actually installed.
- Project references and DI registration still resolve.
- `.vscode` configuration validity and extension recommendations.
- Links in agent instruction files still resolve.
- `docs/agent-toolkit-book/check-drift.py` still reports no drift if the book was touched.

## 13.2 Toolchain validation

Verify that:

- All selected tools are installed.
- All selected tools have appropriate versions.
- All applicable extensions are enabled.
- All selected MCP servers initialize.
- All tested servers expose the expected tools.
- The active AI agent can discover and invoke the required integrations.
- All required runtimes are available.
- No unexpected duplicate registrations exist.
- No known incompatibility remains unresolved without documentation.

## 13.3 Build performance

Capture a baseline and post-configuration build where possible.

Compare:

- Solution build time.
- Restore time.
- Incremental build time.
- VS Code solution loading.
- Analyzer overhead.
- Memory usage, where measurable.

Do not claim that installing a tool improved compilation time.

Only report demonstrated improvements.

## 13.4 Security

Verify:

- No secrets were committed.
- No credentials were exposed in documentation.
- MCP servers use appropriate permissions.
- Security scanners run correctly.
- No unsafe remote integrations were added.
- No unnecessary administrator permissions were granted.
- Third-party software came from verified sources.

## 13.5 Compatibility regression checks

Confirm that:

- `net10.0-windows10.0.22621.0` and x64-only targeting remain unchanged unless separately authorized.
- The app solution builds and the test project builds and passes, including `ConventionGuardTests`.
- No `global.json` was introduced.
- The `WindowsSdkPackageVersion` pin and `NuGetAuditSuppress` entries in `Directory.Build.props` are still present and still justified.
- No MySQL schema, stored procedure, or Infor Visual access was altered as a side effect of tooling work.
- Existing user configurations and uncommitted work were preserved.
- Serena, the `csharp-xaml-graph` CLI, SpecKit Companion, and the MySQL extension still function.

---

# Required Deliverables

Produce the following deliverables.

## 1. Environment Inventory

Create a report documenting:

- Operating system.
- VS Code version.
- Installed extensions.
- Developer tools.
- .NET SDKs and runtimes.
- Existing MCP servers.
- Existing agent configurations.
- Existing repository analyzer packages.
- Existing security tools.

## 2. Tool Research Report

For each candidate tool, document:

- Current release.
- Official source.
- Maintenance status.
- Main purpose.
- Compatibility.
- Runtime requirements.
- Installation method.
- Security considerations.
- Existing equivalent tools.
- Installation decision.

## 3. Compatibility Matrix

Document compatibility across the actual development environment.

Highlight known conflicts.

## 4. Installation and Update Report

List every:

- Tool installed.
- Tool updated.
- Tool reconfigured.
- Tool retained.
- Tool replaced.
- Tool deferred.
- Tool rejected.

Include old and new versions where applicable.

## 5. MCP Configuration Report

Document:

- MCP servers configured.
- Configuration locations.
- Transport methods.
- Available toolsets.
- Permission levels.
- Authentication requirements.
- Initialization results.
- Tool discovery results.
- Remaining configuration requirements.

Never include actual credentials.

## 6. VS Code Configuration Changes

List all configuration files created or modified.

Explain the purpose of each important change.

## 7. AI Agent Instruction Changes

Identify all agent-related documentation that was created or updated.

Explain how future agents are expected to use the installed tools.

## 8. Test Results

For every installed tool, report:

| Tool | Installed | Version | Startup Test | Functional Test | Result |
|---|---|---|---|---|---|

Use honest results:

- Passed.
- Passed With Limitations.
- Failed.
- Not Tested.
- Requires User Action.

Do not report successful testing without performing the test.

## 9. Outstanding Issues

List:

- Incompatible tools.
- Missing runtimes.
- License requirements.
- Authentication requirements.
- Network problems.
- Tools not installed.
- Tool initialization failures.
- Remaining manual steps.

## 10. Final Recommendations

Provide a prioritized list of future tooling improvements.

---

# Required Change Summary

For every significant change, document:

**Change:** What was installed, updated, removed, or configured.

**Reason:** Why the change was necessary.

**Source:** Official installation or documentation source.

**Previous State:** Existing version or configuration.

**New State:** New version or configuration.

**Compatibility:** Why it is compatible.

**Validation:** How the result was tested.

**Rollback:** How to reverse the change if necessary.

---

# Mandatory Safety and Quality Rules

1. Never expose credentials or secrets.
2. Never install unverified binaries.
3. Never use archived MCP servers when maintained alternatives exist.
4. Never blindly overwrite existing MCP configuration.
5. Never modify the application's target framework solely to satisfy an optional tool.
6. Never update all dependencies indiscriminately.
7. Never install redundant analyzer packages without evaluating overlap.
8. Never enable expensive analyzers without considering compilation impact.
9. Never disable useful security checks to improve performance.
10. Never modify production databases.
11. Never alter unrelated user work.
12. Never commit local tool caches, secrets, or large temporary artifacts.
13. Never claim a tool works without testing it.
14. Never claim compatibility without verifying it.
15. Never fabricate versions, release dates, or tool capabilities.
16. Never silently skip an incompatible tool.
17. Never replace an existing working configuration without preserving the ability to recover.
18. Never install commercial tools in violation of their licensing terms.
19. Prefer read-only access for repository and security auditing.
20. Keep machine-specific settings outside shared repository configuration whenever possible.
21. Never write to Infor Visual (SQL Server). It is read-only by policy.
22. Never change MySQL schema or any stored procedure as part of tooling work; that is approval-gated.
23. Never add, remove, or upgrade a NuGet package as part of tooling work without explicit approval.
24. Never leave the nine convention guards failing — `ConventionGuardTests` is part of the definition of a working environment.
25. Never treat a solution build as test validation. The test project is outside the solution.
26. Never hand-edit generated `docs/agent-toolkit-book/` HTML; regenerate it from its sources.

---

# Execution Strategy

Proceed through these stages:

**Stage 1 — Discovery**

Inspect the machine, repository, installed tools, extensions, MCP servers, and AI agent configuration.

**Stage 2 — Research**

Research current official releases, update availability, maintenance status, installation instructions, and compatibility.

**Stage 3 — Planning**

Create the tool inventory, compatibility matrix, and installation/update plan.

**Stage 4 — Installation**

Install or update selected tools using verified official sources.

**Stage 5 — Configuration**

Configure VS Code, MCP servers, workspace settings, tasks, and AI agent instructions.

**Stage 6 — Testing**

Test every installation and integration individually.

**Stage 7 — Documentation**

Update all applicable developer and AI agent documentation.

**Stage 8 — Final Validation**

Verify builds, tests, security scans, MCP functionality, configuration integrity, and compatibility.

**Stage 9 — Reporting**

Produce the complete implementation report and identify outstanding requirements.

Do not stop after producing a plan. Carry out the installation, configuration, testing, and documentation work wherever it can safely be completed.

When an external license, credential, administrator permission, or interactive authorization is required, complete everything possible without it and clearly document the specific remaining action.

---

# Definition of Done

This assignment is complete only when:

- The existing environment has been fully inventoried.
- Existing tool updates have been investigated.
- Relevant compatible updates have been applied.
- All recommended tools have been evaluated.
- Selected tools have been installed.
- Existing tools have been checked for compatibility issues.
- Known conflicts have been resolved or documented.
- VS Code has appropriate workspace configuration.
- MCP servers are correctly configured.
- The active AI agent can discover and use its intended tools.
- Every installed tool has been individually tested.
- Agent instructions have been updated.
- Toolchain documentation has been created or improved in the repository's existing documentation homes.
- Existing repository functionality remains intact.
- `dotnet build MTM_Receiving_Application.slnx` succeeds, and `MTM_Receiving_Application.Tests` builds and passes, or any pre-existing/environmental failures are documented with the exact failing test.
- No MySQL stored procedure, Infor Visual object, or NuGet dependency was changed without approval.
- The final report accurately describes what was and was not accomplished.

**Final objective: Transform the existing development environment into a well-integrated, reliable, security-conscious AI development toolchain that actively assists future agents with repository exploration, architecture analysis, compilation optimization, vulnerability detection, code quality, documentation, and implementation verification.**

Do not optimize for the largest number of installed tools.

Optimize for the highest practical development value, reliable compatibility, low maintenance overhead, and meaningful AI-agent capabilities.

Begin by inspecting the current environment and repository before making any changes.