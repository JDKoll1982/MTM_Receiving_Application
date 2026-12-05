---
description: 'Tool-selection guidance for MCP and workspace tools in MTM, including Serena, Context7, WinApp, terminal usage, and archive handling.'
applyTo: '**'
---

<!-- 
[DOC-META-START]
- File Name: mcp-tooling.instructions.md
- Description: Tool-selection guidance for MCP and workspace tools (Serena, Context7, Microsoft Learn MCP, WinApp, terminal).
- Last Updated: 2026-08-28
- Quick TOC:
  - Line 23-24: # MCP Tooling Guidance
  - Line 25-35: ## Preferred Tool Order
  - Line 36-49: ## MCP Deep-Research Pattern
  - Line 50-64: ## High-Leverage MCP Features
  - Line 65-73: ## Rules
  - Line 74-82: ## Documentation Work
  - Line 83-88: ## Server Specifics
- Critical Notes: Preserve SQL files under Database/ as source of truth.
[DOC-META-END]
-->

# MCP Tooling Guidance

## Preferred Tool Order

- Use workspace file, search, and error tools for local file work.
- Use Serena for symbol-level exploration and semantic navigation in C#.
- Use Context7 for current non-Microsoft library/framework documentation.
- Use Microsoft Learn MCP for Microsoft and Azure product documentation and official code samples.
- Use the VS Code MySQL Client 2 extension (`cweijan.vscode-mysql-client2`) for direct MySQL schema reads and fast read/write validation against `mtm_receiving_application_test`.
- Use WinApp only for live desktop UI inspection or automation tasks.
- Use terminal commands for build, test, archive, or bulk file operations that are impractical as
  manual patches.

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

All three external servers are configured in `.mcp.json` alongside Serena. Copilot CLI and the
Agent Host read that file; `.vscode/mcp.json` is no longer populated. Use them for
current external documentation, then apply the result locally with file or Serena tools.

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
