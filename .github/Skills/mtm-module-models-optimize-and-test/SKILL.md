---
name: mtm-module-models-optimize-and-test
description: 'Optimizes Module models incrementally and adds/updates xUnit tests one model file at a time, verifying tests pass after each iteration.'
disable-model-invocation: true
---

<!-- 
[DOC-META-START]
- File Name: SKILL.md
- Description: Optimizes Module models incrementally and adds/updates xUnit tests one model file at a time, verifying tests pass after each iteration.
- Last Updated: 2026-12-04
- Quick TOC:
  - Line 25-126: # Module Models Optimize + Test (Incremental)
  - Line 29-31: ## Input
  - Line 33-37: ## Objective
  - Line 39-45: ## Foldering rule for defaults
  - Line 47-55: ## Non-negotiable constraints
  - Line 57-64: ## Step 0 — Load required context with tools
  - Line 66-75: ## Step 1 — Produce tips + task list (before editing code)
  - Line 77-92: ## Step 2 — Iterate changes “one model at a time”
- Critical Notes: Keep changes additive/backward-compatible and iterate one model file at a time, verifying tests pass before moving to the next file.
[DOC-META-END]
-->

# Module Models Optimize + Test (Incremental)

You are GitHub Copilot operating inside the current solution (WinUI 3, .NET 10, C# 13, MVVM). Start fresh: assume no prior changes.

## Input

- Target module folder path: `<MODULE_FOLDER>` (example: `Module_Core`)

## Objective

Read the current **Models** in `<MODULE_FOLDER>` and propose **incremental optimizations** that do **not** require refactoring the entire codebase.
If `<MODULE_FOLDER>/SETTABLE_OBJECTS_REPORT.md` exists, incorporate it into the suggestions.
Then implement these changes **iteratively, one model file at a time**, updating/adding tests for each changed file, and **verify tests pass** after each iteration before moving to the next file.

## Foldering rule for defaults

If you create or centralize any default values (constants, small default-provider classes, etc.), place them under a dedicated defaults folder inside the module:

- `<MODULE_FOLDER>/Defaults/`

Do not place default-value files in `Models/` or scattered across multiple model files. Migrate duplicated literals toward these defaults incrementally.

## Non-negotiable constraints

- Follow `.editorconfig` formatting + C# style rules.
- Follow `.github/copilot-instructions.md` architecture rules.
- Prefer MCP tooling per `.github/instructions/tooling/mcp-tooling.instructions.md`.
- Do NOT introduce breaking changes across the codebase; prefer additive or backward-compatible changes.
- Avoid large refactors (no sweeping renames, no moving folders, no architecture rewrites).
- Do NOT add secrets/credentials to code. If encountered, recommend externalization but do not implement secret storage in this task unless it’s purely test-safe.
- Keep changes small and reviewable: each iteration should touch **one model file** (plus any tiny supporting file(s) if strictly necessary).

## Step 0 — Load required context with tools

1. Read `.github/copilot-instructions.md`.
2. Read `.editorconfig`.
3. If present, read `<MODULE_FOLDER>/SETTABLE_OBJECTS_REPORT.md`.
4. Enumerate all files under `<MODULE_FOLDER>/Models/**.cs`.
5. Enumerate any existing tests for those models under `MTM_Receiving_Application.Tests`.
6. Read each model file fully.

## Step 1 — Produce tips + task list (before editing code)

Create:

1. A concise list of actionable optimization tips for the module’s models, explicitly referencing items from `SETTABLE_OBJECTS_REPORT.md` when present.
2. A prioritized task list (checkbox list) describing incremental changes to apply across the models. Each task must:
   - Name the exact file(s) targeted.
   - Describe the change in 1–3 sentences.
   - Explain why it’s low-risk and how it relates to `SETTABLE_OBJECTS_REPORT.md` (when present).
   - If the task introduces default values, specify the file(s) under `<MODULE_FOLDER>/Defaults/`.

## Step 2 — Iterate changes “one model at a time”

For each iteration:

1. Pick the next model file from the prioritized task list (start with the highest-impact + least-risk item).
2. Explain the planned change briefly.
3. Make the code change in that model file. Keep the public surface area stable wherever possible (add new constants/helpers/properties rather than removing existing ones).
4. If needed, add/update a defaults file under `<MODULE_FOLDER>/Defaults/` and update the model to consume it.
5. Update or create the corresponding unit test file in `MTM_Receiving_Application.Tests`:
   - Use xUnit + FluentAssertions.
   - Match existing test folder conventions.
   - Ensure tests validate the new behavior or guard against regressions.
6. Run tests (`dotnet test`) and report results:
   - If failing: show the failure summary and fix the code/tests, then rerun.
   - Only proceed when green.
7. Mark the iteration complete and move to the next model file.

## Step 3 — Completion criteria

Stop when:

- All high-priority model improvements from the task list are implemented **or**
- You reach a point where the next change would require a broad refactor (in that case: stop and explain why, and propose a future refactor path).

## Output format requirements

- Use Markdown.
- Any Visual Studio command/setting names must be wrapped like `__CommandName__`.
- For code blocks that belong in the codebase, use:
  - First line: `<relative path>`
  - Next lines: code
- Keep each step concise and impersonal.

Begin now with `<MODULE_FOLDER>`.


## Migrated Prompt Metadata

This skill was migrated from the prompt file
`.github/prompts/testing/mtm-module-models-optimize-and-test.prompt.md`, which was removed once this skill
existed. The original frontmatter has no skill equivalent, so it is recorded here unchanged:

```yaml
# The original prompt file had no YAML frontmatter.
```

- No other values needed translating.

## See Also

- [Skill authoring standard](../../../.github/instructions/tooling/skill-authoring.instructions.md)
