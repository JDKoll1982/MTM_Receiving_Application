<!--
[DOC-META-START]
- File Name: Change-Log.md
- Description: Dated log of changes made in this module.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 7-9: ## 2026-12-01 - Private field naming
[DOC-META-END]
-->

# Change Log

## 2026-12-07 - Master label tests

- New tests for the payload builder (both separators, field order, empty lots, comma preserved, separator substitution, invariant quantities), the master label service and its clear path, the shared dialog (empty selection, mixed identity, save then launch, unconfigured file, multi-label indices, 960 pieces into five 192s), path resolution precedence, the three settings round-trips, and the Volvo action-row contract.
- All use `TEST-` data and run in the unit suite.
- Feature: `specs/019-master-label-print`.

## 2026-12-01 - Private field naming

- Renamed 35 private fields to the repo naming rule: `_camelCase` for an instance field, `s_camelCase` for a static field.
- Source: `convention-violations.json` rules `naming.static-field-s` and `naming.private-field-underscore`, applied by spec `008-convention-naming-fields`.
- Behaviour unchanged. Build and test suite green after the rename.
