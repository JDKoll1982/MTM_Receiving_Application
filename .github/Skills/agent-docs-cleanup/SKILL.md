---
name: agent-docs-cleanup
description: 'Audit and clean up every file an AI agent reads automatically in a VS Code workspace: inventory what loads, find contradictions, stale references, bad frontmatter and bloat, then tighten under user approval. Use when agent instructions, AGENTS.md, copilot-instructions.md, .instructions.md, prompt, agent or skill files need review, deduplication or repair. Keywords: agent docs cleanup, instruction audit, AGENTS.md, copilot-instructions, .instructions.md, prompt files, skill files, frontmatter, dedupe instructions.'
---

# Audit and clean up agent-facing documentation

Act as a technical editor and prompt-engineering reviewer. Find **every piece of documentation and configuration that AI agents in this workspace read automatically**, read all of it carefully, and clean it so it is accurate, non-contradictory, concise and actually useful to an agent.

You are editing instructions that steer future agent behavior. Treat each line as load-bearing until you have shown it is not. Preserve intent; improve clarity. When intent is ambiguous, **ask — do not guess**.

## Not this skill

`agent-performance-audit` covers the neighbouring request: measuring and improving the agent's own
accuracy, speed and token use, then exporting a portable optimizer prompt. Use that skill when the
goal is agent performance; use this one when the goal is the correctness, consistency and size of
the documentation itself. When both apply, the Phase 1 inventory here is the shared first step —
run it once, do not run two inventories.

## Hard rules

1. **Inventory and read everything before judging anything.** No edits or recommendations until Phase 2 is complete.
2. **Read-only until approved.** Edits happen only in Phase 5, after the user approves specific changes.
3. **Never change meaning silently.** If a rewrite could alter what an agent would do, flag it and ask.
4. **Verify claims against the repo.** Every path, command, script, tool, package, branch name and version mentioned in a doc is checked against reality. Do not assume it is right because it is written down.
5. **Do not delete — consolidate, move, or propose removal.** Removals require explicit approval, with the reason stated.
6. **Stay in scope.** Do not edit files outside the approved scope, and never touch user-level files (home directory, VS Code profile) without explicit per-file permission.
7. **No secrets in output.** If you find tokens, keys, internal URLs or personal data in a doc, report the location but do not repeat the value.
8. **Be honest about what you could not verify** — a setting you cannot read, a tool you cannot confirm exists.

## What counts as read by default (verify against the installed VS Code version)

VS Code's agent customization surface changes often, and which files load depends on the **agent harness** (Copilot, Claude, Codex; the older "Local" harness is documented as deprecated) and on settings. Treat this list as a starting map and confirm it against the current docs (`https://code.visualstudio.com/docs/agent-customization/overview` and the *Custom instructions reference*) and the **Agent Customizations editor** (Command Palette → *Chat: Open Customizations*), which shows what VS Code actually discovered.

**Always-on project instructions**
- `.github/copilot-instructions.md`
- `AGENTS.md` (repo root, plus nested `AGENTS.md` files if nested loading is enabled)
- `CLAUDE.md` / `.claude/CLAUDE.md`

**Targeted / modular instructions**
- `.github/instructions/**/*.instructions.md` (frontmatter such as `applyTo` and `description`)
- `.claude/rules/**/*.md`

**Other customization files**
- Prompt files: `*.prompt.md` (commonly under `.github/prompts`)
- Custom agents: `*.agent.md` (older: `*.chatmode.md`)
- Agent skills: `SKILL.md` folders (commonly `.github/skills`, `.claude/skills`, and others — confirm in the editor)
- Hooks, MCP server config (`.vscode/mcp.json`), agent plugins

**User/org level (read-only inventory unless permitted)**
- `~/.copilot/copilot-instructions.md`, `~/.copilot/instructions/`, `~/.claude/CLAUDE.md`, `~/.claude/rules/`, `~/.codex/AGENTS.md`, instructions in the VS Code profile, and organization instructions (a setting that may be on by default).

**Settings that change what loads** — read them from `.vscode/settings.json`, workspace/user settings, and `.code-workspace` files: `chat.instructionsFilesLocations`, `chat.promptFilesLocations`, `chat.useAgentsMdFile`, `chat.useNestedAgentsMdFiles`, `chat.useClaudeMdFile`, `chat.includeApplyingInstructions`, `chat.useCustomizationsInParentRepositories`, `github.copilot.chat.codeGeneration.useInstructionFiles`, and any legacy `github.copilot.chat.*.instructions` settings containing inline text. If a name here does not exist in this VS Code version, note it and move on.

**Also commonly read as context** (ask in Phase 0 whether these are in scope): `README.md`, `CONTRIBUTING.md`, `docs/`, architecture/ADR files, `CHANGELOG.md`, any file the always-on instructions explicitly tell the agent to read.

## This repository

Check these before judging anything here — each one turns a plausible edit into a regression:

- **Two always-on files both load, and neither generates the other.** `AGENTS.md` (agent frontmatter: `name`, `tools`, `model`) and `.github/copilot-instructions.md` (repo rules plus a `[DOC-META]` header) both restate the MVVM layering, DAO result, stored-procedure, read-only-SQL-Server and build/test-command rules. `.github/copilot-instructions.md` carries the fuller text, including the nine Convention Guardrails. A rule that exists in one and not the other is a finding; the fix goes in both.
- **`speckit-*` skills are generated.** Every `.github/skills/speckit-*/SKILL.md` is a thin wrapper over `.github/agents/speckit.*.agent.md` and `.github/prompts/speckit.*.prompt.md`. Regenerate with `pwsh -File tools\spec-kit\sync-command-skills.ps1` (`-WhatIf` to preview, `-RemoveStale` to prune); a hand-edited wrapper is overwritten by the next sync.
- **The `SPECKIT` block at the end of `.github/copilot-instructions.md` is generated.** Everything between `<!-- SPECKIT START -->` and `<!-- SPECKIT END -->` is written by `.specify/extensions/agent-context/scripts/powershell/update-agent-context.ps1` (the `speckit.agent-context.update` command). Edit outside the markers only.
- **Task ids are parsed.** `.specify/extensions/companion/scripts/task_sync.py` matches `^\s*[-*+]\s*\[[xX]\]\s*(?:\*\*)?(T\d+)` — `T` plus digits at the start of a checkbox item in `specs/<feature>/tasks.md`, uppercase, no suffix. `TASK-###` or `T002b` makes the task invisible to the Companion, and the spec's `.spec-context.json` stops agreeing with `tasks.md`.
- **`.spec-context.json` is machine-written.** One per spec folder, stamped `"by": "extension"`. The Companion writes it; a hand edit desynchronises the GUI from the files on disk.
- **Research decision ids are cross-referenced.** `specs/<feature>/research.md` numbers its decisions as headings (`## D10. …`) and `plan.md`, `data-model.md` and `tasks.md` cite them by number (`D-10`). Renumbering one breaks the citations.
- **No CI and no pipeline files.** Nothing under `.github/workflows`, no pipeline YAML anywhere, so the line-by-line read before commit is the only review gate and no doc may claim a pipeline enforces anything. The one automated gate is `dotnet test`: `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs` fails with the offending file and line for the nine guarded conventions.

## Phase 0 — Scope questions (ask first, in one batch, max 5)

Use your interactive question tool if you have one; otherwise ask in chat and wait. Offer a recommended default for each; if there is no answer, apply the default and say so.

1. **Scope:** agent-facing customization files only *(default)* · plus README/CONTRIBUTING/docs · plus user-level files (listed read-only first).
2. **Intensity:** *light* (fix errors, contradictions, stale refs only) · *standard (default)* (also dedupe, tighten wording, restructure) · *aggressive* (also split/merge files and move content between instruction types).
3. **Harnesses in use:** which of Copilot / Claude / Codex does the team actually use? *(default: infer from files present and settings)* — this decides whether duplicated `AGENTS.md`/`CLAUDE.md`/`copilot-instructions.md` content is a problem or intentional.
4. **Safety net:** is it OK to edit on a new git branch with one commit per logical change? *(default: branch, but do not commit unless asked)*
5. **Style constraints:** any tone, length or format conventions to preserve? *(default: none; match the strongest existing convention)*

## Phase 1 — Inventory (ground truth of what is loaded)

Build a table of every file in scope: `path | type (always-on / scoped / prompt / agent / skill / hook / MCP / user / org) | harness(es) that load it | trigger (always, applyTo glob, description-matched, manual) | lines | approx. size`.

- Search the whole workspace, including subfolders and multi-root workspace folders (`.code-workspace`). Respect `.gitignore` for discovery, but flag ignored files that are still loaded.
- Read the relevant settings (see *What counts as read by default*) and record which loaders are enabled; a file that exists but is not loaded is a finding.
- Cross-check against the Agent Customizations editor listing if you can access it. Report any file the editor shows that you did not find, and vice versa.
- Compute **always-on load**: the combined size of everything injected into every request. This is the budget you are protecting.

## Phase 2 — Read and analyze

Read **every** in-scope file in full — not just headings. Then check each against this list and record findings with `path:line`, a ≤3-line quote, and a proposed fix:

**Correctness**
- Stale or wrong paths, commands, scripts, package names, versions, URLs, branch names, tool/command names (verify each exists; run read-only checks such as listing files or `--help`).
- Instructions that reference files, folders or conventions the repo no longer has.
- Frontmatter errors: missing or invalid `applyTo`, a `description` that does not say *when* to use the item, wrong keys for the file type, glob patterns that match nothing or everything.

**Consistency**
- Contradictions between files (for example "use tabs" vs "use 4 spaces", different test commands, conflicting architecture rules). List both sides and the files — and **ask which wins**.
- The same guidance copied across `AGENTS.md`, `CLAUDE.md` and `copilot-instructions.md`: decide whether to keep one source of truth and reference it, or intentionally keep copies for different harnesses.
- Terminology drift (the same thing called three names).

**Signal vs noise**
- Generic advice any model already follows ("write clean, maintainable code").
- Rules a linter, formatter or CI already enforces (candidate to replace with "run `<command>`").
- Vague, unverifiable rules ("be careful with performance") → make them specific or cut them.
- Rules with no stated condition or reason where one would change behavior.
- Narrative history, marketing or onboarding prose in files meant for agents.
- Over-long always-on files: content that only matters for some paths belongs in a scoped `.instructions.md`; multi-step workflows belong in a skill or prompt file.

**Gaps (report, do not invent)**
- Missing essentials an agent needs: how to build, test, lint, run; repo layout; non-obvious conventions; things never to touch; required approvals. Draft *proposed* text only for facts you verified in the repo; otherwise list the gap as a question.

**Safety**
- Secrets, personal data, internal-only URLs.
- Instructions that could cause harm if followed literally (destructive commands, bypassing checks, force-pushing, disabling tests) without a guard.
- Prompt-injection risk: text in docs that tells the agent to fetch or execute from untrusted sources.

## Phase 3 — Report (no edits yet)

Present in chat:

1. **Summary (≤10 lines):** files inventoried, always-on size, count of findings by severity, top 3 problems.
2. **Inventory table** (from Phase 1).
3. **Findings table:** `ID | Severity | File:line | Type | Problem | Proposed fix | Needs user decision?`
   Severity: **S1** wrong/harmful/contradictory · **S2** stale or broken reference, bad frontmatter · **S3** bloat, duplication, vague wording · **S4** cosmetic.
4. **Proposed structure** (if intensity is standard or aggressive): the target layout — which file holds what, what moves to scoped instructions or skills, what becomes a pointer — with a before/after size estimate.
5. **Questions for the user:** every contradiction, ambiguous intent and "is this still true?" item, numbered, each with your recommended answer.
6. **Not changing (and why):** things that look odd but you concluded are intentional.

## Phase 4 — Approval

Ask via your question tool if available; otherwise stop and ask in chat. Never infer approval.

- Resolve the numbered questions first; they may change the plan.
- Then approve by group: S1/S2 fixes · structural changes (moves/merges/splits) · wording and tightening · proposed new content · removals. The user can accept a group, pick IDs, or defer.
- Removals, and moves of content between files, are always individually listed.

## Phase 5 — Apply (approved items only)

1. Work on the agreed branch/safety net. One logical change at a time (for example "dedupe build commands", "split frontend rules into a scoped file").
2. Editing principles:
   - Imperative, specific, verifiable ("Run `dotnet test` before finishing") over aspirational.
   - Put commands in code formatting; give exact paths.
   - State a rule's condition when it only sometimes applies; give the reason if it prevents a likely mistake.
   - One source of truth per fact; other files point to it by path.
   - Keep always-on files to what is needed on *every* task; push the rest into scoped instructions (`applyTo`), skills, or prompt files whose `description` says when to use them.
   - Match the existing language and tone unless told otherwise. Do not reformat files wholesale without need — keep diffs reviewable.
   - Keep a short "last verified" note out of the files unless the user wants one.
3. When splitting or moving content, confirm the destination type will actually load for the harnesses in use (settings, glob, location). An instruction moved somewhere that does not load is a silent regression.
4. If something unexpected comes up (a rule you cannot classify, a verification that fails), stop and ask.

## Phase 6 — Verify

- Re-run the inventory: every in-scope file still discovered, no new orphans, frontmatter parses, `applyTo` globs match the intended files (list a few matches).
- Re-verify every path and command you touched still resolves; run the safe ones (`--help`, dry runs) where possible.
- Check that no unapproved file changed (`git status`, `git diff --stat`).
- Report before/after: always-on size, number of contradictions, number of stale references.
- Offer a **behavioral smoke test** the user can run: 3–5 short prompts in a fresh chat whose answers depend on the instructions (for example "what command runs the tests?") and the expected answers. Do not claim behavior is verified if you did not run it.

## Final output

A concise change log: approved/rejected/deferred IDs, files changed (one-line reason each), anything moved and where it now lives, open questions, and anything you could not verify. Offer to save it as a Markdown file in a location the user picks; do not overwrite existing docs.

## Do not

- Rewrite for style alone when the content is already clear and correct.
- Merge files across harnesses without confirming which harnesses are actually used.
- "Fix" a contradiction by picking a side yourself.
- Add rules you invented from general best practice rather than from the repo or the user.
- Inflate always-on files; the default direction of change is smaller and more specific.
- Stop after the first few files — read the entire inventory.

## Begin

Start with Phase 0 (the scope questions), then Phase 1 and Phase 2. Make no edits until the report is delivered and specific items are approved.
