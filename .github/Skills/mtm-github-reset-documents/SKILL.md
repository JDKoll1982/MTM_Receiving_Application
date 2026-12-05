---
name: mtm-github-reset-documents
description: 'Reset or modernize the repository AI-documentation surfaces using the active taxonomy and archive-first workflow.'
disable-model-invocation: true
---

<!-- 
[DOC-META-START]
- File Name: SKILL.md
- Description: Reset or modernize the repository AI-documentation surfaces using the active taxonomy and archive-first workflow.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 24-87: # Reset MTM AI Documentation
  - Line 28-31: ## Mission
  - Line 33-38: ## Scope And Preconditions
  - Line 40-43: ## Inputs
  - Line 45-53: ## Workflow
  - Line 55-59: ## Output Expectations
  - Line 61-65: ## Quality Assurance
- Critical Notes: Archive first — confirm an archive snapshot exists before deleting or replacing active duplicates.
[DOC-META-END]
-->

# Reset MTM AI Documentation

Archive first, then simplify and modernize the active `.github` documentation surfaces.

## Mission

Use the active taxonomy to replace stale, duplicated, or flat AI-documentation surfaces with
current focused files.

## Scope And Preconditions

- Use this prompt for `.github` cleanup, prompt and instruction restructuring, or agent-documentation
  resets.
- Keep the active set short and authoritative.
- Review `git log` for the previous version before deleting an active file; this repository keeps no archive folder.

## Inputs

- Target surfaces to reset, such as instructions, prompts, agents, READMEs, or settings
- Optional list of files to preserve as active sources of truth

## Workflow

1. Read `.github/README.md`, `.github/copilot-instructions.md`, `.github/prompts/README.md`, and
   `.github/instructions/README.md`.
2. Inventory the target files and classify them as keep, rewrite, merge, archive, or delete.
3. Confirm an archive snapshot exists before deleting active duplicates.
4. Rewrite the highest-authority files first.
5. Update prompt and instruction path references after moves.
6. Validate links, settings, and file discovery behavior.

## Output Expectations

- Produce the updated files directly.
- Keep each rewritten file focused on one responsibility.
- Report which active duplicates were deleted and which files were newly created.

## Quality Assurance

- Do not recreate the old flat taxonomy.
- Do not leave active files that simply duplicate archived content.
- Do not leave stale references to moved prompt or instruction files.


## Migrated Prompt Metadata

This skill was migrated from the prompt file
`.github/prompts/maintenance/mtm-github-reset-documents.prompt.md`, which was removed once this skill
existed. The original frontmatter has no skill equivalent, so it is recorded here unchanged:

```yaml
name: 'mtm-github-reset-documents'
description: 'Reset or modernize the repository AI-documentation surfaces using the active taxonomy and archive-first workflow.'
agent: 'agent'
tools: ['read_file', 'grep_search', 'list_dir', 'apply_patch', 'run_in_terminal', 'get_errors']
argument-hint: 'Describe which .github surfaces to reset or modernize.'
```

- `agent:` selected a VS Code agent. A skill cannot select one, so run this skill from
  that agent when the persona matters.
- `argument-hint:` has no skill equivalent. Pass the value in the request instead.
- `tools:` restricted the VS Code toolset. The harness tool list applies here instead.

## See Also

- [Skill authoring standard](../../../.github/instructions/tooling/skill-authoring.instructions.md)
