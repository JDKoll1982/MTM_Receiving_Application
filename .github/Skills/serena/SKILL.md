---
name: serena
description: 'Reference for the Serena MCP server in this repository - installation, contexts, tool catalogue, memories, configuration, dashboard, and security. Use when Serena tools are missing, a symbol call fails, the MCP server will not start, or you need details beyond the short always-on instruction. Keywords: Serena, MCP, symbols, find_symbol, replace_symbol_body, memories, dashboard, Roslyn language server, port 24300.'
license: MIT
---

# Serena MCP Reference

The short, always-loaded guidance is
[`instructions/tooling/serena/serena.instructions.md`](../../instructions/tooling/serena/serena.instructions.md).
Read that first; come here when you need detail.

## Reference index

| File | Covers |
| --- | --- |
| [serena-01-overview.md](./references/serena-01-overview.instructions.md) | What Serena is, when to use it, quick start |
| [serena-02-tools-reference.md](./references/serena-02-tools-reference.instructions.md) | Every tool with parameters and examples |
| [serena-03-language-support.md](./references/serena-03-language-support.instructions.md) | C#/Roslyn setup, supported languages |
| [serena-04-running.md](./references/serena-04-running.instructions.md) | uvx, Docker, CLI arguments |
| [serena-05-clients.md](./references/serena-05-clients.instructions.md) | MCP client configuration per editor |
| [serena-06-workflow.md](./references/serena-06-workflow.instructions.md) | Project creation, activation, indexing |
| [serena-07-memories.md](./references/serena-07-memories.instructions.md) | Memory system and onboarding |
| [serena-08-configuration.md](./references/serena-08-configuration.instructions.md) | Contexts, modes, config files |
| [serena-09-dashboard-logs-security.md](./references/serena-09-dashboard-logs-security.instructions.md) | Dashboard, logs, safeguards |
| [serena-10-advanced-usage.md](./references/serena-10-advanced-usage.instructions.md) | Prompting, context management, repo workflows |
| [serena-tools.md](./references/serena-tools.instructions.md) | Index and memory catalogue |
| [serena-token-friendly.md](./references/serena-token-friendly.instructions.md) | Shortest practical guide |

## Local setup facts

- Transport: HTTP, `http://127.0.0.1:24300/mcp`, one server for the whole workspace.
- Launcher: `.serena/start-serena-http.ps1` (idempotent); stopper: `.serena/stop-serena-http.ps1`.
- Logs: `.serena/logs/mcp-server.log` and `.serena/logs/mcp-server.err.log`.
- Tasks: `Serena: ensure MCP server is running`, `Serena: restart MCP server`,
  `Serena: stop MCP server`.

## Guardrails

- One project per Serena instance; this workspace is the only project connected.
- Do not read whole files when a symbol tool answers the question.
- Run `find_referencing_symbols` before any signature change.
