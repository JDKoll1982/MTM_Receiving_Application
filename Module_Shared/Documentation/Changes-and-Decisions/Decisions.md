<!--
[DOC-META-START]
- File Name: Decisions.md
- Description: Dated record of decisions taken in Module_Shared that a later reader would otherwise relitigate.
- Last Updated: 2026-12-01
- Quick TOC:
  - Line 8-26: ## 2026-12-01 - Part-number padding rules have one parser, not three
[DOC-META-END]
-->

# Decisions

## 2026-12-01 - Part-number padding rules have one parser, not three

**Decision**: `Model_SharedLookupPrefixPaddingRule.ParseMany` is the only reader of the stored
padding-rule JSON. The three view-level copies are gone.

**Why**: the rule was implemented three times in three modules with three different contracts —
`JsonSerializer.Deserialize` in Receiving's edit mode, `JsonDocument` walking with case-insensitive
property lookups in Receiving's PO entry, and a second `JsonSerializer` call in Scanner. A change to
how padding rules are read had to be made three times and could silently miss one.

**Why the shared model is the right home**: Scanner must not reference Receiving, and Receiving must
not reference Scanner, so neither module's view model can own the parser. `Module_Shared` is the only
place both already depend on.

**Behaviour**: unchanged for matching. `AppliesTo` compares with `OrdinalIgnoreCase`, so the parser
normalising the stored prefix to upper case cannot change which values match. The parser is a
superset of all three previous readers: it accepts a number written as a number or as a string, and
matches property names in any case.

**Rejected**: merging the two Receiving call sites into a Receiving view model, which Scanner could
not reach; and leaving three copies with a comment, which is the defect.

**Recorded by**: spec `012-convention-codebehind-thinning`.
