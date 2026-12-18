from __future__ import annotations

import argparse
from pathlib import Path
import fitz
from pypdf import PdfReader


def main():
    parser=argparse.ArgumentParser(description="Perform basic structural checks on a compiled How-To PDF")
    parser.add_argument("--pdf",required=True,type=Path)
    parser.add_argument("--allow-review-markers",action="store_true",help="Permit explicit screenshot slots/review notes in draft PDFs only")
    args=parser.parse_args()
    if not args.pdf.is_file():
        print(f"FAIL: PDF not found: {args.pdf}"); return 2
    errors=[]
    try:
        reader=PdfReader(str(args.pdf))
        if reader.is_encrypted: errors.append("PDF is encrypted")
        if len(reader.pages)==0: errors.append("PDF contains no pages")
        for i,page in enumerate(reader.pages,1):
            text=page.extract_text() or ""
            if len(text.strip())<40: errors.append(f"Page {i} has very little extractable text")
            if not args.allow_review_markers:
                if "SCREENSHOT SLOT" in text or "Replace with verified" in text:
                    errors.append(f"Page {i} contains screenshot placeholder text")
                if "REVIEW NOTES - NOT FINAL" in text:
                    errors.append(f"Page {i} contains internal review notes")
        doc=fitz.open(args.pdf)
        if doc.page_count != len(reader.pages): errors.append("Renderer page count differs from pypdf page count")
        for i,page in enumerate(doc,1):
            if page.rect.width < 500 or page.rect.height < 650:
                errors.append(f"Page {i} has unexpected page dimensions: {page.rect}")
    except Exception as exc:
        errors.append(f"PDF could not be read: {exc}")
    if errors:
        print("PDF quality checks FAILED:")
        for e in errors: print(" - "+e)
        return 1
    print(f"PDF structural checks PASSED: {args.pdf}")
    print("Note: structural checks do not replace AI visual inspection of every rendered page.")
    return 0

if __name__=="__main__":
    raise SystemExit(main())
