---
name: winapp-ui-automation
description: 'Launch, inspect, and automate a running Windows desktop app through the WinApp MCP server for smoke tests, form-filling, dialog handling, and screenshot comparison. Use when asked to click through the running app, verify a page loads, fill a form in the real UI, inspect a dialog, or take before/after screenshots. Keywords: WinApp, UI automation, desktop app, smoke test, click through, screenshot, ContentDialog, UIA, AutomationId.'
license: MIT
---

# WinApp UI Automation

Use this only when the task needs the **running** application. Source-only edits, refactors, and
logic work belong in the normal file tools.

The short version for availability and basic selection lives in
[`instructions/tooling/mcp-tooling.instructions.md`](../../instructions/tooling/mcp-tooling.instructions.md).

## Read the reference

[winapp-mcp.md](./references/winapp-mcp.md) covers prerequisites, installation, the full tool set,
WinUI-specific handling for virtualized lists and `ContentDialog`, event-driven debugging,
locked-session behaviour, and safety rules.

## Workflow

1. Launch (`launch_app`) or attach (`attach_to_app` / `attach_to_pid`).
2. `wait_for_input_idle`, then `get_snapshot` for structure.
3. Resolve elements by `automationId`, then `name`, then `controlType`.
4. Act with `fill_form`, `select_option` or `invoke_element` rather than coordinate clicks.
5. `wait_for_element` or `wait_for_condition` after every navigation or mutation.
6. Capture a screenshot when the result needs evidence.

## Guardrails

- One automation session at a time; warn the user not to touch mouse or keyboard.
- If the app runs elevated, the MCP server must too.
- Close unrelated sensitive applications first.
- `release_all` if modifiers or mouse buttons stick.
- Prefer pattern-based operations when the session is locked or the window minimized.
