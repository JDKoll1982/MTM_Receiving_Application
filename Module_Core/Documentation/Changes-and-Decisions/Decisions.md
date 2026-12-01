<!--
[DOC-META-START]
- File Name: Decisions.md
- Description: Dated record of decisions taken in Module_Core that a later reader would otherwise relitigate.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 8-14: ## 2026-12-01 - The 101-type reference cycle is a shared-helper tangle, not a defect
[DOC-META-END]
-->

# Decisions

## 2026-12-01 - The 101-type reference cycle is a shared-helper tangle, not a defect

**Reported**: the dependency scan raised one `cycle` finding of low severity spanning 101 types,
`App ↔ MainWindow ↔ Dialog_FuzzySearchPicker ↔ Helper_UI_ContentDialogTheme …`.

**What the code shows**: every edge in that set is a static member read, a `typeof` argument, or an
attribute argument. All the types live in one assembly, there is no constructor cycle, and the
container cannot deadlock on construction.

**Decision**: leave it. The finding's own detail agrees that "nothing here blocks construction", and
breaking the tangle would mean introducing seams between the app host, its shell window, and a
shared helper library — churn for a metric, not a defect to fix.

**What would reverse it**: the types moving into separate assemblies, where a real compile-time
cycle becomes possible.

**Recorded by**: spec `010-convention-dead-code-removal`, finding triage.
