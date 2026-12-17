---
name: labelview-lbl-parsing
description: 'Parse and inspect supported structures in TEKLYNX LABELVIEW 2022 .lbl OLE2 files with the repository parser. Use when asked to extract dimensions, printer metadata, data-source text, variables, formulas, form fields, object frames, preview evidence, or branch variants. This skill does not decrypt password-protected labels, recover passwords, execute ODBC queries, or bypass protection.'
license: MIT
---

# LabelView `.lbl` Parsing

Use the repository's `tools/labelview-parser` to structurally decode the supported subset of a
TEKLYNX LABELVIEW 2022 `.lbl` file. The source file is an OLE2 Compound File Binary document.

**Do not call this process decryption.** The parser does not implement password decryption, password
recovery, cryptographic key handling, or a LABELVIEW protection bypass. If the file is protected or
its records cannot be interpreted, stop and request an authorized readable file/export. Never guess
at obfuscated values.

## Read first

1. [Current reverse-engineering process](../../../docs/labelview/Label-Reverse-Engineering-Process.md)
2. [Project-specific serialization reference](references/lbl-format.md)
3. [Parser README and supported limits](../../../tools/labelview-parser/README.md)

## Workflow

Run from the repository root:

```powershell
# Parse the committed label set and validate frames/preview ink
 dotnet run --project tools/labelview-parser -- "docs/labelview/label_files" --validate

# Parse one supplied or committed label and print JSON
 dotnet run --project tools/labelview-parser -- "path\to\label.lbl" --print

# Run the parser regression suite over the committed six-label sample set
 dotnet run --project tools/labelview-parser -- --self-test
```

1. Confirm the input is a CFB/OLE2 document; let the parser report a signature or structural failure.
2. Read its JSON and Markdown outputs. Distinguish directly decoded fields from heuristic associations.
3. Inspect `.preview.png` as the source artwork, `.controls.png` as the frame overlay, and each
   `.variant-*.png` as a mock render. Red boxes on variant images are parser annotations.
4. Inspect all `--validate` warnings/errors. Keep a dossier marked `Not run` until this command has
   actually been run for that label.
5. Record assumptions and unresolved fields. Do not turn samples into unsupported formula rules.
6. Treat generated connection strings, SQL, network paths, and design-time values as sensitive.

## Guardrails

- Treat source `.lbl` files as read-only. Never write back to them.
- The parser extracts ODBC/SQL text but does not execute SQL or connect to databases.
- Do not describe the output as a decrypted LABELVIEW document.
- Do not use an unverified `General` stream flag as a protection detector; the current parser has no
  implemented or validated password-protection flag check.
- Do not invent variables, SQL, formula ownership, fonts, barcode symbology, or check-digit settings.
  Mark inference and uncertainty explicitly.
- The `docs/labelview/decryption_notes` folder name is retained for compatibility; call its contents
  parser notes or decode evidence in prose.
