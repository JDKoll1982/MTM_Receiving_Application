# MTM Print Actions — Phase 2 refactor kit

**For the implementer:** Copy the extracted `MTM_Print_Action_Refactor_Kit/` folder into the root of MTM_Receiving_Application. Open `AGENT-PROMPT.md` in VS Code Copilot / your coding agent. This is a temporary handoff, not a new app project. Read repository instructions and the source before editing. After all approvals and checks, move any enduring decisions/test fixtures into the repository's established structure and delete only this temporary kit folder (never existing assets or source).

**Baseline:** [Module_Receiving-MultiFix-Branch](https://github.com/JDKoll1982/MTM_Receiving_Application/tree/Module_Receiving-MultiFix-Branch), commit `25beecc12f02377ff73732a38431ea97dc1fb1ba`, 2026-12-28, “fix(printing): honor favorite comment orientation.” The graphical 14-action landing page is already implemented; the task is downstream. If HEAD has advanced, reconcile the changes before implementing, rather than checking out or overwriting newer work.

## Start here

1. Open [design/index.html](design/index.html) in Edge/Chrome locally. It is a navigable visual gallery with 17 UI concepts and 21 document/label concepts, all self-contained in the kit (no internet needed). Each UI/print concept is editable HTML/CSS. These are static **visual specifications**, NOT a runtime WinUI screen or a printer-ready document.
2. [AGENT-PROMPT.md](AGENT-PROMPT.md) — execution instructions.
3. [implementation/01-REPOSITORY-AUDIT.md](implementation/01-REPOSITORY-AUDIT.md) — what was inspected, actual dispatch and shared pipelines.
4. [implementation/02-UI-REFACTOR.md](implementation/02-UI-REFACTOR.md) — reusable WinUI styling, layout, accessibility.
5. [implementation/03-PRINT-REFACTOR.md](implementation/03-PRINT-REFACTOR.md) — printed document architecture and physical safety.
6. [implementation/04-ACTION-SPECS.md](implementation/04-ACTION-SPECS.md) — action-by-action checklist with source paths, preserved behaviors, UI and output references.
7. [implementation/05-IMPLEMENTATION-ORDER.md](implementation/05-IMPLEMENTATION-ORDER.md) — phased execution and gates.
8. [validation/QA-CHECKLIST.md](validation/QA-CHECKLIST.md) — required regression, visual and print verification.

## What changes

- Eight input ContentDialogs, two shared saved-label window entry points, and four hosted workflows become coordinated native dark/light WinUI surfaces. No extra modal layer is introduced.
- Shared print-preview chrome is improved once and reused; label UI and document output remain separate concerns.
- 6×4 and 11×8.5 label output, normal paper reports, table pagination, readable handwriting space and reference-book layout are reviewed; changes to common templates are verified across their callers.
- Existing hub icon art and real MTM logo are included in `design/source/assets/` for design reference only; reuse the assets already registered in the application. Do not add duplicates or new icons unnecessarily.

## Limits and evidence

The source audit was conducted against the pinned GitHub branch, not a running Windows installation. All values are invented illustrative values; placeholder marks and bars must never be printed or scanned. The source mockups intentionally omit many rare-field states; the current implementation and action specs are authoritative. Native controls and actual paper layout must be reviewed on Windows. The local headless Chromium executable was unavailable here, so the gallery uses browser-rendered HTML rather than pre-rendered PNG screenshots; opening the gallery reconstructs the visuals directly. For optional PNG exports, run `python design/source/build_mockups.py`, install Playwright + Chromium in your design tooling environment, then `python scripts/render_mockups.py`. Do not add these dependencies to the WinUI project. The kit's visual examples are not a guarantee of physical fit or printer calibration.

**Scope:** No repository changes or live data operations have been performed by this handoff. Do not print to physical production printers or write to production DB. Use Save to PDF and a cloned/test database or mocks for development; real stock and scanner validation require operator authorization.
