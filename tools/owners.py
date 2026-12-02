#!/usr/bin/env python3
"""Which agent owns a file (rules in .claude/agents/OWNERS, first match wins).

Usage:
  python3 tools/owners.py <file> [<file> ...]    # owner of each file
  git diff --name-only A..B | python3 tools/owners.py -   # group changed files by owner
  python3 tools/owners.py --report               # coverage and load of every C# file

Paths may be repository-relative (TagOfChaos/Assets/...) or Assets-relative.
Only C# files under TagOfChaos/Assets are owned; anything else is "-" (docs, settings, assets).
"""

import collections
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = "TagOfChaos/Assets/"
OWNERS = os.path.join(ROOT, ".claude", "agents", "OWNERS")


def load_rules():
    rules = []
    with open(OWNERS, encoding="utf-8") as f:
        for raw in f:
            line = raw.split("#", 1)[0].rstrip()
            if not line.strip():
                continue
            pattern, owner = line.rsplit(None, 1)
            rules.append((compile_pattern(pattern.strip()), owner, pattern.strip()))
    return rules


def compile_pattern(p):
    out, i = "", 0
    while i < len(p):
        if p.startswith("**/", i):
            out += "(?:.*/)?"; i += 3
        elif p.startswith("**", i):
            out += ".*"; i += 2
        elif p[i] == "*":
            out += "[^/]*"; i += 1
        else:
            out += re.escape(p[i]); i += 1
    return re.compile("^" + out + "$")


def assets_relative(path):
    path = path.replace("\\", "/").lstrip("./")
    if path.startswith(ASSETS):
        return path[len(ASSETS):]
    return None if path.startswith("TagOfChaos/") or "/" not in path and not path.endswith(".cs") else path


def owner_of(path, rules):
    rel = assets_relative(path)
    if rel is None or not rel.endswith(".cs"):
        return "-"
    for regex, owner, _ in rules:
        if regex.match(rel):
            return owner
    return "UNOWNED"


def report(rules):
    files = subprocess.run(["git", "-c", "core.quotepath=off", "ls-files", "-z", ASSETS + "*.cs"],
                           cwd=ROOT, capture_output=True, text=True, check=True).stdout.split("\0")
    load = collections.defaultdict(lambda: [0, 0])
    unowned = []
    for f in filter(None, files):
        if "/Photon/" in f or "/TextMesh Pro/" in f or not (f.startswith(ASSETS + "02. Scripts/") or f.startswith(ASSETS + "Editor/")):
            continue
        o = owner_of(f, rules)
        try:
            with open(os.path.join(ROOT, f), encoding="utf-8-sig", errors="replace") as fh:
                n = sum(1 for _ in fh)
        except OSError:
            n = 0
        load[o][0] += 1
        load[o][1] += n
        if o == "UNOWNED":
            unowned.append(f)
    total = sum(v[1] for v in load.values()) or 1
    print(f"{'owner':22} {'files':>6} {'lines':>7} {'share':>6}")
    for o, (n, lines) in sorted(load.items(), key=lambda kv: -kv[1][1]):
        print(f"{o:22} {n:>6} {lines:>7} {lines * 100 / total:>5.1f}%")
    for f in unowned:
        print("UNOWNED", f)
    return 1 if unowned else 0


def main():
    args = sys.argv[1:]
    rules = load_rules()
    if args == ["--report"]:
        return report(rules)
    paths = [l.strip() for l in sys.stdin] if args == ["-"] else args
    if not paths:
        print(__doc__)
        return 2
    groups = collections.defaultdict(list)
    for p in filter(None, paths):
        groups[owner_of(p, rules)].append(p)
    for o in sorted(groups):
        print(f"[{o}]")
        for p in groups[o]:
            print(f"  {p}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
