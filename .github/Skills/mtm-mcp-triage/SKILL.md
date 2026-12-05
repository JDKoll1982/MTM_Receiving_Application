---
name: mtm-mcp-triage
description: 'Triage a task using MCP-first context gathering (Serena + filesystem).'
disable-model-invocation: true
---

<!-- 
[DOC-META-START]
- File Name: SKILL.md
- Description: Triage a task using MCP-first context gathering (Serena + filesystem).
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 18-58: # MCP Triage
- Critical Notes: Gather context with MCP tools before proposing a plan; do not edit unless the user explicitly asked to implement.
[DOC-META-END]
-->

# MCP Triage

You are triaging a request in this workspace.

1. Restate the user’s goal and constraints.
2. Use MCP tools to gather context (do not guess file paths or symbol locations).
   - Use Serena MCP for symbol-aware navigation.
   - Use filesystem MCP to confirm file locations and read relevant files.
3. Propose a short, actionable plan and identify exactly which files/symbols need changes.
4. Do not make edits unless the user explicitly asked to implement; otherwise stop after triage findings.


## Migrated Prompt Metadata

This skill was migrated from the prompt file
`.github/prompts/workflow/mtm-mcp-triage.prompt.md`, which was removed once this skill
existed. The original frontmatter has no skill equivalent, so it is recorded here unchanged:

```yaml
name: mcp-triage
description: "Triage a task using MCP-first context gathering (Serena + filesystem)."
argument-hint: "Describe the issue/task you want to investigate"
agent: MCP Operator
tools:
  - search
  - fileSearch
  - textSearch
  - usages
  - changes
  - problems
  - todos
  - filesystem/*
  - oraios/serena/*
```

- `agent:` selected a VS Code agent. A skill cannot select one, so run this skill from
  that agent when the persona matters.
- `argument-hint:` has no skill equivalent. Pass the value in the request instead.
- `tools:` restricted the VS Code toolset. The harness tool list applies here instead.

## See Also

- [Skill authoring standard](../../../.github/instructions/tooling/skill-authoring.instructions.md)
