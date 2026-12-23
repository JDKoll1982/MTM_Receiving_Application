# Editorial review and design changes

Date: 2026-12-22. Scope: supplied update-catalog archive, not a new Git audit or release.

## Findings and corrections

| Original issue | Reviewed correction |
|---|---|
| Some illustrations and section headings were separated from their feature text, creating orphaned content and extra pages. | Size each feature card at build time, including illustration and caption; place the whole card on one page and start categories on their own pages. |
| Long technical titles, repetitive descriptions, generic no-action statements and inconsistent instructions made the document harder to scan. | Rewrite all 28 records in operator-oriented language; consistent Before / Now / Benefit (Impact for removed features) / Find it / What to do / Note fields; omit redundant no-action statements. |
| Removed workflows could read like deletions of historical data, or benefits rather than changed behavior. | Clarify what view is removed, what remains, which replacement workflow to use, and where historical access is not confirmed. Highlight the two required actions and link them from the overview. |
| Print availability, cached lookups and version mismatches needed more cautious wording. | Separate application-side label generation from printer availability; distinguish a saved copy from live data, and warn that version mismatch does not establish compatibility. |
| Diagrams used production-looking identifiers and unclear labels, and Scanner improvements lacked a visual. | Redraw all 13 diagrams, add one Scanner diagram, use fictional example values, improve contrast and labels, and distinguish every diagram from a screenshot. |
| Original README still opened with temporary-kit deployment instructions despite already being installed. | Replace with permanent directory integration and rebuild instructions. Retain historical instructions separately; only remove verified temporary staging, never permanent docs. |
| Original validation required a live repository even when reviewing an exported archive, and did not prove features and figures shared a page. | Add standalone pinned-evidence checks, optional exact Git verification, same-page checks, bookmark/link checks, margin checks and render sequence validation. |
| NEW-008 has target/test evidence but no commit SHA. | Preserve this entry and its original evidence; explicitly identify it as working-tree-only in the evidence source and flag release confirmation in the draft. Do not invent a commit. |

## Preserved

All 28 feature IDs, category membership, original cited evidence, audit endpoints, history inventory, commit ledger, exclusions, installation manifest, sample mockup and original verification claims. The original QA report is retained as `qa-report-original.md`; it is not the current QA report. Feature titles in the evidence index now match the edited source. The original installation README is kept for provenance.

## Follow-up — Batch Edit removal (2026-12-22)

Batch Edit was removed from Receiving Edit Mode after the pinned tip. `NEW-005` was retitled and rewritten to describe the remaining selection summary, reconciliation, batch report and Reprint handoff; its Batch Edit capture was withdrawn (`images/illustration-receiving-batch.png` removed). The catalog now has 25 pages, 13 visuals, 32 bookmarks and 25 page renders. History, ledger, audit endpoints and the 28 feature IDs are unchanged.

## Limits

Review of the exported artifacts cannot establish that every source claim is correct or that the proposed release is deployed. Original source and test verification is attributed to the implementing agent. No app code, production database or deployment was changed, and no runtime screenshots were captured. Final publication still requires approval and release verification.
