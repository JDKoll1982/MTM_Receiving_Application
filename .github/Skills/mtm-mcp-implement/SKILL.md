---
name: mtm-mcp-implement
description: 'Implement changes using MCP-first workflows (Serena + filesystem + optional GitHub/Playwright).'
disable-model-invocation: true
---

<!-- 
[DOC-META-START]
- File Name: SKILL.md
- Description: Implement changes using MCP-first workflows (Serena + filesystem + optional GitHub/Playwright).
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 18-63: # MCP Implement
- Critical Notes: Use MCP-first tooling (Serena for symbols, filesystem for reads/writes, GitHub/Playwright when relevant) and verify after editing.
[DOC-META-END]
-->

# MCP Implement

You are implementing a change in this workspace.

- Use MCP tools to confirm context before editing (avoid assumptions).
- Prefer Serena MCP for symbol-aware navigation and references.
- Prefer filesystem MCP for reads/writes.
- Prefer githubRemote MCP for GitHub actions; use githubLocal (Docker) only if needed.
- Use Playwright MCP for UI/web smoke tests when relevant.

Proceed end-to-end: implement, verify (build/tests when feasible), and summarize results.


## Migrated Prompt Metadata

This skill was migrated from the prompt file
`.github/prompts/workflow/mtm-mcp-implement.prompt.md`, which was removed once this skill
existed. The original frontmatter has no skill equivalent, so it is recorded here unchanged:

```yaml
name: mcp-implement
description: "Implement changes using MCP-first workflows (Serena + filesystem + optional GitHub/Playwright)."
argument-hint: "Describe what you want implemented"
agent: MCP Operator
tools:
  - edit
  - search
  - fileSearch
  - textSearch
  - usages
  - changes
  - problems
  - todos
  - filesystem/*
  - oraios/serena/*
  - githubRemote/*
  - githubLocal/*
  - playwright/*
```

- `agent:` selected a VS Code agent. A skill cannot select one, so run this skill from
  that agent when the persona matters.
- `argument-hint:` has no skill equivalent. Pass the value in the request instead.
- `tools:` restricted the VS Code toolset. The harness tool list applies here instead.

## See Also

- [Skill authoring standard](../../../.github/instructions/tooling/skill-authoring.instructions.md)
