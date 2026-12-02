#!/usr/bin/env python3
"""Which agent owns a file (rules in .claude/agents/OWNERS, first match wins).

Usage:
  python3 tools/owners.py <file> [<file> ...]    # owner of each file
  git diff --name-only A..B | python3 tools/owners.py -   # group changed files by owner
  python3 tools/owners.py --report               # C# coverage and load, then non-C# coverage
  python3 tools/owners.py --owners <file> ...    # use another rules file (testing)

Rule patterns:
  /tools/**                 starts with "/": relative to the repository root
  Scenes/Maps/**            otherwise: relative to TagOfChaos/Assets/
  * = one path part, ** = any number of parts. Any file type may match a rule.
  <file>.meta has the owner of <file> (a folder's .meta: the owner of anything inside it).

Input paths may be repository-relative (TagOfChaos/Assets/..., tools/...) or Assets-relative.
Results: an owner name; "UNOWNED" for a C# file under Assets that no rule matches;
"-" for any other file that no rule matches.
"""

import collections
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = "TagOfChaos/Assets/"
OWNERS = os.path.join(ROOT, ".claude", "agents", "OWNERS")


def load_rules(owners_file=None):
    """Return [(regex, owner, pattern, is_root)]; is_root rules match repository paths."""
    rules = []
    with open(owners_file or OWNERS, encoding="utf-8") as f:
        for raw in f:
            line = raw.split("#", 1)[0].rstrip()
            if not line.strip():
                continue
            pattern, owner = line.rsplit(None, 1)
            pattern = pattern.strip()
            is_root = pattern.startswith("/")
            rules.append((compile_pattern(pattern[1:] if is_root else pattern), owner, pattern, is_root))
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


def normalize(path):
    """Forward slashes, no leading "./" or "/" (keeps dot folders such as .github/)."""
    path = path.replace("\\", "/")
    while path.startswith("./") or path.startswith("/"):
        path = path[2:] if path.startswith("./") else path[1:]
    return path


def assets_relative(path):
    path = normalize(path)
    if path.startswith(ASSETS):
        return path[len(ASSETS):]
    return None if path.startswith("TagOfChaos/") or "/" not in path and not path.endswith(".cs") else path


def match_rule(path, rules):
    """Owner of the first rule matching path, or None."""
    repo, rel = normalize(path), assets_relative(path)
    for regex, owner, _, is_root in rules:
        target = repo if is_root else rel
        if target is not None and regex.match(target):
            return owner
    return None


def owner_of(path, rules):
    path = normalize(path)
    if path.endswith(".meta"):
        pair = path[:-len(".meta")]
        owner = owner_of(pair, rules)
        if owner in ("-", "UNOWNED"):
            owner = match_rule(pair + "/", rules) or "-"   # folder .meta
        return owner
    owner = match_rule(path, rules)
    if owner:
        return owner
    return "UNOWNED" if path.endswith(".cs") and assets_relative(path) is not None else "-"


def git_files(*specs):
    return [f for f in subprocess.run(["git", "-c", "core.quotepath=off", "ls-files", "-z", *specs],
                                      cwd=ROOT, capture_output=True, text=True, check=True).stdout.split("\0") if f]


def unowned_folder(f):
    parts = f[len(ASSETS):].split("/") if f.startswith(ASSETS) else f.split("/")
    head = "/".join(parts[:2]) if len(parts) > 2 else "/".join(parts[:-1]) or "(root)"
    return ("Assets/" if f.startswith(ASSETS) else "") + head


def report(rules):
    load = collections.defaultdict(lambda: [0, 0])
    unowned = []
    for f in git_files(ASSETS + "*.cs"):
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

    # Non-C# files: counts only (lines/share would be meaningless for scenes, assets, .meta).
    other = collections.Counter()
    folders = collections.Counter()
    for f in git_files():
        if f.endswith(".cs"):
            continue
        o = owner_of(f, rules)
        other[o] += 1
        if o == "-":
            folders[unowned_folder(f)] += 1
    print()
    print(f"{'non-C# owner':22} {'files':>6}")
    for o, n in sorted(other.items(), key=lambda kv: (kv[0] == "-", -kv[1])):
        print(f"{o:22} {n:>6}")
    if folders:
        print("non-C# without owner, top folders:")
        for d, n in folders.most_common(10):
            print(f"  {n:>6}  {d}")
    return 1 if unowned else 0


def main():
    args = sys.argv[1:]
    owners_file = None
    if args[:1] == ["--owners"] and len(args) >= 2:
        owners_file, args = args[1], args[2:]
    rules = load_rules(owners_file)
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
