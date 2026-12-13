---
description: 'Tool-selection guidance for MCP and workspace tools in MTM: Serena, Context7, Microsoft Learn, WinApp, the MSBuild binlog MCP, security scanners, and terminal usage.'
applyTo: '**'
---

<!-- 
[DOC-META-START]
- File Name: mcp-tooling.instructions.md
- Description: Tool-selection guidance for MCP and workspace tools (Serena, Context7, Microsoft Learn MCP, WinApp, MSBuild binlog MCP, Semgrep, Trivy, GitHub CLI, terminal).
- Last Updated: 2026-12-12
- Quick TOC:
  - Line 25-25: # MCP Tooling Guidance
  - Line 27-42: ## Preferred Tool Order
  - Line 43-54: ## Build Analysis
  - Line 55-77: ## Security Scanning
  - Line 78-91: ## MCP Deep-Research Pattern
  - Line 92-106: ## High-Leverage MCP Features
  - Line 107-115: ## Rules
  - Line 116-124: ## Documentation Work
  - Line 125-156: ## Server Specifics
- Critical Notes: Preserve SQL files under Database/ as source of truth. Never claim a scan ran when the scanner is absent. SonarQube analysis scope lives in SonarQube.Analysis.xml and covers the application only.
[DOC-META-END]
-->

# MCP Tooling Guidance

## Preferred Tool Order

- Use workspace file, search, and error tools for local file work.
- Use Serena for symbol-level exploration and semantic navigation in C#.
- Use the `csharp-xaml-graph` CLI for whole-repo dependency, convention, and workflow questions.
- Use Context7 for current non-Microsoft library/framework documentation.
- Use Microsoft Learn MCP for Microsoft and Azure product documentation and official code samples.
- Use the VS Code MySQL Client 2 extension (`cweijan.vscode-mysql-client2`) for direct MySQL schema reads and fast read/write validation against `mtm_receiving_application_test`.
- Use the MSBuild binlog MCP tools (`binlog_mcp-*`) for build failures, target timing, analyzer cost,
  and "why did this rebuild" questions.
- Use WinApp only for live desktop UI inspection or automation tasks.
- Use `gh` for GitHub issues, PRs, Actions, and security alerts; the GitHub MCP server is not
  registered in this workspace.
- Use terminal commands for build, test, archive, or bulk file operations that are impractical as
  manual patches.

## Build Analysis

- Produce a binlog before asking about build behaviour:
  `dotnet build MTM_Receiving_Application.slnx -bl:artifacts/tooling-test/build.binlog`
- Keep binlogs under `artifacts/` (ignored). The tracked `msbuild.binlog` at the repository root is a
  historical artifact, not a source file.
- The `binlog_mcp-*` tools come from the MSBuild Binlog Analyzer extension, which installs and manages
  `Microsoft.AITools.BinlogMcp` itself. Never register that server in `.mcp.json`; a second
  registration is a duplicate.
- For raw inspection outside the agent, `binlogtool` (`dotnet tool install -g binlogtool`) and the
  Structured Log Viewer GUI read the same files.

## Security Scanning

Run these on demand. Do not wire them into every build, and never report a finding you did not see.

- Vulnerable packages (authoritative, no extra tooling):
  `dotnet list <project>.csproj package --vulnerable --include-transitive`
- Repository sweep (CVEs, committed secrets, misconfig, licences):
  `trivy fs --scanners vuln,misconfig,secret,license --skip-dirs 'bin,obj,node_modules,.git,artifacts,.vs,logs' .`
  Trivy 0.77.0 is installed through winget and is on the user PATH.
- Source-pattern security review (injection, hardcoded credentials, dangerous APIs):
  the Semgrep VS Code extension, or the CLI (`semgrep scan --config p/csharp <path>`). Local scanning
  needs no account; only the Cloud Platform features require `SEMGREP_APP_TOKEN`. `--config auto`
  refuses to run when metrics are disabled, so name a rule pack.
- **SonarQube is the solution's only analyzer and linter.** Roslynator was removed, the .NET SDK
  analyzers are off (`Directory.Build.props` sets `EnableNETAnalyzers=false`), the analyzer severity
  keys left `.editorconfig`, and the markdownlint config is gone. Do not add another analyzer, linter
  or lint config without a measured reason and an explicit decision to retire SonarQube.
- SonarQube server-side analysis, on demand: `pwsh -NoProfile -File Invoke-SonarScan.ps1`.
  `SonarQube.Analysis.xml` at the repository root holds the analysis scope: only
  `MTM_Receiving_Application` itself is analysed, and the docs site, spec-kit scaffolding, `Database/`
  tooling, `tools/` and the separate `MTM_Database_Deployment` project are excluded. The same file sets
  `sonar.coverage.exclusions` to `**/*.xaml.cs`: XAML code-behind stays analysed for issues but leaves
  the coverage percentage, because a screen only runs when the window is on screen. The same value is
  stored on the server (Project > Administration > General Settings > Analysis Scope), so keep the two
  in step when the scope changes.
- State the gap when a scanner is not installed (CodeQL and NDepend are not part of this toolchain).

## MCP Deep-Research Pattern

- For Microsoft or Azure topics:
  - Run `microsoft_docs_search` first for breadth.
  - Run `microsoft_code_sample_search` when producing Microsoft/Azure code.
  - Run `microsoft_docs_fetch` for full-page depth before final recommendations.
- For external libraries:
  - Resolve the library with Context7 `resolve-library-id`.
  - Pull targeted docs with `get-library-docs` using `mode=code` or `mode=info`.
  - Use `topic` and `page` to control depth without over-fetching.
- For local repository behavior and constraints:
  - Use Serena for symbol-level investigation and architecture-safe edits.
  - Index large projects once and then use symbol tools to avoid whole-file reads.

## High-Leverage MCP Features

- Microsoft Learn MCP:
  - Tool surface is dynamic; do not hardcode tool schemas.
  - `maxTokenBudget` can be appended to endpoint URL for tighter search payload control.
  - Search returns focused chunks; fetch returns full page markdown.
- Context7:
  - Passing an explicit Context7 library ID skips the resolve step.
  - `mode=code` and `mode=info` support different retrieval intents.
  - Use API keys for higher limits and private-doc access when available.
- Serena:
  - Single-project contexts (`ide`, `claude-code`, `grok`) intentionally restrict project switching.
  - `replace_in_files` with `dry_run=true` is the safest large-scale replacement workflow.
  - Memories should be concise, topical, and versioned with the project.

## Rules

- Keep tool usage scoped to the smallest surface that answers the question.
- Prefer targeted searches over broad repo scans.
- Do not treat a non-existent archive folder as a search target; this repository keeps none.
- Validate file moves and bulk rewrites after they run.
- Preserve SQL files under `Database/` as source of truth; extension-side SQL is for immediate, safe validation and should be reconciled back into repo scripts when finalized.
- Use non-destructive extension testing habits: explicit test schema selection and cleanup of temporary data/objects.

## Documentation Work

- When changing prompt or instruction layout, update the matching README and workspace settings.
- Use official docs before adding or changing VS Code Copilot settings.
- For non-Markdown config files (JSON/XAML/YAML/MSBuild), see `tooling/non-markdown-config-files.instructions.md`.
- For quick MCP usage guidance, prefer token-friendly files:
  - `tooling/serena/serena.instructions.md`
  - `tooling/mcp-tooling.instructions.md`

## Server Specifics

Four servers are registered in `.mcp.json`: `oraios/serena` (HTTP `127.0.0.1:24300/mcp`),
`microsoft-learn` (HTTP), `context7` (local `npx`), and `winapp` (local `npx`). Copilot CLI and the
Agent Host read that file; `.vscode/mcp.json` holds an empty `servers` object and must stay that way
so nothing is registered twice. The MSBuild binlog MCP is registered by its extension, not here.

Use them for current external documentation, then apply the result locally with file or Serena tools.

### Microsoft Learn (Docs, Samples)

- Endpoint: `https://learn.microsoft.com/api/mcp` (streamable HTTP).
- Workflow: `microsoft_docs_search` for breadth, `microsoft_code_sample_search` before writing
  Microsoft/Azure code, `microsoft_docs_fetch` for full-page depth.
- Treat the tool surface as dynamic; do not hardcode schemas. Refresh on stale 400/404.
- Append `?maxTokenBudget=` to the endpoint URL to shrink search payloads.

### Context7 (Third-Party Libraries)

- Call `resolve-library-id` before `get-library-docs`, unless the prompt already gives an id such as
  `/org/project`.
- `mode=code` for API references and snippets; `mode=info` for concepts.
- One topic per call, and page (`page=1..n`) only when the previous page was insufficient.

### WinApp (Desktop UI Automation)

- Use for launching, inspecting, or driving a running Windows desktop app; never for source-only work.
- Discover before acting: `launch_app` or `attach_to_app`, `wait_for_input_idle`, `get_snapshot`.
- Prefer `AutomationId`, then `name`, then `controlType`.
- For `ContentDialog` and secondary windows use the `*_hwnd` variants.
- This controls the live desktop. Warn the user not to touch mouse or keyboard during a run, and use
  one automation session at a time.
