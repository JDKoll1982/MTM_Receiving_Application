# Feature input: Receiving and Reconciliation settings workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit only `Module_Settings.Receiving` and `Module_Settings.Reconciliation` (verify exact current paths first).

## Requirements

1. Inspect all settings screens, controls, dialogs, ViewModels, commands, services, DAOs, stored procedures, persisted values, and navigation.
2. Inventory actual user goals and variations including profiles, validation, save/reset/default behavior, and any other implemented action.
3. Determine setting scope and which receiving or reconciliation workflows consume each value. Trace consumer paths where needed.
4. Record values that must be restored after testing. Do not modify production settings.
5. Trace every actionable control to the final saved value and visible result. Record read-only/display-only controls with reasons.
6. Assign workflow IDs and create one `Workflow.md` and screenshot plan per distinct settings task.
7. Update the central inventory, coverage matrix, traceability, and audit history. Repeat independent passes until no additional workflow appears.
8. If Companion marks this feature `oversized`, split by settings module before planning.

## Acceptance

Every current Receiving and Reconciliation settings workflow and its effects on downstream behavior are documented from code evidence.
