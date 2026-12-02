#!/usr/bin/env python3
"""Changed files of a review range, grouped by owner, with a bounded summary per file.

Used by .github/workflows/claude-review.yml so reviewers get every changed file (C# and not),
but never a whole binary or a scene/prefab YAML diff in their prompt:
  code/text   -> path and +/- line counts (the reviewer reads `git diff` itself)
  binary      -> path and size only (fbx, png, wav, ... and Git LFS files)
  Unity YAML  -> path, +/- line counts, changed object kinds and names (no raw diff)

Usage:
  python3 tools/review_scope.py --base <sha> --head <sha> --out <scope.md> [--repo owner/name]

Prints "owned=<n>" (files whose owner is not "-") and "total=<n>" for the workflow.
--repo: binary sizes from the GitHub API (no blob download in a blob:none clone); if the API
fails the size shows "알 수 없음". Without --repo sizes come from git.
If the summary fails, scope.md still lists the files by owner (from --files, else git) with a
"요약 실패: <reason>" line, and the exit code stays 0.
"""

import argparse
import collections
import json
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tools"))
import owners  # noqa: E402

BINARY_EXT = {
    "png", "jpg", "jpeg", "tga", "psd", "tif", "tiff", "exr", "hdr", "bmp", "gif",
    "fbx", "obj", "blend", "blend1", "dae", "3ds", "max",
    "wav", "mp3", "ogg", "aif", "aiff", "flac",
    "mp4", "mov", "webm", "zip", "7z", "unitypackage",
    "dll", "so", "a", "dylib", "exe", "pyc", "bytes", "ttf", "otf", "pdf",
}
UNITY_YAML_EXT = {
    "unity", "prefab", "asset", "mat", "controller", "overridecontroller", "anim", "mask",
    "physicmaterial", "physicsmaterial2d", "lighting", "playable", "signal", "spriteatlas",
    "terrainlayer", "mixer", "guiskin", "fontsettings", "rendertexture", "cubemap",
}
BIG_TEXT_LINES = 1500   # above this the reviewer reads only the parts it needs
MAX_NAMES = 20
MAX_LISTED = 150        # files described per owner; the rest only as counts per folder
MAX_LISTED_UNOWNED = 30


def git(*args, check=True):
    return subprocess.run(["git", "-c", "core.quotepath=off", *args], cwd=ROOT, capture_output=True,
                          text=True, encoding="utf-8", errors="replace", check=check).stdout


def changed_files(base, head):
    """[(status letter, path)] without rename detection (a rename = delete + add)."""
    out = []
    for line in git("diff", "--name-status", "--no-renames", base, head).splitlines():
        status, _, path = line.partition("\t")
        if path:
            out.append((status[:1], path))
    return out


def ext_of(path):
    name = path.rsplit("/", 1)[-1]
    return name.rsplit(".", 1)[-1].lower() if "." in name else ""


def is_lfs(path):
    return git("check-attr", "filter", "--", path, check=False).strip().endswith(": lfs")


def kind_of(path):
    ext = ext_of(path)
    if ext in BINARY_EXT or is_lfs(path):
        return "binary"
    if ext in UNITY_YAML_EXT:
        return "yaml"
    return "text"


def human(n):
    if n is None:
        return "알 수 없음"
    for unit in ("B", "KB", "MB", "GB"):
        if n < 1024 or unit == "GB":
            return f"{n:.0f} {unit}" if unit == "B" else f"{n:.1f} {unit}"
        n /= 1024


_tree_cache = {}


def api_size(repo, rev, path):
    """Blob size from the GitHub trees API (one call per folder, no blob download); None on failure."""
    folder, _, name = path.rpartition("/")
    key = (rev, folder)
    if key not in _tree_cache:
        _tree_cache[key] = {}
        try:
            tree = git("rev-parse", f"{rev}:{folder}" if folder else f"{rev}^{{tree}}").strip()
            out = subprocess.run(["gh", "api", f"repos/{repo}/git/trees/{tree}"], capture_output=True,
                                 text=True, encoding="utf-8", check=True, timeout=60).stdout
            _tree_cache[key] = {e["path"]: e.get("size") for e in json.loads(out).get("tree", [])}
        except (subprocess.SubprocessError, OSError, ValueError, KeyError, TypeError, AttributeError):
            pass
    return _tree_cache[key].get(name)


def binary_size(path, status, base, head, repo):
    rev = base if status == "D" else head
    if is_lfs(path):   # the checkout holds the small LFS pointer, which carries the real size
        m = re.search(r"^size (\d+)$", git("cat-file", "-p", f"{rev}:{path}", check=False), re.M)
        if m:
            return int(m.group(1))
    if repo:
        # With the API available, never fall back to git: in a blob:none clone that downloads the blob.
        return api_size(repo, rev, path)
    out = git("cat-file", "-s", f"{rev}:{path}", check=False).strip()
    return int(out) if out.isdigit() else None


def numstat(base, head, path):
    line = git("diff", "--numstat", "--no-renames", base, head, "--", path, check=False).strip()
    parts = line.split("\t")
    if len(parts) < 2 or not parts[0].isdigit():
        return None   # git sees binary content
    return int(parts[0]), int(parts[1])


def yaml_summary(base, head, path):
    """Changed object kinds (hunk headers: GameObject, Transform, MonoBehaviour, ...) and names."""
    kinds, names = collections.Counter(), []
    diff = git("diff", "--no-renames", "--function-context", base, head, "--", path, check=False)
    for line in diff.splitlines():
        m = re.match(r"^@@ .*? @@ ?([A-Za-z][A-Za-z0-9_]*):", line)
        if m:
            kinds[m.group(1)] += 1
            continue
        m = re.match(r"^[+-]([A-Za-z][A-Za-z0-9_]*):\s*$", line)   # a whole object added or removed
        if m:
            kinds[m.group(1)] += 1
            continue
        m = re.match(r"^[ +-]\s*m_Name: (.+)$", line)
        if m and m.group(1).strip() and m.group(1).strip() not in names:
            names.append(m.group(1).strip())
    return kinds, names


def describe(status, path, base, head, repo):
    tag = {"A": "추가", "D": "삭제", "M": "수정"}.get(status, status)
    kind = kind_of(path)
    if kind == "binary":
        return f"- `{path}` [{tag}] 바이너리 {human(binary_size(path, status, base, head, repo))} — 내용 diff 없음(이름·크기만)"
    counts = numstat(base, head, path)
    if counts is None:
        return f"- `{path}` [{tag}] 바이너리(내용으로 판단) — 내용 diff 없음(이름만)"
    plus, minus = counts
    if kind == "yaml":
        kinds, names = yaml_summary(base, head, path)
        k = ", ".join(f"{n}×{c}" for n, c in kinds.most_common(10)) or "-"
        nm = ", ".join(names[:MAX_NAMES]) + (f" 외 {len(names) - MAX_NAMES}개" if len(names) > MAX_NAMES else "") or "-"
        return (f"- `{path}` [{tag}] Unity YAML +{plus} -{minus} · 바뀐 오브젝트 종류: {k} · 이름: {nm}"
                f" — 원문 diff를 통째로 읽지 않는다")
    big = " · 큰 변경: 필요한 부분만 읽는다" if plus + minus > BIG_TEXT_LINES else ""
    return f"- `{path}` [{tag}] 코드·텍스트 +{plus} -{minus}{big}"


def build(base, head, repo=None):
    rules = owners.load_rules()
    groups = collections.defaultdict(list)
    for status, path in changed_files(base, head):
        groups[owners.owner_of(path, rules)].append((status, path))
    owned = sum(len(v) for o, v in groups.items() if o != "-")
    total = sum(len(v) for v in groups.values())
    lines = [f"# 리뷰 범위 `{base[:12]}..{head[:12]}`", "",
             f"바뀐 파일 {total}개 — 담당이 있는 파일 {owned}개, 주인 없음(`-`) {total - owned}개.",
             f"코드·텍스트는 `git diff {base} {head} -- <파일>`로 직접 본다. 바이너리·Unity YAML은 아래 요약만 쓴다.", ""]
    order = sorted(groups, key=lambda o: (o == "-", o == "UNOWNED", o == "tests", o))
    for o in order:
        files = groups[o]
        if o == "-":
            head_line = f"## 주인 없음 `-` — {len(files)}개(지시 문서·기획 메모 등, 담당 리뷰 없음)"
        elif o == "UNOWNED":
            head_line = f"## `UNOWNED` — {len(files)}개(규칙 없는 C#: 가장 가까운 영역 담당에게 넘긴다)"
        elif o == "tests":
            head_line = f"## `tests` — {len(files)}개(시험이 다루는 코드의 담당에게 넘긴다)"
        else:
            defn = f".claude/agents/{o}.md"
            note = "" if os.path.exists(os.path.join(ROOT, defn)) else " · 정의 파일 없음!"
            head_line = f"## `{o}` — {len(files)}개(리뷰어 정의 `{defn}`{note})"
        lines.append(head_line)
        limit = MAX_LISTED_UNOWNED if o == "-" else MAX_LISTED
        for status, path in files[:limit]:
            lines.append(f"- `{path}` [{status}]" if o == "-" else describe(status, path, base, head, repo))
        if len(files) > limit:
            rest = collections.Counter(path.rsplit("/", 1)[0] if "/" in path else "(root)" for _, path in files[limit:])
            lines.append(f"- 나머지 {len(files) - limit}개(폴더별 수, 필요하면 `git diff --stat`으로 본다):")
            lines += [f"  - `{d}` {n}개" for d, n in rest.most_common(20)]
            if len(rest) > 20:
                lines.append(f"  - 그 밖의 폴더 {len(rest) - 20}곳")
        lines.append("")
    return "\n".join(lines), owned, total


def fallback(base, head, files_path, reason):
    """Owners and paths only (no line counts or sizes) when the full summary failed."""
    lines = [f"# 리뷰 범위 `{base[:12]}..{head[:12]}`", "", f"요약 실패: {reason}",
             "아래는 담당별 파일 목록뿐이다(줄 수·크기 없음). 코드·텍스트는 `git diff`로 직접 보고, "
             "바이너리·씬·프리팹·에셋 YAML의 원문 diff는 통째로 읽지 않는다.", ""]
    try:
        if files_path:
            with open(files_path, encoding="utf-8") as f:
                paths = [l.strip() for l in f if l.strip()]
        else:
            paths = [p for _, p in changed_files(base, head)]
    except Exception as e:   # noqa: BLE001 - keep the review going
        lines.append(f"파일 목록도 못 읽음: {type(e).__name__}: {e}")
        return "\n".join(lines), "?", "?"   # not 0: 0 owned files would skip the review
    try:
        rules = owners.load_rules()
        groups = collections.defaultdict(list)
        for path in paths:
            groups[owners.owner_of(path, rules)].append(path)
    except Exception as e:   # noqa: BLE001 - no owners: treat everything as needing review
        lines.append(f"담당 나누기도 실패: {type(e).__name__}: {e} — 메인 세션이 파일을 직접 나눈다")
        groups = {"UNOWNED": paths}
    for o in sorted(groups, key=lambda o: (o == "-", o)):
        lines.append(f"## `{o}` — {len(groups[o])}개")
        lines += [f"- `{p}`" for p in groups[o][:MAX_LISTED]]
        if len(groups[o]) > MAX_LISTED:
            lines.append(f"- 나머지 {len(groups[o]) - MAX_LISTED}개는 `changed.txt`에서 본다")
        lines.append("")
    owned = sum(len(v) for o, v in groups.items() if o != "-")
    return "\n".join(lines), owned, len(paths)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--base", required=True)
    p.add_argument("--head", required=True)
    p.add_argument("--out", required=True)
    p.add_argument("--repo", help="owner/name for binary sizes through the GitHub API")
    p.add_argument("--files", help="changed file list for the fallback when the summary fails")
    args = p.parse_args()
    try:
        text, owned, total = build(args.base, args.head, args.repo)
    except Exception as e:   # noqa: BLE001 - a broken summary must not stop the review
        reason = f"{type(e).__name__}: {e}".strip().replace("\n", " ")[:300]
        print(f"::warning::review_scope summary failed: {reason}", file=sys.stderr)
        text, owned, total = fallback(args.base, args.head, args.files, reason)
    with open(args.out, "w", encoding="utf-8") as f:
        f.write(text)
    print(f"owned={owned}")
    print(f"total={total}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
