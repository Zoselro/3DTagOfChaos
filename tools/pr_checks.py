#!/usr/bin/env python3
"""Lightweight pull-request checks that need no Unity editor.

Runs in GitHub Actions (.github/workflows/pr-checks.yml) and can be run locally
before opening a pull request.

Checks:
  meta     every added/changed file under TagOfChaos/Assets has its .meta, and
           every deleted asset also lost its .meta
  photon   game scripts use Photon only in the files allowed by
           NetLayerTests.PhotonAllowed, and no more lines than allowed
  size     no changed file is larger than the size limit
  body     the pull-request body has every section of the PR template
  owners   every C# file under 02. Scripts and Editor has an owner in .claude/agents/OWNERS;
           warns when the shared escape files (only escape-core edits them) change

Usage:
  python3 tools/pr_checks.py --base origin/main [--body-file body.md]
  python3 tools/pr_checks.py --base origin/main --only photon,meta

Exit code: 0 = all checks passed, 1 = a check failed, 2 = bad usage.
"""

import argparse
import json
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = "TagOfChaos/Assets/"
SCRIPTS = "TagOfChaos/Assets/02. Scripts/"
ALLOWLIST_SOURCE = "TagOfChaos/Assets/Editor/Tests/NetLayerTests.cs"
SIZE_WARN_MB = 50   # the repository already has many 50~100 MB models — warn only
SIZE_FAIL_MB = 95   # GitHub refuses pushes with files over 100 MB
BODY_SECTIONS = [
    "작업 목적",
    "주요 변경사항",
    "수정된 파일 및 시스템",
    "테스트 수행 결과",
    "테스트하지 못한 항목",
    "추가 확인이 필요한 사항",
]


def git(*args):
    return subprocess.run(
        ["git", "-c", "core.quotepath=off", *args],
        cwd=ROOT, check=True, capture_output=True, text=True, encoding="utf-8",
    ).stdout


def changed_files(base):
    """(status, path) pairs between the merge base and HEAD. Renames count as delete + add."""
    out = git("diff", "--name-status", "--no-renames", "-z", f"{base}...HEAD")
    parts = [p for p in out.split("\0") if p]
    return [(parts[i][0], parts[i + 1]) for i in range(0, len(parts) - 1, 2)]


def tracked_at_head():
    return set(p for p in git("ls-tree", "-r", "--name-only", "-z", "HEAD").split("\0") if p)


def is_folder_meta(path):
    return "folderAsset: yes" in git("cat-file", "-p", f"HEAD:{path}")


def check_meta(changes, tracked, warnings):
    problems = []
    for status, path in changes:
        if not path.startswith(ASSETS) or path.endswith(".meta"):
            continue
        meta = path + ".meta"
        if status in ("A", "M") and meta not in tracked:
            problems.append(f"{path}: missing {os.path.basename(meta)}")
        if status == "D" and meta in tracked:
            problems.append(f"{path}: deleted but its .meta is still there")
    for status, path in changes:
        if status == "A" and path.startswith(ASSETS) and path.endswith(".meta"):
            asset = path[:-5]
            if asset not in tracked and not any(t.startswith(asset + "/") for t in tracked):
                # git does not store empty folders, so an empty Unity folder leaves its .meta alone — warn only
                if is_folder_meta(path):
                    warnings.append(f"{path}: folder .meta without files (empty folder?)")
                else:
                    problems.append(f"{path}: .meta without an asset")
    return problems


def photon_allowlist():
    """Parse NetLayerTests.PhotonAllowed — the Unity test and this check share one list."""
    with open(os.path.join(ROOT, ALLOWLIST_SOURCE), encoding="utf-8-sig") as f:
        src = f.read()
    block = re.search(r"PhotonAllowed\s*=\s*new[^{]*\{(.*?)\n\s*\};", src, re.S)
    if not block:
        raise RuntimeError(f"PhotonAllowed not found in {ALLOWLIST_SOURCE}")
    return {name: int(n) for name, n in re.findall(r'\{\s*"([^"]+)"\s*,\s*(\d+)\s*\}', block.group(1))}


def photon_lines(text):
    """Same counting rule as NetLayerTests.GameScripts_PhotonOnlyInAllowedFiles."""
    count = 0
    for raw in text.splitlines():
        line = raw.strip()
        if line.startswith("//"):
            continue
        c = line.find("//")
        code = line[:c] if c >= 0 else line
        code = re.sub(r"/\*.*?\*/", "", code)
        if "Photon" in code or "ExitGames" in code or "MonoBehaviourPun" in code:
            count += 1
    return count


def check_photon(tracked):
    allowed = photon_allowlist()
    problems = []
    for path in sorted(tracked):
        if not path.startswith(SCRIPTS) or not path.endswith(".cs") or "/Net/" in path or "/PhotonOnly/" in path:
            continue
        with open(os.path.join(ROOT, path), encoding="utf-8-sig", errors="replace") as f:
            count = photon_lines(f.read())
        if count == 0:
            continue
        name = os.path.basename(path)
        if name not in allowed:
            problems.append(f"{name}: {count} Photon line(s) — use Net (NetPlayer, NetBehaviour, Net.Lobby, Net.Scenes)")
        elif count > allowed[name]:
            problems.append(f"{name}: {count} Photon lines (allowed {allowed[name]})")
    return problems


def blob_sizes(repo):
    """Sizes of every file at HEAD. In CI the clone has no file contents (blob:none), and asking git
    for a size would download each blob — so read them from the GitHub tree API instead."""
    if repo:
        sha = git("rev-parse", "HEAD").strip()
        out = subprocess.run(
            ["gh", "api", f"repos/{repo}/git/trees/{sha}?recursive=1"],
            check=True, capture_output=True, text=True, encoding="utf-8",
        ).stdout
        tree = json.loads(out)
        if tree.get("truncated"):
            raise RuntimeError("tree listing truncated — size check incomplete")
        return {e["path"]: e.get("size", 0) for e in tree.get("tree", []) if e.get("type") == "blob"}
    out = git("ls-tree", "-r", "-l", "-z", "HEAD")
    sizes = {}
    for entry in out.split("\0"):
        if not entry:
            continue
        meta, path = entry.split("\t", 1)
        parts = meta.split()
        if parts[1] == "blob" and parts[3].isdigit():
            sizes[path] = int(parts[3])
    return sizes


def check_size(changes, repo, warnings):
    problems = []
    sizes = blob_sizes(repo)
    for status, path in changes:
        if status == "D" or path not in sizes:
            continue
        mb = sizes[path] / 1048576
        if mb > SIZE_FAIL_MB:
            problems.append(f"{path}: {mb:.1f} MB (GitHub rejects files over 100 MB — use Git LFS or shrink it)")
        elif mb > SIZE_WARN_MB:
            warnings.append(f"{path}: {mb:.1f} MB (over {SIZE_WARN_MB} MB)")
    return problems


SHARED_ESCAPE = {
    SCRIPTS + "Escape/EscapeAuthority.cs",
    SCRIPTS + "Escape/EscapeState.cs",
    SCRIPTS + "Escape/EscapeNet.cs",
    SCRIPTS + "Escape/EscapeManager.cs",
}


def check_owners(changes, warnings):
    """Plan.md/AgentPlan.md 4.7: no C# file without an owner; flag edits to escape-core's shared files."""
    out = subprocess.run([sys.executable, "-I", os.path.join(ROOT, "tools", "owners.py"), "--report"],
                         cwd=ROOT, capture_output=True, text=True, encoding="utf-8")
    problems = [m.group(1) + ": no owner — add a rule to .claude/agents/OWNERS"
                for m in (re.match(r"^UNOWNED (TagOfChaos/\S.*)$", line) for line in out.stdout.splitlines()) if m]
    for status, path in changes:
        if path in SHARED_ESCAPE:
            warnings.append(f"{path}: shared escape file changed — only escape-core edits it (.claude/rules/03_Agents.md)")
    return problems


def check_body(body):
    if body is None:
        return ["no pull-request body given (--body-file)"]
    headings = set(re.findall(r"^#{2,3}\s*(.+?)\s*$", body, re.M))
    return [f"missing section: ## {s}" for s in BODY_SECTIONS if s not in headings]


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--base", required=True, help="base ref, e.g. origin/main")
    p.add_argument("--body-file", help="file with the pull-request body (omit to skip the body check)")
    p.add_argument("--only", help="comma-separated subset: meta,photon,size,owners,body")
    p.add_argument("--repo", default=os.environ.get("GITHUB_REPOSITORY"),
                   help="owner/name — read file sizes from the GitHub API (default in CI); omit for a full local clone")
    args = p.parse_args()

    selected = set((args.only or "meta,photon,size,owners,body").split(","))
    unknown = selected - {"meta", "photon", "size", "owners", "body"}
    if unknown:
        print(f"unknown check(s): {', '.join(sorted(unknown))}", file=sys.stderr)
        return 2
    if not args.body_file:
        selected.discard("body")

    changes = changed_files(args.base)
    tracked = tracked_at_head()
    results = {}
    warnings = []
    if "meta" in selected:
        results["meta"] = check_meta(changes, tracked, warnings)
    if "photon" in selected:
        results["photon"] = check_photon(tracked)
    if "size" in selected:
        results["size"] = check_size(changes, args.repo, warnings)
    if "owners" in selected:
        results["owners"] = check_owners(changes, warnings)
    if "body" in selected:
        with open(args.body_file, encoding="utf-8") as f:
            results["body"] = check_body(f.read())

    failed = False
    print(f"Changed files: {len(changes)} (base {args.base})")
    for name, problems in results.items():
        if problems:
            failed = True
            print(f"FAIL {name}")
            for prob in problems:
                print(f"  - {prob}")
        else:
            print(f"PASS {name}")
    for w in warnings:
        print(f"WARN {w}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
