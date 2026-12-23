# Audit exclusions

Baseline: `fbb64ec3d78e457005799b7bcac3eb4ea01b90cb` (6.0.0 release bump)
Tip: `b4346af2aaae364ddbecc2d1535d888d3821a4c5` (024-database-full-snapshot-clone)
Range: 279 commits

## Added and removed inside the range (not published as net changes)

- **Shared Print Window shell** — commits `2ee1a5ef`, `0257c342`, `3dced482` added a shared print-window shell. Commit `617e95ce` replaced it with plain print buttons and the shared preview. No print-window shell is present at the tip; the final print actions are covered by `NEW-001`.
- **Expanded Print Labels panels** — commit `2e1750b0` introduced eight Print Labels panels, including Receiving Labels, Non-Inventoried Labels and Volvo Labels. Commit `a5dca605` removed those three panels and kept the final five. `NEW-002` describes only the final five panels.
- **Version 6.1.0 bump then revert** — commit `54dfe7c5` raised the version to 6.1.0 and published the 6.1.0 page; commit `3c750d91` reverted the version sources to 6.0.0. The version bump/revert metadata is not a user-facing feature; the audit still counts the underlying product changes.
- **Material Availability block-document builders** — commit `f3339e2a` retired unused block-document builders. They had no reachable production path; Stock & Supply prints its reports through its browser document flow.
- **Print Labels page card hub and Other Labels card list** — commit `b9feb146` added a card hub; commits `2e1750b0` and `a5dca605` rebuilt it as collapsible panels. `NEW-002` describes the final Print Labels page only.

## Working-tree change after the pinned tip

- **Batch Edit window** — added inside the audited range (the `NEW-005` commits) and removed from Receiving Edit Mode in the working tree on 2026-12-22. Because it was not present in baseline 6.0.0, the net change is not published as a New or Removed feature; `NEW-005` now describes the remaining selection summary, reconciliation, batch report and Reprint handoff.

## Internal, duplicate, reverted and non-user-facing dispositions

- Conventions, analyzer cleanup, type ramp/spacing/colour token refactors, test additions, docs and skills are recorded as `internal-only` in `commit-ledger.jsonl` (135 commits).
- Merge commits (`5efd52a3`, `d19f93ca`, `3dced482`, `7101bc76`, `d4e8a886`) are recorded as `duplicate`; their branch content is audited on the individual commits.
- Version/deployment metadata, database snapshot dumps and test-only commits are internal-only.
- The 278th/279th commits (`6396d924`, `b4346af2`) are mixed; their user-facing parts are mapped to `NEW-007`, `UPD-002`, `UPD-003`, `UPD-004`, `UPD-009`, `UPD-010`, `UPD-011`, `UPD-015`, `REM-001`.

## Net removals that ARE published

- `REM-001` — Scanner History tab: present in baseline `View_Scanner_Main.xaml` and `View_Scanner_History.xaml`, deleted at tip.
- `REM-002` — Receiving Label Overlay window: present in baseline Label Overlay views/services/settings, deleted at tip and replaced by the application print actions.
