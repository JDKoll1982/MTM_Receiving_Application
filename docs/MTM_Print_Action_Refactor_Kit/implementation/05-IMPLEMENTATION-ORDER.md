# Implementation order — check off in sequence

## Phase 0 — Baseline and safety
- [ ] 0.1 Read AGENTS and all applicable repo instructions; record HEAD, dirty files, target branch and selected build configuration. Protect existing edits.
- [ ] 0.2 Reconcile catalog, gating and dispatch with 14-key matrix. Walk dialogs, pages, windows, services/templates and all shared callers. Record any baseline drift.
- [ ] 0.3 Locate app theme resources/current card art; confirm available WinUI controls and print configs. Inspect last orientation change.
- [ ] 0.4 Prepare approved test DB or mock fixtures; no live writes, no physical printer. Establish Save to PDF as test path; store actual baseline screenshots/print PDFs with synthetic data only.
- [ ] 0.5 Capture each current action state and printed variant. Record data fields, geometry, page counts, ordering, conditions, preview settings, source paths and tests. Mark unavailable Windows/physical checks explicitly.
- [ ] 0.6 Compare each mockup with actual UI and output. Document design changes vs preserved fields. Request approval for geometry/customer labels, behavior changes, new dependencies or real physical printing.

## Phase 1 — Shared UI foundation (no print changes)
- [ ] 1.1 Inspect current styles; reuse native header/group/form/footer design tokens. Add shared resources only if necessary, theme-aware and x:Bind only.
- [ ] 1.2 Implement native accessibility, error/busy states, focus and sizing with current XamlRoot/hosts.
- [ ] 1.3 Validate theme/scaling and verify no hub navigation/card artwork change.

## Phase 2 — Input views and workflows
- [ ] 2.1 End of Day, Heat/Lot, Analytics — compact grouped forms; run current tests.
- [ ] 2.2 Delivery — full filter controls and scroll behavior; Part Dossier — mode state; Transaction — dates/locations.
- [ ] 2.3 Message — live preview, PO validation and presets; Book — selection scope and cover/TOC.
- [ ] 2.4 Rack and Home/Die hosted workflows — actual host, lists, ranges and tab state.
- [ ] 2.5 Shared saved labels page — Receiving/Dunnage modes, close-after-printing and lot card gating.
- [ ] 2.6 Lot card page and reprint chooser/history — preserve module/queue scope and commands.
- [ ] 2.7 Shared preview chrome — no printer/print model behavior change; favorite comment orientation regression.
- [ ] 2.8 Run tests and visual review for all 14 and supplemental views. Correct fit before print development.

## Phase 3 — Paper reports
- [ ] 3.1 Add failing regression specimens for title-only page, exact-fit spill, multi-section, long values and transaction handwriting height (verify source inference with tests).
- [ ] 3.2 Propose scoped report profile, default unchanged for other call sites; common plan measures rows, header/caption height, page-break rules. Align GDI + QuestPDF implementations; no duplicate renderer.
- [ ] 3.3 End of Day: printed count/cap, repeated headers, group boundaries; Delivery: 13 columns and saved orientation/column order.
- [ ] 3.4 Analytics: generated chart, actual stats and caption; Dossier: grouped part content and no orphan title; Transaction: six write-in rows/part.
- [ ] 3.5 Heat/Lot: saved visible columns and companion output; actual glyphs/colors.
- [ ] 3.6 Book: compare existing specialized style/renderer output; refine only identified defects. Test cover/TOC options and actual pages, photos and custom rows.
- [ ] 3.7 Render all actual generated report PDFs, compare preview and print, test unrelated table callers. Fix defects and rerun.

## Phase 4 — Label templates (physical review gate)
- [ ] 4.1 Snapshot geometry and all named elements; inventory downstream shared callers. Obtain approval before changing calibrated/customer-required layouts.
- [ ] 4.2 Rack/Home/Die: direction arrows, correct part/location and groups, code39, actual stock.
- [ ] 4.3 Message: text/conditional footer/PO/boxes, live preview parity.
- [ ] 4.4 Receiving normal/mini and Dunnage normal/mini: fields, statuses, all special banners, warning and revision variants.
- [ ] 4.5 Volvo normal: existing Code128 data, V-EMB fields. Lot cards: exact 4×2 cut grid, glyphs and count.
- [ ] 4.6 Test source label snapshots, PDF sizes/fit, no scan/geometry change without approved physical testing. Reprint and saved paths share templates, retest both.
- [ ] 4.7 Operator sign-off on actual stock/scan/cut registration and customer format where required. Do not claim complete production readiness if pending.

## Phase 5 — Integration and delivery
- [ ] 5.1 Run repo formatting/lint/build/tests using installed toolchain; no test suppression. Repo baseline uses solution and separate test build:
      dotnet build MTM_Receiving_Application.slnx
      dotnet build MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
      dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
  Check repo-specific platform/architecture flags and instructions first. Use named targeted filter(s) derived from actual test class names early; full suite before handoff. Test project may need explicit platform and Windows SDK.
- [ ] 5.2 UI automation/manual: keyboard, scaling, selected and disabled states, each hub route; capture actual screenshot for each.
- [ ] 5.3 Actual PDFs: render every page to images and inspect for clipping, missing fields, pagination, geometry, blank space and barcode safety. Compare preview/print.
- [ ] 5.4 Record all 14 actions with source changes, screenshot/PDF evidence, test outcomes, failures/blocked physical verification and tradeoffs. Reconcile output against actual source model fields, not mockup alone.
- [ ] 5.5 Verify no environment/temp artifacts, old/broken links, duplicate app assets, production connection/printer changes, unrelated edits or secrets. Restore only test-specific configuration to approved baseline after testing; never modify production DB.
- [ ] 5.6 Move enduring notes/fixtures/tests into repo conventions; after confirmed handoff delete the temporary kit only. Do not push automatically.
