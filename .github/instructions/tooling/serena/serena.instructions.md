---
description: 'How to use the Serena MCP server in this repository: symbol-first navigation, when to prefer it over grep, the tool names worth remembering, and the project health commands.'
applyTo: '**'
---

<!-- 
[DOC-META-START]
- File Name: serena.instructions.md
- Description: How to use the Serena MCP server in this repository — symbol-first navigation, when to prefer it over grep, tool names, and project health commands.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 20: # Serena (MCP)
  - Line 24: ## Is It Available
  - Line 29: ## When To Use It
  - Line 40: ## Tools Worth Remembering
  - Line 51: ## Project Health
  - Line 58: ## Security
- Critical Notes: Prefer symbol tools over whole-file reads for C#. Shared HTTP server on port 24300, one instance for the whole workspace.
[DOC-META-END]
-->

# Serena (MCP)

Serena exposes IDE-grade symbol navigation over MCP, backed by Microsoft's Roslyn language server.
In this repository it is the fast path for "where is this defined", "who calls this", and "what does
this method actually do" on a 300+ file C# codebase.

Full documentation, including installation, contexts, memories and configuration, is in the
`serena` skill at `.github/Skills/serena/`.

## Is It Available

Check before relying on it. `.vscode/mcp.json` points at a shared HTTP server:

- `http://127.0.0.1:24300/mcp`
- started by `.serena/start-serena-http.ps1` from the folder-open task
  `Serena: ensure MCP server is running`

If the tools are not in the current session, fall back to `grep` and `view`. Do not stall waiting
for a server that is not running.

## When To Use It

Use symbol tools when:

- exploring a DAO, service, or view model you have not opened
- finding every caller before changing a signature
- replacing a whole method body
- searching for an anti-pattern across the repository
- renaming a symbol that is bound from XAML

Use plain file tools when:

- making a one-line edit in a file you already have open
- editing JSON, YAML, XML, `.csproj`, or Markdown
- creating a new file

## Tools Worth Remembering

| Goal | Tool |
| --- | --- |
| File structure without reading the file | `get_symbols_overview` |
| One method with its body | `find_symbol` (`include_body=true`) |
| All callers before a signature change | `find_referencing_symbols` |
| Replace a whole method or class | `replace_symbol_body` |
| Add a member at a boundary | `insert_before_symbol` / `insert_after_symbol` |
| Language-aware rename across the solution | `rename_symbol` |
| Regex sweep for an anti-pattern | `search_for_pattern` |
| Durable project notes | `read_memory` / `write_memory` |

## Project Health

```powershell
# re-index after a large refactor (50+ files) or if symbol calls slow down
uvx --from git+https://github.com/oraios/serena serena project index
```

Project memories live in `.serena/memories/` and are committed. They carry this repository's MVVM
and DAO rules; read `architectural_patterns` and `forbidden_practices` before a structural change.

## Security

- Start from a clean `git status`; review `git diff` before accepting bulk edits.
- `execute_command` is visible in the Serena dashboard and in the MCP approval dialog. Never approve
  a command you have not read.
- Set `read_only: true` in `.serena/project.yml` for analysis-only sessions.
