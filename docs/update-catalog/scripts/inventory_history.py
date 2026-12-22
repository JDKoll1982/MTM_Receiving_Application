#!/usr/bin/env python3
"""Read-only Git history inventory; never fetches, checks out, or edits source."""
import argparse, json, pathlib, subprocess, sys

def inventory(repo, ref, version="6.0.0", baseline=None):
    def git(*args):
        return subprocess.check_output(["git", "-C", str(repo), *args], stderr=subprocess.PIPE).decode("utf-8", "replace").strip()
    if git("rev-parse", "--is-shallow-repository") != "false":
        raise ValueError("Shallow history; obtain full history before auditing.")
    head = git("rev-parse", "--verify", ref+"^{commit}")
    def metadata(sha):
        raw = git("show", "-s", "--format=%H%x00%P%x00%ct%x00%cI%x00%aI%x00%s%x00%B", sha)
        h, parents, epoch, date, author_date, subject, message = raw.split("\0", 6)
        return dict(sha=h, parents=parents.split(), committer_epoch=int(epoch), committer_date=date, author_date=author_date, subject=subject, message=message)
    def matches(scope):
        ids = git("log", scope, "--fixed-strings", "--grep="+version, "--format=%H").splitlines()
        rows = [metadata(sha) for sha in ids]
        return sorted([row for row in rows if version in row["message"]], key=lambda row: (row["committer_epoch"], row["sha"]))
    global_matches, reachable = matches("--all"), matches(head)
    if not reachable:
        raise ValueError("No reachable literal version match; do not guess the baseline.")
    if baseline:
        base = git("rev-parse", "--verify", baseline+"^{commit}")
        if base not in {x["sha"] for x in reachable}:
            raise ValueError("Approved baseline must be a reachable literal match.")
    else:
        if len(reachable)>1 and reachable[0]["committer_epoch"]==reachable[1]["committer_epoch"]:
            raise ValueError("Oldest candidates tie; request user approval and pass --baseline.")
        base = reachable[0]["sha"]
        older_off_branch = [x for x in global_matches if x["committer_epoch"] < reachable[0]["committer_epoch"] and x["sha"] not in {y["sha"] for y in reachable}]
        if older_off_branch:
            raise ValueError("Earlier literal match off target branch; get user approval before --baseline.")
    git("merge-base", "--is-ancestor", base, head)
    range_ = base+".."+head
    ordered = git("rev-list", "--reverse", "--topo-order", range_).splitlines()
    count = int(git("rev-list", "--count", range_))
    if count != len(set(ordered)):
        raise ValueError("Git range count mismatch")
    commits=[]
    for sha in ordered:
        row=metadata(sha)
        row["changed_paths_by_parent"] = {}
        for parent in row["parents"]:
            # -z preserves names; status and old/new rename paths are separate tokens.
            raw=subprocess.check_output(["git","-C",str(repo),"diff","--name-status","-M","-z",parent,sha])
            row["changed_paths_by_parent"][parent]=raw.decode("utf-8","replace").rstrip("\0").split("\0") if raw else []
        row["disposition"]="needs-review"
        commits.append(row)
    return dict(ref=ref, baseline=base, head=head, version_search=version,
                count=count, first=ordered[0] if ordered else None, last=ordered[-1] if ordered else None,
                global_matches=global_matches, reachable_matches=reachable,
                first_parent=git("rev-list","--reverse","--first-parent",range_).splitlines(),
                commits=commits, warning="Candidate boundary only: verify release intent, off-branch alternatives, and each diff. Never publish raw commit metadata.")

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--repo", default=".")
    p.add_argument("--ref", required=True)
    p.add_argument("--version", default="6.0.0")
    p.add_argument("--baseline", help="Explicit user-approved reachable release match")
    p.add_argument("--out", required=True)
    a=p.parse_args()
    try:
        r=inventory(a.repo,a.ref,a.version,a.baseline)
        path=pathlib.Path(a.out)
        path.parent.mkdir(parents=True,exist_ok=True)
        with path.open("x",encoding="utf-8") as f:
            json.dump(r,f,indent=2,ensure_ascii=False)
        print(f"{r['count']} commits; candidate base {r['baseline']}; tip {r['head']}; manual gate still required.")
    except (ValueError, subprocess.CalledProcessError, OSError) as e:
        print("Inventory stopped:",e,file=sys.stderr)
        return 1
    return 0
if __name__=="__main__":
    sys.exit(main())
