# Verification record

Date: 2026-12-22
Branch: 024-database-full-snapshot-clone
Baseline: `fbb64ec3d78e457005799b7bcac3eb4ea01b90cb` (6.0.0 release bump; confirmed by user after unrelated 26.0.0 dependency match excluded)
Tip: `b4346af2aaae364ddbecc2d1535d888d3821a4c5`
Range count: 279 commits (`git rev-list --count base..tip`)

## Gates

- History is complete (`git rev-parse --is-shallow-repository` = false) and remote branch head matched local HEAD before analysis.
- `git merge-base --is-ancestor $base HEAD` exited 0.
- Literal 6.0.0 matches: `fbb64ec3` original release bump, `3c750d91` revert, and unrelated `41b0b313` (dependency string `Verify.Xunit 26.0.0`). User confirmed `fbb64ec3` as baseline.
- Ledger: 279 rows, 279 unique SHAs, exactly equal to history inventory; 98 user-facing, 41 mixed, 135 internal-only, 5 duplicate; 0 needs-review.
- Catalog: 28 features — New 11, Updated 15, Removed 2. Every cited commit exists and is inside the audited range.
- Illustrations: 13 source-verified illustrations created in `images/`; all explicitly label `Illustration, not a screenshot`.
- PDF: 25 pages, US Letter (612 x 792), embedded Lato fonts, selectable text, 31 outline/bookmark entries. Renders: 25 PNG pages at 144 dpi (1224 x 1584), plus contact sheet.
- Markdown companion rebuilt from the same JSON.

## Runtime verification status

Runtime capture against live production was intentionally not performed. No live database writes, Infor Visual writes, deployments, production labels or emails were used. Source, tests and module change logs were cross-checked; unsafe or unavailable runtime claims are marked as source-verified. Illustrations are diagrams, not screenshots.

## Commands run

```powershell
python docs/update-catalog/scripts/inventory_history.py --repo . --ref HEAD --baseline fbb64ec3d78e457005799b7bcac3eb4ea01b90cb --out docs/update-catalog/internal/history.json
python docs/update-catalog/scripts/build_catalog.py
python docs/update-catalog/scripts/validate_catalog.py
python -m unittest discover -s docs/update-catalog/tests -v
```

## Application and release validation

- `dotnet build MTM_Receiving_Application.csproj --nologo -p:OutDir=artifacts\verify\bin\` — succeeded (0 errors).
- Targeted unit tests: `ViewModel_Shared_VersionStatusTests`, `TitleBarVisualSourcePillTests`, `Service_OnStartup_AppLifecycleTests`, `ConventionGuardTests` — 17 passed, 0 failed.
- `Test-MtmVersionConsistency.ps1 -ExpectedVersion 7.0.0 -PreviousVersion 6.0.0` — PASS (11 checks, 2 non-blocking warnings about unrelated historical/version mentions).
- `Test-MtmUpdatePage.ps1 -Version 7.0.0` — PASS (32 checks).
- `python -m unittest discover -s docs/update-catalog/tests -v` — 3 passed.
- `python docs/update-catalog/scripts/validate_catalog.py` — passed (28 features: New 11, Updated 15, Removed 2; 279 ledger rows; 25 renders).
- Temporary kit folder removed after verification; permanent installed files and generated outputs validated without staging.

## Limitations

- No live UI screenshots or before/after runtime captures were produced because no isolated test runtime was approved for this task.
- PDF is not tagged PDF/UA.
- Publication approval has not yet been given; the catalog is a review draft.

## Editorial review follow-up — 2026-12-22

The preceding record is the **original implementing agent's historical verification**; it describes the original 25-page draft and its own application tests. The reviewed replacement is 25 pages, 13 visuals, 32 bookmarks and 25 page renders. The archived 279-commit inventory and audit endpoints remain unchanged; `NEW-005` was updated on 2026-12-22 to remove Batch Edit after it was removed from Receiving Edit Mode. NEW-008 was documented from the working tree; its evidence has no commit SHA, as explicitly recorded in the updated draft. It requires release confirmation before publication. The editorial pass did not rerun the original application tests, Git history collection or live workflows. See `qa-report.md` for current results and `editorial-review.md` for specific changes.

## Update — version 7.0.1 catalog (2026-12-23)

The preceding records remain the historical 279-commit audit. The catalog was refreshed after the version 7.0.1 release bump and the 2026-12-23 working-tree Receiving Edit Mode follow-up.

- Re-pinned range: baseline `fbb64ec3d78e457005799b7bcac3eb4ea01b90cb` to tip `f7cc68997f05a6966f712834ec947f5196739624`; 300 commits.
- Regenerated `internal/history.json` with `inventory_history.py --ref HEAD --baseline fbb64ec3...` (written to `history.extended.json`, then moved over `history.json`); ledger extended to 300 rows (145 internal-only, 107 user-facing, 43 mixed, 5 duplicate; no needs-review).
- Catalog: 30 features (New 12, Updated 16, Removed 2), 13 visuals, 26 pages, 34 bookmarks, 26 page renders plus contact sheet.
- Commands run:
  ```powershell
  python docs/update-catalog/scripts/inventory_history.py --repo . --ref HEAD --baseline fbb64ec3d78e457005799b7bcac3eb4ea01b90cb --out docs/update-catalog/internal/history.extended.json
  python docs/update-catalog/scripts/build_catalog.py
  python docs/update-catalog/scripts/validate_catalog.py --repo .
  python -m unittest discover -s docs/update-catalog/tests -v
  ```
- Result: catalog validator passed (`30 features (New 12, Updated 16, Removed 2), 300 ledger entries, 26 pages/renders, 13 visuals, 34 bookmarks`, exact pinned Git range plus archived ledger); 3 history-helper tests passed.
- Source-side Receiving edit-diff/save changes were separately covered by the Module_Receiving unit test run on 2026-12-23: 558 passed, 0 failed. No production database, Infor Visual, deployment, install or live app capture was used for this catalog pass.
- Working tree after the pinned tip contains the reconciliation strip removal and Part ID / PO Number cell-save correction; both are documented as draft follow-ups in `NEW-005` and `exclusions.md` and require confirmation before the next versioned release.
