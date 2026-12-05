---
name: mtm-documentation-prepare
description: 'Prepare repository-aware context before creating or rewriting MTM documentation.'
disable-model-invocation: true
---

<!-- 
[DOC-META-START]
- File Name: SKILL.md
- Description: Prepare repository-aware context before creating or rewriting MTM documentation.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 24-90: # Prepare MTM Documentation Work
  - Line 28-30: ## Mission
  - Line 32-37: ## Scope And Preconditions
  - Line 39-43: ## Inputs
  - Line 45-56: ## Workflow
  - Line 58-62: ## Output Expectations
  - Line 64-68: ## Quality Assurance
- Critical Notes: Grounded current-state summary only — never cite nonexistent instruction files or start broad rewrites without owning code anchors.
[DOC-META-END]
-->

# Prepare MTM Documentation Work

Prepare the minimum accurate context needed before creating or rewriting repository documentation.

## Mission

Build a current-state summary grounded in active repo files and the owning code paths.

## Scope And Preconditions

- Use this prompt before writing architecture docs, README content, instruction files, or prompt
  documentation.
- Prefer active sources over archive content.
- Do not start broad rewrites until the owning files and current code anchors are identified.

## Inputs

- User goal for the documentation work
- Optional target files or folders
- Optional modules or features to prioritize

## Workflow

1. Read `README.md`, `.github/README.md`, `.github/copilot-instructions.md`, and `AGENTS.md`.
2. Read the smallest relevant instruction files under `.github/instructions/`.
3. Search the codebase for the owning modules, services, views, or workflows the docs must
   describe.
4. Identify stale or duplicate active docs that overlap the target.
5. Summarize:
   - source-of-truth files
   - real code anchors
   - conflicting or obsolete active docs
   - recommended files to update, merge, archive, or delete

## Output Expectations

- Return a concise preparation summary.
- Include the files that should change next.
- Call out any missing instruction coverage discovered during preparation.

## Quality Assurance

- Use only active documentation unless the task explicitly asks for historical comparison.
- Do not cite nonexistent instruction files.
- Stop and ask for approval if the work would require a major assumption.


## Migrated Prompt Metadata

This skill was migrated from the prompt file
`.github/prompts/maintenance/mtm-documentation.prepare.prompt.md`, which was removed once this skill
existed. The original frontmatter has no skill equivalent, so it is recorded here unchanged:

```yaml
name: 'mtm-documentation-prepare'
description: 'Prepare repository-aware context before creating or rewriting MTM documentation.'
agent: 'agent'
tools: ['read_file', 'grep_search', 'semantic_search', 'runSubagent']
argument-hint: 'Describe the documentation target, scope, and any files to prioritize.'
```

- `agent:` selected a VS Code agent. A skill cannot select one, so run this skill from
  that agent when the persona matters.
- `argument-hint:` has no skill equivalent. Pass the value in the request instead.
- `tools:` restricted the VS Code toolset. The harness tool list applies here instead.

## See Also

- [Skill authoring standard](../../../.github/instructions/tooling/skill-authoring.instructions.md)
