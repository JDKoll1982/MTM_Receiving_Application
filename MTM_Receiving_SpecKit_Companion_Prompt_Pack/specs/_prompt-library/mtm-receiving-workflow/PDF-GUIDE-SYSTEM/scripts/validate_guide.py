from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

from common import SCHEMA_DIR, load_json, safe_relative_file, validate_schema

SECTION_SCHEMAS = {
    "overview": "overview.schema.json",
    "procedure": "procedure.schema.json",
    "completion": "completion.schema.json",
}
SECTION_FILES = {
    "overview": "01-overview.json",
    "procedure": "02-procedure.json",
    "completion": "03-completion.json",
}


def validate_guide(source: Path) -> tuple[list[str], dict, dict]:
    errors: list[str] = []
    guide = load_json(source / "guide.json")
    errors.extend(validate_schema(guide, SCHEMA_DIR / "guide.schema.json", source / "guide.json"))

    if "example values" in json_text(guide).lower():
        errors.append("guide.json: do not add a standalone Example Values section")

    section_data = {}
    for section_id in guide.get("sections", []):
        filename = SECTION_FILES.get(section_id)
        schema_name = SECTION_SCHEMAS.get(section_id)
        if not filename or not schema_name:
            errors.append(f"Unsupported section id: {section_id}")
            continue
        section_path = source / "sections" / filename
        try:
            section = load_json(section_path)
        except ValueError as exc:
            errors.append(str(exc))
            continue
        errors.extend(validate_schema(section, SCHEMA_DIR / schema_name, section_path))
        section_data[section_id] = section
        if "example values" in json_text(section).lower():
            errors.append(f"{section_path}: the approved design excludes a standalone Example Values section")

        if section_id == "procedure":
            for number, step in enumerate(section.get("steps", []), start=1):
                image_path = safe_relative_file(source, step.get("screenshot_path"))
                required = bool(step.get("screenshot_required", True))
                if image_path and not image_path.is_file():
                    errors.append(f"Procedure step {number}: screenshot does not exist: {step.get('screenshot_path')}")
                if guide.get("require_screenshots") and required and (not image_path or not image_path.is_file()):
                    errors.append(f"Procedure step {number}: final guide requires a real screenshot")
                if guide.get("status") == "final" and required and (not image_path or not image_path.is_file()):
                    errors.append(f"Procedure step {number}: final guide cannot contain a missing screenshot")

    required_sections = {"overview", "procedure", "completion"}
    missing = required_sections - set(guide.get("sections", []))
    if missing:
        errors.append(f"guide.json: missing required sections: {', '.join(sorted(missing))}")

    if guide.get("status") == "final":
        logo = safe_relative_file(source, guide.get("brand", {}).get("logo_path"))
        if not logo or not logo.is_file():
            errors.append("Final guide requires the official MTM logo asset in brand.logo_path")
        if "review" in str(guide.get("footer_notice", "")).lower() or "draft" in str(guide.get("footer_notice", "")).lower():
            errors.append("Final guide footer_notice must not contain Draft or Review wording")
        if "temporary" in str(guide.get("brand", {}).get("fallback_wordmark", "")).lower():
            errors.append("Final guide must use the official MTM logo, not a temporary wordmark")

    return errors, guide, section_data


def json_text(obj) -> str:
    import json
    return json.dumps(obj, ensure_ascii=False)


def main() -> int:
    parser = argparse.ArgumentParser(description="Validate MTM How-To guide JSON and asset references")
    parser.add_argument("--source", required=True, type=Path, help="Folder containing guide.json and sections/")
    args = parser.parse_args()
    source = args.source.resolve()
    try:
        errors, guide, _ = validate_guide(source)
    except Exception as exc:
        print(f"ERROR: {exc}")
        return 2
    if errors:
        print("Guide validation FAILED:")
        for error in errors:
            print(f" - {error}")
        return 1
    print(f"Guide validation PASSED: {guide['workflow_id']} | {guide['title']}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
