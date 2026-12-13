# Developer Toolchain Setup and Maintenance

Last Updated: 2026-12-10

How each tool is installed, updated, verified, and removed. Nothing here needs administrator rights;
every install is per user.

## Prerequisites

| Requirement | Check |
| --- | --- |
| .NET SDK 10 | `dotnet --list-sdks` |
| Node.js 20.18.1 or later | `node --version` |
| Python 3.13 with uv | `uv --version` |
| winget | `winget --version` |
| VS Code 1.149 or later | `code --version` |

## Install or update

```powershell
# VS Code extensions (updates are the same command with a newer version)
code --install-extension ms-dotnettools.csdevkit
code --install-extension ms-dotnettools.msbuild-binlog-analyzer
code --install-extension cweijan.vscode-mysql-client2
code --install-extension Semgrep.semgrep

# CLI tools
winget install --id AquaSecurity.Trivy --accept-package-agreements --accept-source-agreements
uv tool install -p 3.13 serena-agent
uv tool install semgrep
uv tool upgrade --all
```

`mtm-local.csharp-xaml-graph` is a locally built extension and cannot be installed by ID. Reinstall it
from its folder with **Extensions: Install from VSIX**; the CLI it ships lives at
`%USERPROFILE%\.vscode\extensions\mtm-local.csharp-xaml-graph-<version>\out\query.js`.

## Verify

```powershell
# One command for the whole toolchain
pwsh -NoProfile -File tools/development/Test-DeveloperToolchain.ps1

# Individual checks
code --list-extensions --show-versions
trivy --version
serena --version
uv tool list
dotnet --info
dotnet build MTM_Receiving_Application.slnx
dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj --filter FullyQualifiedName~ConventionGuardTests
```

The solution does not contain the test project, so a solution build says nothing about tests.

## MCP configuration

Workspace servers live in `.mcp.json` and are read by Copilot CLI and the Agent Host:

| Server | Entry |
| --- | --- |
| Serena | `oraios/serena`, `type: http`, `url: http://127.0.0.1:24300/mcp` |
| Microsoft Learn | `microsoft-learn`, `type: http`, `url: https://learn.microsoft.com/api/mcp` |
| Context7 | `context7`, `type: local`, `cmd /c npx -y @upstash/context7-mcp` |
| WinApp | `winapp`, `type: local`, `cmd /c npx -y winapp-mcp` |

Rules:

- Never add the MSBuild binlog server; the extension manages it.
- Keep `.vscode/mcp.json` as `{"servers": {}}`; a second registration of the same server is a defect.
- Secrets come from environment variables or an OS credential store. No token, password, or licence
  key belongs in `.mcp.json`, `.vscode/settings.json`, a script, or documentation.

### Serena lifecycle

```powershell
pwsh -NoProfile -File .serena/start-serena-http.ps1              # start if not running
pwsh -NoProfile -File .serena/start-serena-http.ps1 -ForceRestart # restart
pwsh -NoProfile -File .serena/stop-serena-http.ps1               # stop
```

Re-index after a large refactor (50+ files):

```powershell
uvx --from git+https://github.com/oraios/serena serena project index
```

## Security scanning

```powershell
# Packages (authoritative, always available)
dotnet list MTM_Receiving_Application.csproj package --vulnerable --include-transitive

# Repository sweep: CVEs, committed secrets, misconfiguration, licences
trivy fs --scanners vuln,misconfig,secret,license `
  --skip-dirs 'bin,obj,node_modules,.git,artifacts,.vs,logs' .

# Source patterns (rule packs are fetched from the registry; --config auto requires metrics on)
semgrep scan --config p/csharp Module_Receiving
```

Run these on demand. They are not part of the build, and no scan result is reported unless the scan
actually ran.

## Build analysis

```powershell
dotnet build MTM_Receiving_Application.slnx -bl:artifacts/tooling-test/build.binlog
```

Then ask the `binlog_mcp-*` tools about the file, or open it in the Structured Log Viewer if it is
installed. `binlogtool` (`dotnet tool install -g binlogtool`) works from the command line.

## Update procedure

1. Read the release notes for every major version bump.
2. Update one tool group at a time: extensions, then CLI tools, then NuGet packages.
3. After each group run the verify commands above.
4. Record the version change in `docs/development/Change-Log.md`.
5. Broad dependency upgrades are approval-gated; see the deferred list in
   [developer-toolchain-compatibility.md](./developer-toolchain-compatibility.md).

## Remove

```powershell
code --uninstall-extension Semgrep.semgrep
code --uninstall-extension cweijan.vscode-mysql-client2
winget uninstall AquaSecurity.Trivy
uv tool uninstall semgrep
uv tool uninstall serena-agent
```

Removing Serena also requires deleting its registration from `.mcp.json`, otherwise the agent host
reports a failed server on every start.

## Troubleshooting

| Symptom | Cause | Fix |
| --- | --- | --- |
| `MSB3030` "Could not copy the file" | A stale MSBuild glob cache still lists deleted files | Delete `obj/` and `bin/` for the project, rebuild |
| `ERROR 1449` on any stored procedure or view | Object definer does not exist on the target server | Restore with definers matching an existing account, e.g. `root@localhost` |
| Serena tools missing | HTTP server not running | Run `Serena: ensure MCP server is running` or the start script |
| `trivy` not found in a shell | PATH was captured before install | Open a new terminal |
| NuGet supply-chain MCP fails | `NuGet.Frameworks 7.9.0.0` load failure on SDK 10.0.404 | Use `dotnet list package --vulnerable` |
| No analyzer warnings during `dotnet build` | Expected: analyzers are off so SonarQube is the only linter | Run `Invoke-SonarScan.ps1` for the analyzer pass |
