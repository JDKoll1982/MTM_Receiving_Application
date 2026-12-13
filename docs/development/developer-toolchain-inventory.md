# Developer Toolchain Inventory

Last Updated: 2026-12-10

What is installed on the development machine and in this repository today, verified by running the
tools rather than by assuming. The measured build and test figures are in
[developer-toolchain-compatibility.md](./developer-toolchain-compatibility.md).

## Machine

| Item | Value |
| --- | --- |
| Windows | Windows 11 Home, build 26300, x64 |
| Memory | 63.7 GB |
| Free disk | C: 745.9 GB, D: 1144.2 GB |
| Shells | PowerShell 7.7.0 (`pwsh`), Windows PowerShell 5.1, `cmd.exe`, Git Bash |
| Elevation | Not administrator; every tool below installs per-user |
| Package managers | winget 1.30.320, npm 11.19.1, pip, uv 0.13.1 |

## Runtime and developer tools

| Tool | Version | Source | Notes |
| --- | --- | --- | --- |
| .NET SDK | 10.0.404 | dotnet-install | Only SDK installed; no `global.json` pins it |
| .NET runtimes | 8.0.34, 9.0.23, 10.0.15 | dotnet-install | ASP.NET Core and Windows Desktop 10.0.15 too |
| Git | 2.56.0.windows.2 | winget | |
| GitHub CLI (`gh`) | 2.102.0 | winget | Owns GitHub queries; no GitHub MCP registered |
| Node.js | 24.22.0 | winget | Runs Context7 and WinApp MCP servers through `npx` |
| npm | 11.19.1 | bundled | |
| Python | 3.13.15 | winget | |
| uv | 0.13.1 | winget | Hosts Serena and the Semgrep CLI |
| MySQL Server | 26.10.0 | MySQL installer | Local instance on `127.0.0.1:3306` |
| MySQL clients | 8.4, 26.10 | MySQL installer | `C:\Program Files\MySQL\MySQL Server <ver>\bin` |
| Trivy | 0.77.0 | `winget install AquaSecurity.Trivy` | On the user PATH for new shells only |
| Semgrep CLI | 1.189.0 | `uv tool install semgrep` | Installed by the VS Code extension |
| Serena | 2.1.0 | `uv tool install -p 3.13 serena-agent` | HTTP MCP on `127.0.0.1:24300` |
| specify-cli | 1.4.3 | `uv tool install specify-cli` | Spec-kit scaffolding |
| Docker | not installed | - | Blocks container-based MCP servers |
| Java | not installed | - | Blocks no current tool |

## VS Code

VS Code 1.149.1 (stable, x64). Extensions as installed on 2026-12-10:

| Extension | Version | Purpose |
| --- | --- | --- |
| `ms-dotnettools.csdevkit` | 11.15.36 | Solution view, test discovery, debugging |
| `ms-dotnettools.csharp` | 11.10.7 | Roslyn language service |
| `ms-dotnettools.vscode-dotnet-runtime` | 3.2.0 | Runtime acquisition for C# Dev Kit |
| `ms-dotnettools.msbuild-binlog-analyzer` | 2.0.0 | Binlog analysis; auto-installs the `binlog_mcp` server |
| `cweijan.vscode-mysql-client2` | 9.0.3 | MySQL client for schema reads and test-schema validation |
| `cweijan.dbclient-jdbc` | 1.4.6 | JDBC driver pack installed with the MySQL client |
| `semgrep.semgrep` | 1.17.0 | Source-pattern security review |
| `sonarsource.sonarlint-vscode` | 6.5.0 | Connected mode to the local SonarQube server; the only analyzer in the toolchain |
| `ms-python.python` | 2026.14.0 | Python support for repository scripts |
| `ms-python.vscode-pylance` | 2026.4.1 | Python language service |
| `ms-python.debugpy` | 2026.6.0 | Python debugging |
| `ms-python.vscode-python-envs` | 1.46.0 | Python environment manager |
| `ms-vscode.powershell` | 2025.4.0 | PowerShell language service |
| `alfredoperez.speckit-companion` | 0.42.0 | SpecKit Companion |
| `mtm-local.csharp-xaml-graph` | 0.8.2 | Local-only build; not on the Marketplace, cannot be installed by id |
| `gruntfuggly.todo-tree` | 0.0.226 | TODO navigation |
| `mechatroner.rainbow-csv` | 3.24.1 | CSV readability for `Database/InforVisualScripts` |
| `tomoki1207.pdf` | 1.2.2 | PDF preview for generated reports |
| `zovo.zovo-graphviz-preview` | 0.2.8 | Mermaid/Graphviz preview |
| `stephanvs.dot` | 0.0.1 | Graphviz preview |
| `wakatime.vscode-wakatime` | 30.2.1 | Time tracking |
| `vizards.deepseek-v4-for-copilot` | 0.9.6 | Copilot model provider |

## AI agent host and MCP servers

The active agent host is GitHub Copilot CLI 1.0.117. It reads `.mcp.json`; VS Code
`.vscode/mcp.json` is an empty `servers` object and stays empty so nothing is registered twice.

| Server | Transport | Configured in | Notes |
| --- | --- | --- | --- |
| `oraios/serena` | HTTP `127.0.0.1:24300/mcp` | `.mcp.json` | Started by `.serena/start-serena-http.ps1` |
| `microsoft-learn` | HTTP `https://learn.microsoft.com/api/mcp` | `.mcp.json` | Docs, samples, page fetch |
| `context7` | local `npx @upstash/context7-mcp` | `.mcp.json` | Third-party library docs |
| `winapp` | local `npx winapp-mcp` | `.mcp.json` | Live desktop UI automation |
| MSBuild binlog MCP | extension-managed | MSBuild Binlog Analyzer | Never duplicate this in `.mcp.json` |
| Pylance MCP | extension-managed | Python/Pylance extensions | Python analysis tools |
| NuGet MCP | extension-managed | NuGet tooling | Supply-chain review currently fails, see below |

## Repository tooling

| Item | Value |
| --- | --- |
| Solution | `MTM_Receiving_Application.slnx` (app + `MTM_Database_Deployment` only) |
| Test project | `MTM_Receiving_Application.Tests` (outside the solution) |
| Target framework | `net10.0-windows10.0.22621.0`, x64 only, `WindowsAppSDKSelfContained=true` |
| Analyzers | None in the projects: SonarQube (server-side scan and SonarQube for IDE) is the only analyzer. `EnableNETAnalyzers=false` in `Directory.Build.props` |
| Central package management | Not used; no `Directory.Packages.props` |
| SDK pinning | Not used; no `global.json` |
| Custom MSBuild | `Directory.Build.props` (x64 default, `WindowsSdkPackageVersion` pin, two `NuGetAuditSuppress` entries) |
| CI | `.github/workflows/ci.yml` - build, test, convention guards, vulnerability audit, Trivy sweep |

## Known tool defects

- The NuGet MCP supply-chain review tool fails on SDK 10.0.404 with
  `Could not load file or assembly 'NuGet.Frameworks, Version=7.9.0.0'`. Use
  `dotnet list package --vulnerable --include-transitive` instead.
- `msbuild.binlog` was tracked at the repository root until 2026-12-10 and has been removed from the
  index; `*.binlog` is ignored from then on, so new logs belong under `artifacts/`.
