<!-- 
[DOC-META-START]
- File Name: README.md
- Description: Index of the .github/instructions library: what stays in the repository, what lives at user scope, and the rules for adding either.
- Last Updated: 2026-12-30
- Quick TOC:
  - Line 15-19: # Instruction Library
  - Line 20-29: ## Scope: facts here, procedure at user scope
  - Line 30-41: ## Categories
  - Line 42-49: ## Recommended Starting Files
  - Line 50-57: ## Maintenance Rules
- Critical Notes: A portable convention belongs at user scope, not here. This library holds repository facts only.
[DOC-META-END]
-->

# Instruction Library

Instruction files are grouped by topic so agents can load only the guidance that matches the task.

## Scope: facts here, procedure at user scope

**A portable convention lives at user scope, never here.** On 2026-12-13 this library handed its
eighteen portable files to `%USERPROFILE%\.copilot\instructions\`, renamed to the
`{Platform}_{Convention}` standard, and deleted the repository copies. They are recorded in
`conventions-manifest.json` beside that folder.

What remains here is what only this repository can state:

- the MTM module map and the coupling rules between modules
- the MVVM, DAO and CQRS shapes as this codebase expresses them (`Model_Dao_Result`, `Dao_*`,
  `ViewModel_*`)
- the design-system values: the type ramp, the spacing ladder, the palette rungs, and the paths that
  hold them
- the Infor Visual schema, query and discrepancy-investigation references
- the MainWindow header and label-button behaviour
- the settings-core structure

A rule that would be equally true in a repository with none of this code is in the wrong place here.

## Categories

- `architecture/` — MVVM, DAO, CQRS, dialogs, settings, converters, and the XAML design system
- `database/` — Infor Visual references and the MySQL stored-procedure rules
- `documentation/` — spec slices and module documentation upkeep
- `languages/` — C# as this solution writes it
- `quality/` — review, performance, security, and readability
- `tooling/` — MCP, Serena, skill authoring, and workflow screenshots library setup
- `workflow/` — writing instruction files

## Recommended Starting Files

- `architecture/mvvm-pattern.instructions.md`
- `architecture/dao-pattern.instructions.md`
- `languages/csharp.instructions.md`
- `database/sql-sp-generation.instructions.md`
- `tooling/mcp-tooling.instructions.md`

## Maintenance Rules

- Add a **fact** here; add a **procedure** to user scope. If you are unsure which it is, ask whether
  the sentence would be false in a repository that shares none of this code — if it would not, it is
  procedure.
- Keep instruction files focused on one topic.
- Use category folders for new files instead of adding new flat files.
- If a prompt or document references an instruction path, that path must exist.
- Promoting a file out of this library is a move, never a copy: delete the repository file in the same
  change and record it in `conventions-manifest.json`. Run the `github-ai-documentation-overhaul` skill
  to do it properly.