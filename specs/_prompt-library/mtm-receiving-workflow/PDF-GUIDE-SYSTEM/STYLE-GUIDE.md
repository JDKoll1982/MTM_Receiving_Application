# MTM How-To Editorial and Writing Style Guide

This guide governs all user-facing text in MTM Receiving Application How-To PDFs. Use the same style across every module and workflow.

## 1. Voice and audience

- Write for an employee using the application to complete a task, not for a developer maintaining it.
- Use a calm, professional, direct, helpful tone.
- Address the reader as **you** when needed. Prefer direct instructions over passive voice.
- Assume the reader understands ordinary receiving and inventory terms, but do not assume they know internal code names, database tables, class names, or technical implementation details.
- Explain an application-specific term the first time it appears if a user may not recognize it.
- Do not use marketing language, jokes, emojis, hype, or conversational filler.

## 2. Step wording

Use the imperative mood and one primary action per numbered step.

Preferred patterns:

- `Open **Receiving**.`
- `Select **New Transaction**.`
- `Enter the purchase order number in **Purchase Order**.`
- `Select **Save**.`
- `Confirm that the transaction appears in the results list.`

Avoid:

- `You are going to want to click...`
- `Simply click...`
- `Just enter...`
- `Now you should be able to...`
- `Click the thing on the right.`
- `Do the necessary steps.`

Do not combine multiple unrelated actions into one numbered step. If a step contains a short sequence within one screen, use lettered substeps or a compact bullet list. Keep each substep independently observable.

## 3. Name UI controls consistently

- Use the exact visible label from the running application, including capitalization and punctuation.
- Format visible control labels in **bold**: `Select **Save Transaction**.`
- Use `Select` for buttons, menu items, tabs, checkboxes, and list choices.
- Use `Open` for pages, windows, menus, or dialogs.
- Use `Enter` for typed text or numeric input.
- Use `Choose` only when the control is a selection list or a choice among alternatives; prefer the exact user action verb used by the interface.
- Use `Press` for keyboard keys and shortcuts, formatted as `**Ctrl+F**`.
- Do not call a tab a button or a window a page if the UI uses a different concept.
- Do not invent control names. If a label is absent, describe the control by its verified location and type, and record the naming limitation in the workflow source document.

## 4. Be exact about values without creating a values chapter

- Use only values from the approved `Test-Run-Values` inventory or values verified during the workflow run.
- Include an input value in the step where the reader needs it, e.g. `Enter the designated test purchase order in **Purchase Order**.`
- For values that should not appear in a public-facing guide, describe the source rather than printing the value: `Enter the purchase order assigned to this test run.`
- Reference a stable value label only if the reader can find it in an approved companion reference.
- Do not create a standalone `02 / Example Values` section or an example-value table. This is an explicit design decision.
- Do not label production-derived real data as sample or synthetic data.
- Do not include credentials, tokens, passwords, personal contact information, or unnecessary customer/employee/vendor details.

## 5. Describe results and verification

- State observable outcomes, not assumptions.
- Prefer `Confirm that the status changes to **Received**.` over `The transaction should be successful.`
- Distinguish a preview from a saved/accepted transaction.
- Distinguish a button click from a completed operation.
- Describe the confirmation message exactly when it is stable and verified. Put exact text in quotation marks only when the application displays it verbatim.
- Include a database check in the user guide only when it is a user-accessible application result. Keep SQL, table names, and internal diagnostics in the technical `Workflow.md`, not the user PDF.
- If a result varies by configuration or role, say so plainly and identify the applicable condition.

## 6. Warnings, notes, and troubleshooting

- Use `Important` for an action that can cause data loss or an irreversible result.
- Use `Note` for useful context that does not block the task.
- Use `Tip` sparingly for an efficiency improvement that is verified.
- Do not use warning callouts as decoration.
- Troubleshooting entries must pair a recognizable observation with a safe next action.
- Never tell the reader to retry a potentially destructive operation until its prior result has been checked.
- Do not tell the reader to bypass validation, ignore an error, or modify production data.

## 7. Titles and headings

- Use sentence case: `Complete a receiving transaction`, not `Complete A Receiving Transaction`.
- Keep titles action-oriented and specific to one user goal.
- Use stable section labels from the approved template: `PURPOSE`, `PROCEDURE`, `COMPLETION`, `VERIFICATION`, `TROUBLESHOOTING`.
- Use the same term for the same business object throughout a guide and across guides.
- Do not repeat the full guide title in every section heading.
- Avoid vague headings such as `Other`, `Miscellaneous`, or `More information`.

## 8. Sentence mechanics

- Prefer short sentences, typically 8-22 words.
- Use present tense.
- Use active voice.
- Use numerals for quantities, identifiers, dates, times, and numbered steps.
- Use the date format established by the application or plant procedures. Do not silently convert a date format.
- Use consistent units and separators.
- Use ASCII hyphens in ordinary prose unless the approved typography explicitly supports a different glyph.
- Avoid unexplained abbreviations. Define an acronym on first use unless it is universally understood by the intended audience.
- Avoid vague pronouns such as `it`, `this`, or `that` when multiple controls or records are in context.

## 9. Screenshot references

- Each screenshot must illustrate the action described immediately before or after it.
- Refer to it as `Figure 1`, `Figure 2`, etc., only when the figure number appears in the PDF.
- Write concise captions that describe what the image proves: `The receiving form is open and ready for entry.`
- Never describe a UI element that is not visible or verifiable in the image.
- Crop irrelevant desktop areas while retaining enough context to identify the application screen.
- Hide or avoid sensitive production-derived data. Do not alter screenshot content to fabricate application state.

## 10. Consistency review across the guide set

Before publication, compare the guide against existing guides and the terminology register. Check:

- Same name for the same module, screen, button, field, and business object.
- Same verb for the same UI action.
- Same format for dates, quantities, IDs, warnings, notes, captions, and footers.
- Same naming pattern for titles and output files.
- Same level of detail and voice.
- No conflicting instructions between related workflows.

The user PDF is not a developer reference. Keep code paths, event handlers, SQL, test fixture internals, and automation commands in `Workflow.md` or technical references.
