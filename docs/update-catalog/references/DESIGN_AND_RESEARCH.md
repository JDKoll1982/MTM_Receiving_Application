# Design and research reference

Research performed December 22, 2026. The recommended solution is a cumulative, user-facing **update catalog**, not a developer log. This is an original MTM-inspired design using an restrained industrial palette rather than reproducing another product's interface.

## Research findings and application

| Source | Useful pattern | How this kit adapts it |
|---|---|---|
| [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) | Curated, meaningful changes separated by change type, not raw commits. | Use New, Updated (including visible fixes), Removed; endpoint-based deduplication. |
| [Visual Studio Code release notes](https://code.visualstudio.com/updates/v1_151) | Version/date, introductory context and structured topic-based release communication. | Use a short overview and contents; group change pages by category then module. |
| [K15t release-note guide, p. 2](https://www.k15t.com/__attachments/a_e468542959079197b6ca7039eff64ba35f47d2353eea50fa98b257e52e3d0640/Release%20Notes_A%20Guide%20to%20Improving%20Communication%20With%20Users_Checklist.pdf#page=2) | Lead with meaningful updates, use appropriate media and headings, avoid long paragraphs. | Prioritize important workflow changes, concise summaries and before/after visuals; minor fixes in compact groups. |
| [LaunchNotes release-note writing guide](https://www.launchnotes.com/release-notes/how-to-write) | Put required actions early; identify affected audience and relevant limitations. | Put action/removed changes on the overview, repeat context at the affected feature, include role and verified alternatives. |
| [Microsoft Style Guide - writing instructions](https://learn.microsoft.com/en-us/style-guide/procedures-instructions/writing-step-by-step-instructions) and [formatting UI instructions](https://learn.microsoft.com/en-us/style-guide/procedures-instructions/formatting-text-in-instructions) | Concise, task-led headings and ordered, input-neutral steps; UI names match the interface. | Short steps and precise labels; bold controls in instructions. |
| [Git log reference](https://git-scm.com/docs/git-log) | Distinguishes topological and timestamp-based order; reverse traversal and commit filters. | Oldest literal-message candidate selects base; pinned two-dot range selects all subsequent reachable commits; topological oldest-first review. |

### Why this layout

A chronological engineering changelog would be hard to read for operators, especially when one feature spans many commits. A marketing-only brochure would hide removed behavior and minor changes. A long how-to manual would bury the changes. The hybrid catalog uses a quick overview, then detailed cards on major topics and compact lists for small visible fixes. Provide a separate full evidence ledger to the reviewer.

## Document system

- US Letter portrait (612 x 792 points), 42 pt margins; page number and short running title. Print-friendly white pages with a slate header and color-coded category markers.
- Accent colors: dark navy #172C3B, teal-green #176E57 New, blue #215D9A Updated, burnt umber #A4482D Removed. Pale tints behind relevant groupings; category name always present (not color alone). Text #182A35; secondary #465B66; border #D8E2E7.
- Typography: a readable sans-serif; title 28–36 pt; page heading 25–30 pt; feature title 18–21 pt; body 11–12 pt; caption/metadata >=9 pt. Prefer 12 pt for critical instructions. Keep text blocks left-aligned.
- Hierarchy: first-page application/title/context => action summary => navigation; category pages contain clear title, relevant role/location, what changed, why it matters, visual, instructions/limitations.
- Visual: real sanitized screenshots in production; focus on changed screen region; matching scale for before/after. Diagram fallback clearly labeled. Do not use generic imagery that takes room from useful content.
- Content density: major change one page or one large card; minor changes in 2–4 sentence compact rows. No arbitrary fixed page count. Avoid splitting a card or using tiny text to squeeze it in.
- Screenshots: readable at print size; caption and callouts aligned. Use source-confirmed concise alternative text in Markdown. Keep any annotated/redacted static image in images/.
- Overview page: show verified section counts once complete, list essential actions at top, then page references. If a long catalog, add linked contents/module index. In the mockup, counts are explicitly sample examples, not totals.
- Use consistent headings, footer page numbers, readable margins and a semantic reading order. Build bookmarks, tagged PDF if available, and a Markdown companion. Do not claim PDF accessibility compliance without testing.
- Use official logo only if found and approved; the sample has a text wordmark.

## Content rules / examples

| Avoid | Prefer |
|---|---|
| “Refactored checkbox binding” | “Select the group checkbox to select or clear all labels in that group.” |
| “Removed History VM” | “The Scanner History tab is no longer available.” |
| “Integrated cached DB source pill” | “Check which data source is answering your Infor Visual lookups.” |
| “Performance was improved 50%” | Omit unless measured under documented conditions. |
| “Removed historical data” | “The History tab was removed”; never infer data deletion. |

Use the same vocabulary consistently: New, Updated, Removed; “Select” not “click”; “Open” for apps/pages; exact verified control labels. Use user role, location, change, outcome and action (if needed). When a previous and new state matter, compare them directly. No praise, hype, engineering terminology, screenshots with PII, or claims of physical scanner hardware.

## Repository reconnaissance (not a full release audit)

GitHub connector verified:
- [Original 6.0.0 bump](https://github.com/JDKoll1982/MTM_Receiving_Application/commit/fbb64ec3d78e457005799b7bcac3eb4ea01b90cb) dated 2026-11-23.
- [Later revert](https://github.com/JDKoll1982/MTM_Receiving_Application/commit/3c750d91c70f97508485cad8df901dad7d11a0ca) dated 2026-12-17.
- [Branch snapshot](https://github.com/JDKoll1982/MTM_Receiving_Application/commit/6396d924da273bc9fc535bc5f1a46f652b0a7bfd); [comparison](https://github.com/JDKoll1982/MTM_Receiving_Application/compare/fbb64ec3d78e457005799b7bcac3eb4ea01b90cb...6396d924da273bc9fc535bc5f1a46f652b0a7bfd) 278 commits ahead, 0 behind; selected baseline is common ancestor. GitHub comparison is not exhaustive per-file evidence; local Git audit required.
- Sample mockup items from latest commit's diff: title-bar Infor Visual source indicator (V, C, ?, !); clickable saved-label group checkbox; removal of Scanner History tab. Source paths: MainWindow.xaml, Module_Shared/Views/View_Shared_PrintSavedLabelsPage.xaml, Module_Shared/Models/Printing/Model_PrintSavedLabelGroupViewModel.cs, Module_Scanner/Views/View_Scanner_Main.xaml and removed View_Scanner_History.xaml. The latest commit confirms immediate before/after behavior but not complete original-release endpoints.
- [Other Labels to Print Labels rename](https://github.com/JDKoll1982/MTM_Receiving_Application/commit/ed07ba309b8258ad79bcb053cd38de892eb5fc73), 26 commits before pinned tip, verified diff includes old/new label. Candidate only until baseline/end-state audit.
- No Windows runtime, live app screenshots, deployment or exhaustive diff review was undertaken. Sample visuals are diagrammatic and expressly marked. No claims that these examples are currently deployed or that any data was erased.

## Approval/quality rubric

All pages are rendered and inspected; no overflow, clipping, inconsistent headers, inaccessible low-contrast content. Every final user-facing claim is tied to a verified feature record; no unsubstantiated numbers or phantom screenshots. The final catalog is based on source and safe runtime evidence, not commit titles.

### Additional endpoint spot checks

GitHub file reads at the original baseline and pinned tip confirm that `Module_Scanner/Views/View_Scanner_Main.xaml` contains the History tab at baseline and not at tip, and that `MainWindow.xaml` has no `VisualSourcePillHost` at baseline but does have it at tip. The current saved-label group view and model exist at tip but the same paths could not be retrieved at baseline; check moved files and predecessor behavior before declaring that item Updated rather than New. The Print Labels rename is verified in its intermediate commit and the tip's MainWindow.xaml contains Print Labels; inspect the original baseline navigation before classifying the cumulative feature. In mockup pages, "Before" means immediate pre-change behavior as demonstrated in the commit diff, not necessarily the original release state.
