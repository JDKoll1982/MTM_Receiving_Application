#!/usr/bin/env python3
"""Validate the released draft and its archived evidence; optionally verify local Git."""
from __future__ import annotations
import argparse
from collections import Counter
import json
from pathlib import Path
import re
import subprocess
import sys

import fitz
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
CATEGORIES = ("New", "Updated", "Removed")
SECTION = {"New": "New features", "Updated": "Updated workflows", "Removed": "Removed features"}


def normalized(text):
    return " ".join(text.split())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, help="Require exact Git range verification in this repository")
    parser.add_argument("--require-git", action="store_true", help="Require Git range verification instead of archive-only checks")
    args = parser.parse_args()
    errors = []

    def check(condition, message):
        if not condition:
            errors.append(message)

    def read_json(path):
        return json.loads((ROOT / path).read_text(encoding="utf-8"))

    data = read_json("data/catalog.json")
    history = read_json("internal/history.json")
    evidence = read_json("internal/feature-evidence.json")
    features = [f for f in data["features"] if f.get("include_in_publication")]
    ids = [f["id"] for f in data["features"]]
    counts = Counter(f["category"] for f in features)
    check(len(ids) == len(set(ids)), "Duplicate feature IDs.")
    check(set(counts) <= set(CATEGORIES), "Invalid feature categories.")
    known = {c["sha"] for c in history["commits"]}
    ledger = [json.loads(line) for line in (ROOT/"internal/commit-ledger.jsonl").read_text(encoding="utf-8").splitlines() if line.strip()]
    check(len(known) == len(history["commits"]) == history["count"], "Invalid or duplicate history entries.")
    check(len(ledger) == len(known) and {r["sha"] for r in ledger} == known, "Ledger must match history exactly, one row per commit.")
    check(all(r["classification"] and r["classification"] != "needs-review" for r in ledger), "Incomplete ledger dispositions.")
    check(all(set(r["feature_ids"]) <= set(ids) for r in ledger), "Ledger refers to unknown feature IDs.")
    for key, value in (("baseline_sha",history["baseline"]),("head_sha",history["head"]),("audited_commit_count",history["count"])):
        check(data[key] == evidence[key] == value, f"Inconsistent pinned audit field: {key}")
    check(data["publication_status"] == evidence["publication_status"] == "draft", "Publication status changed unexpectedly.")
    indexed = {f["id"]:f for f in evidence["features"]}
    check(len(indexed) == len(evidence["features"]) and set(indexed) == set(ids), "Evidence index does not match feature IDs.")
    check((ROOT/"internal/exclusions.md").is_file(), "Missing exclusions document.")
    for f in data["features"]:
        fid = f["id"]
        for key in ("title","module","category","audience","priority","before","after","benefit","where","evidence"):
            check(bool(f.get(key)), f"{fid}: missing {key}")
        check(f["category"] in CATEGORIES, f"{fid}: invalid category")
        if f.get("action_required"):
            check(bool(f.get("action")), f"{fid}: missing required action")
        row = indexed.get(fid,{})
        for key in ("title","module","category"):
            check(row.get(key) == f[key], f"{fid}: evidence index {key} mismatch")
        for key in ("commits","target_paths","baseline_paths","tests","verification","runtime_status"):
            check(row.get(key) == f["evidence"].get(key), f"{fid}: evidence {key} mismatch")
        if not f["evidence"]["commits"]:
            check(f.get("evidence_scope") == row.get("evidence_scope") == "working-tree-only"
                  and data["publication_status"] == "draft" and bool(f.get("limitations"))
                  and bool(f["evidence"]["target_paths"]) and bool(f["evidence"]["verification"]),
                  f"{fid}: missing commit evidence or explicit working-tree draft status")
        else:
            check(f.get("evidence_scope") != "working-tree-only", f"{fid}: inconsistent evidence scope")
        for sha in f["evidence"]["commits"]:
            check(bool(re.fullmatch(r"[0-9a-f]{7,40}",sha)) and sum(c.startswith(sha) for c in known)==1, f"{fid}: ambiguous/missing commit {sha}")

    # Git is optional for a standalone export. Explicit Git verification must
    # succeed; a repo with missing pinned commits is not silently accepted.
    def git(*argv):
        try:
            return subprocess.run(["git","-C",str(args.repo or ROOT),*argv],capture_output=True,text=True)
        except FileNotFoundError:
            return None

    inside = git("rev-parse","--show-toplevel")
    git_mode = "archived history and ledger only (no local Git checkout)"
    if (inside and inside.returncode == 0) or args.repo or args.require_git:
        actual = git("rev-list",f"{history['baseline']}..{history['head']}")
        check(actual is not None and actual.returncode == 0, "Unable to verify pinned Git range; use a full repository checkout.")
        if actual and actual.returncode == 0:
            check(set(actual.stdout.split()) == known, "Local Git range differs from archived inventory.")
            git_mode = "exact pinned Git range plus archived ledger"

    pdf = ROOT/"MTM_Receiving_Update_Catalog.pdf"
    md = (ROOT/"MTM_Receiving_Update_Catalog.md").read_text(encoding="utf-8")
    with fitz.open(pdf) as doc:
        texts = [normalized(p.get_text()) for p in doc]
        all_text = " ".join(texts)
        for needle in (f"version {data['target_version']}", data["version_span"], "DRAFT"):
            check(needle.lower() in all_text.lower(), f"PDF missing {needle}")
        page_map = {}
        visual_count = 0
        for f in features:
            fid = f["id"]
            hits = [i for i,t in enumerate(texts) if fid in t]
            check(len(hits)==1, f"{fid}: expected on exactly one PDF page; found {hits}")
            check(md.count(fid)==1, f"{fid}: Markdown ID missing or duplicated")
            if len(hits)!=1:
                continue
            idx = hits[0]
            page_map[fid]=idx+1
            page_text = texts[idx]
            for key in ("title","before","after","benefit","where"):
                check(normalized(f[key]) in page_text, f"{fid}: PDF missing same-page {key}")
                check(f[key] in md, f"{fid}: Markdown missing {key}")
            if f.get("action") and f["action"] not in ("No action required.","No action required"):
                check(normalized(f["action"]) in page_text, f"{fid}: PDF missing action")
                check(f["action"] in md, f"{fid}: Markdown missing action")
            for v in f.get("visuals",[]):
                visual_count += 1
                vis = (ROOT/v["file"]).resolve()
                check(vis.is_relative_to(ROOT) and vis.is_file(), f"{fid}: missing or invalid image path")
                with Image.open(vis) as im:
                    im.verify()
                check(bool(v.get("alt_text")) and isinstance(v.get("redacted"), bool), f"{fid}: missing visual accessibility/sanitization metadata")
                suffix = ". Illustration, not a screenshot." if v.get("kind")=="diagram" else ". Actual application capture, cropped and annotated."
                caption = v["caption"].rstrip(".")+suffix
                check(normalized(caption) in page_text, f"{fid}: PDF visual caption not on feature page")
                check(f"![{v['alt_text']}]({v['file']})" in md and caption in md, f"{fid}: Markdown visual missing")
                check(bool(doc[idx].get_images()), f"{fid}: no embedded image on feature page")
        check(sum(len(p.get_images()) for p in doc)==visual_count, "Embedded visual count differs from data.")
        toc=doc.get_toc()
        check(len(toc)==len(features)+len(counts)+1, "Unexpected bookmark count.")
        for f in features:
            check([2,f["title"],page_map.get(f["id"])] in toc, f"{f['id']}: invalid feature bookmark")
        section_start = {c:min(page_map[f["id"]] for f in features if f["category"]==c and f["id"] in page_map) for c in counts}
        for c,p in section_start.items():
            check([1,SECTION[c],p] in toc, f"Invalid section bookmark: {c}")
            check(f"{counts[c]} features in this section" in texts[p-1] or f"{counts[c]} feature in this section" in texts[p-1], f"Wrong count: {c}")
        link_pages = [int(l["page"]) if isinstance(l.get("page"),str) else l.get("page",-2)+1 for l in doc[0].get_links()]
        required_links = list(section_start.values())+[page_map.get(f["id"]) for f in features if f.get("action_required")]
        check(Counter(link_pages)==Counter(required_links), "Cover links do not match section and required-action destinations.")
        for i,page in enumerate(doc,1):
            check(abs(page.rect.width-612)<.1 and abs(page.rect.height-792)<.1, f"Page {i}: not Letter portrait")
            check(f"Page {i} of {len(doc)}" in texts[i-1], f"Page {i}: page numbering mismatch")
            for b in page.get_text("blocks"):
                check(b[0]>=41 and b[2]<=571 and 0<=b[1]<b[3]<=780, f"Page {i}: text outside margins")
            for im in page.get_image_info():
                x0,y0,x1,y1=im["bbox"]
                check(x0>=41 and x1<=571 and y0>=119 and y1<=734, f"Page {i}: image outside content area")
        renders=sorted((ROOT/"renders").glob("page-*.png"))
        check([r.name for r in renders]==[f"page-{i:03d}.png" for i in range(1,len(doc)+1)],"Render sequence differs from PDF.")
        for render in renders:
            with Image.open(render) as im:
                check(im.size==(1224,1584),f"{render.name}: not 144 dpi Letter")
                im.verify()
        with Image.open(ROOT/"renders/contact-sheet.png") as im:
            im.verify()
        for forbidden in ("PLACEHOLDER","[VERSION]","MTM_Receiving_Update_Catalog_Kit"):
            check(forbidden not in all_text and forbidden not in md, f"Unresolved marker in reader-facing files: {forbidden}")
        pages = len(doc)
    if errors:
        print("CATALOG VALIDATION FAILED")
        print("\n".join(" - "+e for e in errors))
        return 1
    print(f"Catalog validation passed: {len(features)} features ({dict(counts)}), {len(known)} ledger entries, {pages} pages/renders, {visual_count} visuals, {len(toc)} bookmarks.")
    print(f"Evidence mode: {git_mode}. Working-tree-only draft features: {sum(f.get('evidence_scope')=='working-tree-only' for f in features)}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
