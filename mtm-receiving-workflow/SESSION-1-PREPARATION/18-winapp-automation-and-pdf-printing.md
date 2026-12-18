# Feature input: Reusable WinApp MCP automation and PDF printer routing

Read `../00-SHARED-CONTEXT.md`, `.mcp.json`, the existing `winapp-ui-automation` skill, and its reference. Reuse the installed tools and scripts instead of creating a competing framework.

## Outcome
Prepare the smallest reusable automation layer needed for Session 2 to operate the actual running WinUI application, verify UI state, capture screenshots, and route both application printer settings to Microsoft Print to PDF.

## Requirements

1. Confirm that the declared `winapp` MCP server actually starts. Inspect real tool schemas and runtime limits. Do not invent methods or parameters.
2. Follow the repository skill's launch/attach, input-idle, snapshot, AutomationId/name/control-type, semantic-action, wait/assert, and screenshot workflow.
3. Read the WinApp reference for WinUI virtualization, ContentDialog, locked-session behavior, event-driven waits, and elevation. One automation session at a time. The operator must not touch input devices while automation owns them.
4. Reuse existing MCP capabilities. Add helpers only for repeated gaps: app launch/attach, window focus, state waits, assertions, dialog handling, failure snapshots, screenshot naming, logging, and recovery.
5. Verify every meaningful state after an action. Do not treat a click as success. Capture screenshot-on-failure and diagnostics without exposing sensitive data.
6. Discover the two application-level printer-type settings from source. Record both original values. For Session 2, provide a reversible routine to set the relevant setting to Windows `Microsoft Print to PDF`, save output, and restore both original settings at finalization.
7. Do not alter the global Windows default printer unless the application demonstrably requires it and the operator separately approves. If Microsoft Print to PDF is unavailable, stop and report the blocker. Do not install drivers or add printers without approval.
8. Store generated print PDFs under each workflow's `generated-outputs/` folder. How-To PDFs and screenshots remain separate.
9. Standardize sequential, descriptive screenshot filenames. Screenshots must come from the real running application after state verification.
10. Use isolated local directories for import/export. Do not target production shares or real external destinations.
11. Add focused tests for helper code that can be tested without running business workflows. Do not execute business workflows in Session 1.

## Deliverables

Create or update `docs/user-guides/automation/Automation-Architecture.md`, `WinApp-MCP-Reference.md`, `Workflow-Execution-Protocol.md`, and `Screenshot-Standards.md`. Add only necessary reusable helpers and tests in repository-appropriate locations.

## Acceptance

The future agent can use verified WinApp MCP tools to interact with the real app, wait for and assert state, and capture evidence. Both app-level printer settings have a safe reversible PDF-routing procedure. No business workflow has been run.
