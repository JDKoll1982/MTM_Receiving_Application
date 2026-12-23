# MTM Feedback Center implementation kit

Extract this folder once into each repository root. Keep the folder intact during implementation. The kit is a working reference for your coding agent. It does not install dependencies, modify a database, register a logger or deploy a feature when extracted.

## Start in VS Code

Open the repository root and paste the following into agent chat. The prompt and skill are nested to keep existing .github files untouched. Explicit attachment works without automatic discovery.

> Read #file:MTM_Feedback_Kit/.github/prompts/implement-mtm-feedback.prompt.md and the linked kit files. Implement this in the current repository, including the required debug, error-handling and logging refactor. Follow local instructions, track each phase, test the implementation and report any gaps. Leave shared database provisioning to the database owner.

If the editor does not resolve the attachment, open the prompt and paste its contents. For an initial design review, open [the offline preview](mockups/index.html) in a browser next to [the implementation guide](mockups/BUILD-GUIDE.md).

## What belongs where

| Path | Purpose |
|---|---|
| [.github/skills/mtm-feedback-center/SKILL.md](.github/skills/mtm-feedback-center/SKILL.md) | Agent workflow and required reading |
| [CHECKLIST.md](CHECKLIST.md) | Copy to the repository's approved planning location and track evidence |
| [database](database/README.md) | One DBA-owned deployment on the existing MySQL server for all apps |
| [Diagnostics refactor](.github/skills/mtm-feedback-center/references/diagnostics-refactor.md) | Inventory, migration and verification of the existing modules |
| [Client integration](.github/skills/mtm-feedback-center/references/integration.md) | Routing, access controls, offline delivery and application-specific constraints |
| [Templates](.github/skills/mtm-feedback-center/templates) | C#, XAML and xUnit examples stored as text to avoid accidental compilation |
| [Tests](.github/skills/mtm-feedback-center/tests) | Portable checks and optional browser tests |

One production database named mtm_feedback receives all reports. The apps use their own stable routing keys. Existing application databases stay unchanged. The sandbox renderer and SQL checks are separate from deployment. No credentials are included. Do not let three agents independently provision the same database.

## Local checks

Run these from this folder. Python 3 and Node are used only for kit utilities. Browser testing additionally needs Playwright for Python and its Chromium browser. The inventory prints local paths and line numbers. Keep that report internal.

~~~powershell
$skill = ".github/skills/mtm-feedback-center"
python "$skill/scripts/inventory.py" ..
python "$skill/tests/check.py"
node "$skill/tests/preview.cjs"
python "$skill/tests/browser.py"
~~~

The SQL and C# are implementation starters. The host must supply authentication, real services, bindings, redaction, durability, authorization and deployment. All sample data is fictional. Keep useful documentation, migrations, tests and code in approved permanent locations. Confirm no live dependency on this extraction folder before archiving it. Do not remove unrelated files or overwrite an existing skill.
