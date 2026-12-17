# LABELVIEW Label Files — Reverse Engineering and Current Printing

Last reviewed: 2026-12-17

This folder contains the source `.lbl` files and the evidence produced when those files are structurally
parsed. The `decryption_notes` directory name is retained for compatibility with existing tools,
tests, and links; it is a **historical name**, not a claim that the files have been cryptographically
decrypted.

> **Important distinction:** the current MTM code does not decrypt password-protected LABELVIEW files.
> `tools/labelview-parser` reads supported OLE2/TEKLYNX records and decodes the fields it understands.
> The runtime application either prints from native C# templates or opens the original `.lbl` through
> Windows/LabelView when a LABELVIEW fallback is offered. Neither path calls the parser as a runtime
> decryption service.

## Start here

| Document | Purpose |
| --- | --- |
| [Label Reverse-Engineering Process](Label-Reverse-Engineering-Process.md) | Authoritative workflow for examining a `.lbl`, preserving evidence, validating a decode, and rebuilding a native template. |
| [Parser README](../../tools/labelview-parser/README.md) | How to run the current parser, what it extracts, its output files, and its limitations. |
| [LabelView parsing skill](../../.github/Skills/labelview-lbl-parsing/SKILL.md) | Short instructions for an AI coding agent asked to inspect a `.lbl`. |
| [LBL format reference](../../.github/Skills/labelview-lbl-parsing/references/lbl-format.md) | Project-specific description of the serialization primitives the current parser actually reads. |

## Source labels

The committed inputs are under [`label_files/`](label_files/). The current set contains six LABELVIEW
2022 label files: four 11 x 8.5 inch landscape labels and two 6 x 4 inch landscape labels.

## Generated evidence

Each label has a folder under [`decryption_notes/`](decryption_notes/) containing some or all of:

- `<LabelName>.json` — machine-readable parser output.
- `<LabelName>.md` — stream inventory, data-source strings, variables, formulas, form fields, object geometry, validation result, and preview references.
- `<LabelName>.preview.png` — extracted embedded LABELVIEW preview, left unannotated.
- `<LabelName>.controls.png` — preview with decoded object frames outlined by control kind.
- `<LabelName>.variants.md` and `*.variant-*.png` — mock-data renderings of selected formula branches.

These are generated evidence files. Regenerate them from the source `.lbl` files rather than hand-editing a generated table that the parser will overwrite.

## Current validation snapshot

The six committed dossier reports were inspected on 2026-12-17. Four have completed per-file validation; two still say **Not run**. See the [process document's validation table](Label-Reverse-Engineering-Process.md#validation-status-in-the-committed-dossiers) for exact counts and outstanding work.

## Sensitive content

Parser output may include ODBC connection strings, SQL, network paths, design-time values, and other internal details. Treat generated JSON and Markdown as internal engineering material. Redact sensitive values before sharing outside the intended repository audience. The parser does not execute SQL and does not need database credentials to decode the file structure.
