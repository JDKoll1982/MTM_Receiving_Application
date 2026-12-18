# Repository review notes used to build this prompt pack

Repository reviewed: `https://github.com/JDKoll1982/MTM_Receiving_Application`

## Agent and Companion conventions inspected

- `.github/agents/README.md`: agents should be small and role-specific; shared rules belong in `.github/copilot-instructions.md`; detailed rules should be linked, not repeated.
- `.github/agents/mtm-module-improvement-auditor.agent.md`: analysis-first, evidence-based, module-scoped audit style.
- `.github/agents/winui3-expert.agent.md`: WinUI 3 and Windows App SDK-specific practices.
- `.github/agents/prompt-builder.agent.md`: source-grounded prompt engineering and validation expectations.
- Core SpecKit agent files inspected include specify, clarify, plan, tasks, implement, analyze, checklist, and constitution.
- Companion agent files inspected include companion specify, plan, tasks, implement, plus the local companion append workflow.
- `.github/agents/speckit.module-specify.agent.md`: repository-specific module inspection and spec-generation approach.
- `.github/README.md`: generated SpecKit prompt selectors under `.github/prompts/` are CLI-managed; hand-authored workflows belong under `.github/Skills/`; the agent registry is `.github/agents/`.
- `docs/development/Spec-Kit-Setup.md`: Companion command flow, `.spec-context.json`, active feature pointer, current workflow commands, and setup validation procedures.

## Relevant repository rules

- `AGENTS.md` and `.github/copilot-instructions.md` are authoritative.
- MVVM path: View -> ViewModel -> Service -> DAO -> Database.
- MySQL writes use stored procedures. `Database/` SQL files are source-of-truth artifacts.
- Infor Visual SQL Server is read-only.
- `MTM_Receiving_Application.Tests` is not in the solution and must be built/tested by its `.csproj` path.
- The solution contains the app and `MTM_Database_Deployment`.
- `.mcp.json` declares `winapp`, Serena, Microsoft Learn, and Context7. Runtime availability must still be verified.
- `appsettings.json` contains the primary MySQL connection to `mtm_receiving_application`; `appsettings.Development.json` does not currently override it. Check the effective target and fallback logic at runtime.
- The README states a server fallback behavior. Verify the implementation and actual effective setting because configuration documentation can drift.
- The test project includes database-backed stored-procedure coverage that can create throwaway schemas. Verify its connection target before execution.
- Plant deployment uses a shared application store and an MTM Loader. This prompt pack explicitly prohibits touching that shared production deployment during the workflow exercise.

## Important discrepancy

The repository README describes `Module_Scanner` as barcode scanning, while the product owner has explicitly corrected the current feature classification: the module is a transaction helper, not a physical scanner integration. The audit prompts preserve the owner correction and require checking current source, rather than copying stale prose.

## SpecKit Companion behavior used by this pack

- Companion creates numbered `specs/<NNN>-<slug>/` directories and writes `.spec-context.json`.
- `.specify/feature.json` identifies the active feature. Run one feature at a time.
- Companion uses a `size` classification. `oversized` does not trim the plan/tasks, so split scope before planning.
- Companion prompt/agent selectors are generated files. This pack deliberately lives under `specs/_prompt-library/` and does not modify generated `.github/prompts/` or `.github/agents/` files.
