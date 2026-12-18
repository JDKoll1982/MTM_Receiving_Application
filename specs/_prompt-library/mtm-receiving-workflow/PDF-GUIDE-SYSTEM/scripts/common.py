from __future__ import annotations

import json
import re
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[1]
SCHEMA_DIR = ROOT / "schemas"


def load_json(path: Path) -> dict[str, Any]:
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except FileNotFoundError as exc:
        raise ValueError(f"Required JSON file not found: {path}") from exc
    except json.JSONDecodeError as exc:
        raise ValueError(f"Invalid JSON in {path}: {exc}") from exc


def write_json(path: Path, obj: Any) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(obj, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def validate_schema(data: dict[str, Any], schema_path: Path, source_path: Path) -> list[str]:
    try:
        import jsonschema
    except ImportError as exc:
        raise RuntimeError("Missing dependency 'jsonschema'. Run: python -m pip install -r requirements.txt") from exc
    schema = load_json(schema_path)
    validator = jsonschema.Draft202012Validator(schema)
    errors = sorted(validator.iter_errors(data), key=lambda e: list(e.absolute_path))
    return [f"{source_path}: {'/'.join(str(x) for x in e.absolute_path) or '<root>'}: {e.message}" for e in errors]


def slug(text: str) -> str:
    return re.sub(r"[^A-Za-z0-9_-]+", "-", text).strip("-")


def safe_relative_file(base: Path, value: str | None) -> Path | None:
    if not value:
        return None
    candidate = (base / value).resolve()
    try:
        candidate.relative_to(base.resolve())
    except ValueError:
        raise ValueError(f"Asset path must remain inside the guide folder: {value}")
    return candidate
