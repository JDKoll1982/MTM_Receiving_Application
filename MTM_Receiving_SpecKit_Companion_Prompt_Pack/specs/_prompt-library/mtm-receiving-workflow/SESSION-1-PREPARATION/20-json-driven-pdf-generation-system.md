# Feature input: JSON-driven, independently compilable How-To PDF system

Read `../00-SHARED-CONTEXT.md` and the entire `../PDF-GUIDE-SYSTEM/` reference pack, especially `README.md`, `DESIGN-SPEC.md`, and the schemas/scripts. Inspect the approved sample PDF if it exists in the workspace. This is a bounded document-generation infrastructure feature; do not execute business workflows or create final workflow guides in this feature.

## Outcome

Implement the reusable JSON-driven PDF generation system in the repository so every workflow guide section can be authored, validated, compiled independently, and assembled into one consistent PDF.

## Requirements

1. Use `docs/user-guides/pdf-system/` as the canonical location unless the repository already has an established, equivalent PDF authoring system. If one exists, extend it rather than creating a competing implementation. Preserve the prompt library and existing documentation.
2. Use the supplied JSON manifests and section JSON files as the content source of truth. Each section must compile independently to an intermediate PDF. A build-all command must compile all sections in manifest order and assemble the final PDF.
3. Implement portable scripts for schema/content validation, section compilation, final assembly, full-page PDF-to-PNG rendering, contact-sheet creation, and structural quality checks.
4. Keep layout/style in reusable builder code and shared design tokens. Do not hardcode workflow-specific content into the script.
5. Support the approved design: Letter portrait, navy MTM header, logo, white content, restrained blue/orange accents, metadata strip, purpose/prerequisite cards, numbered screenshot-led steps, completion, verification, troubleshooting, and consistent footer.
6. Preserve the approved decision to omit a standalone `02 / EXAMPLE VALUES` section. Put verified values only within the applicable procedure step or prerequisite, and refer to the central value inventory where appropriate.
7. Use the actual repository MTM logo asset. Inspect the source asset, convert it to a transparent PNG if needed without changing the artwork, and reference it from the shared brand configuration. Do not create a substitute logo and call it official. A temporary wordmark is acceptable only for a clearly marked review build; final builds must fail validation without the official asset.
8. Final builds must fail if required screenshot images are missing, are placeholders, or are outside the workflow folder. Draft/review builds may use explicit placeholders.
9. Include metadata, page numbering across the assembled document, image aspect-ratio preservation, captions, safe relative asset paths, and readable page breaks.
10. Add tests for JSON/schema validation, missing screenshots, unsafe paths, independent section builds, combined build, and final-build logo/screenshot requirements. Test the actual scripts.
11. Ensure generated print-output PDFs remain separate from How-To guide PDFs and screenshots.
12. Add usage docs explaining dependencies, PowerShell commands, source folder layout, section compilation, full assembly, rebuild after edits, and where review renders are stored.
13. Keep output artifacts out of Git unless they are approved source-controlled templates or released documentation. Do not check in production database dumps, baseline backups, credentials, or sensitive screenshots.

## Acceptance

- Each section compiles independently from JSON.
- All sections compile and assemble in the configured order.
- A single command validates, builds, and produces the combined guide.
- A rendering command produces a full-size PNG for every page and a contact sheet.
- Final builds reject missing official branding, required screenshots, and unresolved placeholders.
- Tests pass and a sample review guide reproduces the approved visual hierarchy.
- No business workflow has been executed.
