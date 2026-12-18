# Feature input: Exhaustive Label Printing and Reprint workflow audit

Read `../00-SHARED-CONTEXT.md` and the workflow inventory contract from prompt 04.

## Outcome
Audit `Module_LabelPrinting` and `Module_Reprint` as a bounded printed-output feature area.

## Requirements

1. Inspect actual label layout definitions, supported label types, UI selection/preview actions, printer routing, output formatting, reprint lookup/history, services, DAOs, stored procedures, and error behavior.
2. The repository describes label generation as application-owned layouts. Do not assume LABELVIEW is needed or add a dependency on it.
3. Identify the two actual application printer-type settings from source. Record exact setting keys/names, UI/configuration surfaces, defaults, and the workflow types using each. Do not guess.
4. Distinguish creating a new label from finding/reprinting an existing label where the user steps or database effects differ.
5. Trace each action to expected UI state, any MySQL stored procedure, and generated output. Never write to Infor Visual.
6. Document Session 2 print routing: each app printer-type setting is temporarily set to Windows `Microsoft Print to PDF` for the corresponding workflow. Generated print PDFs are saved in `generated-outputs/`, separate from How-To PDFs. No physical printing.
7. Assign stable workflow IDs. Create one workflow document, screenshot plan, and image directory for every distinct workflow. Include generated-output folders where relevant.
8. Update module coverage, workflow inventory, traceability, and audit history. Repeat independent passes until no label/reprint task is missing.
9. Do not print, capture final screenshots, or create final PDFs during Session 1.
10. If Companion marks the feature `oversized`, split Label Printing and Reprint into separate specs before planning.

## Acceptance

All current label-printing and reprint workflows are source-traced. Both printer-type settings are identified from code and the reversible PDF routing contract is documented.
