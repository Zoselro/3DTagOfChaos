#!/usr/bin/env python3
"""Verify the Unity project through Unity MCP before a pull request.

Steps (the Unity editor runs on the developer PC; this script talks to it through
the MCP tunnel in .mcp.json, like tools/mcp.py):
  1. compile   refresh_unity (scripts, compile request, wait until ready)
  2. console   read_console — count errors and warnings
  3. tests     run_tests EditMode (all tests) and poll get_test_job until done
  4. report    a Markdown table for the PR body ("테스트 수행 결과")

Failures are sorted into three groups and none of them is hidden:
  new          not listed in tools/known_failures.txt  -> fails the run
  known        listed in tools/known_failures.txt      -> reported, does not fail
  environment  caused by the editor setup, e.g. network mode 'steam' while
               Steam is not running                    -> reported, does not fail

Usage:
  python3 tools/verify.py [--out report.md] [--skip-compile] [--skip-tests]
  python3 tools/verify.py --tests NetLayerTests,RoomSyncTests          # only these test classes
  python3 tools/verify.py --sync-branch <branch> --expect-sha <PR sha>  # update the PC project first

PC sync (--sync-branch): the PC project is fast-forwarded to origin/<branch> only when it is
already on <branch> and has no uncommitted changes to tracked files. Untracked PC files that the
pull would add are removed first only when byte-identical (e.g. Unity-generated .meta files). It never switches branch,
stashes, resets or forces. Otherwise the tests still run and the report marks them reference-only.

Exit code: 0 = verified, 1 = compile errors or new test failures,
           3 = Unity MCP unreachable, or the tests did not run / did not finish (PR must be a draft):
               the test job ended in a failure state (e.g. 'failed' — MCP for Unity auto-fails a job
               that does not initialize in time) without reporting any test failure, or it ran 0 tests
               (with --tests: no test matched the given names),
           4 = passed, but the PC project was not on the expected commit (reference-only).
"""

import argparse
import http.client
import importlib.util
import json
import os
import re
import sys
import time
import urllib.error

HERE = os.path.dirname(os.path.abspath(__file__))
KNOWN_FILE = os.path.join(HERE, "known_failures.txt")
POLL_SECONDS = 50
RUN_LIMIT_SECONDS = 60 * 60
# Test job states that mean the job itself broke (not "some tests failed")
JOB_FAILED_STATES = ("failed", "error", "errored", "cancelled", "canceled", "aborted", "timeout", "timed_out")
DISCONNECT_RETRIES = 20
# Messages that mean "the editor setup is wrong", not "the code is wrong"
ENVIRONMENT_PATTERNS = [
    re.compile(r"Network mode '\w+' \(editor\) could not start"),
]
# Console lines the Unity test runner itself logs as errors — not project errors
CONSOLE_IGNORE = [
    re.compile(r"^Saving results to: .*TestResults\.xml"),
]

_spec = importlib.util.spec_from_file_location("mcp_cli", os.path.join(HERE, "mcp.py"))
mcp = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(mcp)


class Unreachable(Exception):
    pass


class Unity:
    def __init__(self, server, url):
        args = argparse.Namespace(server=server, url=url)
        self.url = mcp.resolve_url(args)
        self.client = mcp.Client(self.url)

    def state(self):
        """mcpforunity://editor/state data (compiling, test run, ...). None when the editor is reloading."""
        try:
            r = self.client.request("resources/read", {"uri": "mcpforunity://editor/state"})
        except (urllib.error.URLError, mcp.RpcError):
            return None
        for item in r.get("contents", []):
            try:
                return (json.loads(item.get("text", "")) or {}).get("data")
            except ValueError:
                pass
        return None

    def wait_idle(self, log, what, limit=RUN_LIMIT_SECONDS):
        """Wait until the editor is not compiling, reloading or running tests."""
        started = time.time()
        said = False
        while time.time() - started < limit:
            s = self.state()
            if s:
                comp = s.get("compilation") or {}
                busy = (comp.get("is_compiling") or comp.get("is_domain_reload_pending")
                        or (s.get("tests") or {}).get("is_running")
                        or ((s.get("assets") or {}).get("refresh") or {}).get("is_refresh_in_progress"))
                if not busy:
                    return s
                if not said:
                    log(f"{what}: editor busy ({(s.get('activity') or {}).get('phase')}) — waiting")
                    said = True
            time.sleep(5)
        raise Unreachable(f"editor stayed busy for {limit // 60} minutes before {what}")

    def call(self, tool, arguments, retry=True):
        """Call a tool and return its JSON payload. Retries while the editor reloads."""
        last = None
        for attempt in range(DISCONNECT_RETRIES if retry else 1):
            try:
                result = self.client.request("tools/call", {"name": tool, "arguments": arguments})
            except urllib.error.HTTPError as e:
                if e.code in (502, 503, 504, 530):
                    raise Unreachable(f"HTTP {e.code} from {self.url} (tunnel down or URL changed?)")
                raise
            except urllib.error.URLError as e:
                raise Unreachable(f"cannot reach {self.url}: {e.reason}")
            except (ConnectionError, TimeoutError, http.client.HTTPException) as e:
                # The tunnel drops long-lived connections now and then (e.g. during a long test poll) — retry.
                last = {"error": f"{type(e).__name__}: {e}"}
                time.sleep(min(5 + attempt * 2, 20))
                continue
            except mcp.RpcError as e:
                raise Unreachable(f"MCP error from {tool}: {e}")
            payload = parse_payload(result)
            last = payload
            # The editor drops the plugin session during compiles and long test runs — wait and retry.
            if not payload.get("success") and payload.get("hint") == "retry":
                time.sleep(min(5 + attempt * 2, 20))
                continue
            return payload
        raise Unreachable(f"{tool} kept failing: {last.get('error') if last else 'no answer'}")


def parse_payload(result):
    sc = result.get("structuredContent")
    if isinstance(sc, dict):
        # MCP for Unity wraps the tool answer as {"result": {...}}
        if set(sc) == {"result"} and isinstance(sc["result"], dict):
            return sc["result"]
        return sc
    for item in result.get("content", []):
        if item.get("type") == "text":
            try:
                return json.loads(item.get("text", ""))
            except ValueError:
                return {"success": not result.get("isError"), "message": item.get("text", "")}
    return {"success": not result.get("isError")}


def load_known():
    known = {}
    try:
        with open(KNOWN_FILE, encoding="utf-8") as f:
            for raw in f:
                line = raw.split("#", 1)
                name = line[0].strip()
                if name:
                    known[name] = line[1].strip() if len(line) > 1 else ""
    except FileNotFoundError:
        pass
    return known


SYNC_CODE = r'''
string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", ".."));
System.Func<string, string> git = delegate (string args) {
    var psi = new System.Diagnostics.ProcessStartInfo("git", "-c core.quotepath=off " + args);
    psi.WorkingDirectory = root; psi.UseShellExecute = false; psi.CreateNoWindow = true;
    psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
    using (var p = System.Diagnostics.Process.Start(psi)) {
        string o = p.StandardOutput.ReadToEnd(); string e = p.StandardError.ReadToEnd();
        p.WaitForExit();
        return p.ExitCode == 0 ? o.Trim() : "!ERR " + p.ExitCode + " " + (e.Trim().Length > 0 ? e.Trim() : o.Trim());
    }
};
string target = "__BRANCH__";
string branch = git("rev-parse --abbrev-ref HEAD");
string before = git("rev-parse HEAD");
// Refresh stale stat info first (e.g. Unity re-saved a file with only CRLF line endings): otherwise diff can
// report nothing while merge still refuses with "local changes would be overwritten". -q: never fails, only
// updates index stat data; it does not touch working-tree files or blob contents.
git("update-index -q --refresh");
string dirty = git("diff --name-only -z HEAD");
string dirtyModified = git("diff --name-only -z --diff-filter=M HEAD");
string dirtyDeleted = git("diff --name-only -z --diff-filter=D HEAD");
string staged = git("diff --cached --name-only -z HEAD");
string result = "branch=" + branch + "\nbefore=" + before;
if (branch != target) return result + "\nskip=other-branch";
string fetch = git("fetch origin " + target);
if (fetch.StartsWith("!ERR")) return result + "\nskip=fetch-failed\nerror=" + fetch;
// Index entries that differ from HEAD while the working-tree file already equals HEAD (e.g. an older sync staged a
// CRLF version): re-add the working-tree file so the index matches HEAD again. The working tree is not touched.
// Files also changed in the working tree are left to the check below; anything else stops the sync.
if (staged.StartsWith("!ERR")) return result + "\nskip=uncommitted-changes\nerror=" + staged;
int restored = 0;
if (staged.Length > 0) {
    var worktreeChanged = new System.Collections.Generic.HashSet<string>(dirty.Split('\0'));
    foreach (string entry in staged.Split('\0')) {
        string f = entry.Trim();
        if (f.Length == 0 || worktreeChanged.Contains(f)) continue;
        string head = git("rev-parse \"HEAD:" + f + "\"");
        string mine = git("hash-object -- \"" + f + "\"");
        if (head.StartsWith("!ERR") || mine.StartsWith("!ERR") || mine != head) return result + "\nskip=uncommitted-changes\ndirty=" + f;
        string add = git("add -- \"" + f + "\"");
        if (add.StartsWith("!ERR")) return result + "\nskip=uncommitted-changes\nerror=" + add;
        restored++;
    }
}
result += "\nindex-restored=" + restored;
// Tracked files the editor changed on the PC (scenes, prefabs, meshes) whose bytes were already copied into the
// incoming commit: stage them only when every one is byte-identical to the incoming version, so the fast-forward
// keeps them. Any other change stops the sync (nothing is overwritten or lost).
if (dirty.Length > 0) {
    var same = new System.Collections.Generic.List<string>();
    var gone = new System.Collections.Generic.List<string>();
    var deleted = new System.Collections.Generic.HashSet<string>(dirtyDeleted.Split('\0'));
    var modified = new System.Collections.Generic.HashSet<string>(dirtyModified.Split('\0'));
    if (dirty.StartsWith("!ERR")) return result + "\nskip=uncommitted-changes\nerror=" + dirty;
    foreach (string entry in dirty.Split('\0')) {
        string f = entry.Trim();
        if (f.Length == 0) continue;
        if (deleted.Contains(f)) {
            // Deleted on the PC: fine only when the incoming commit deletes it too.
            if (!git("cat-file -e \"FETCH_HEAD:" + f + "\"").StartsWith("!ERR")) return result + "\nskip=uncommitted-changes\ndirty=" + f;
            gone.Add(f);
            continue;
        }
        if (!modified.Contains(f)) return result + "\nskip=uncommitted-changes\ndirty=" + f;
        string mine = git("hash-object -- \"" + f + "\"");
        string theirs = git("rev-parse \"FETCH_HEAD:" + f + "\"");
        if (mine.StartsWith("!ERR") || mine != theirs) return result + "\nskip=uncommitted-changes\ndirty=" + f;
        same.Add(f);
    }
    foreach (string f in same) { string add = git("add -- \"" + f + "\""); if (add.StartsWith("!ERR")) return result + "\nskip=uncommitted-changes\nerror=" + add; }
    foreach (string f in gone) { string rm = git("rm -q --cached -- \"" + f + "\""); if (rm.StartsWith("!ERR")) return result + "\nskip=uncommitted-changes\nerror=" + rm; }
    result += "\nstaged-identical=" + same.Count + "\nstaged-deleted=" + gone.Count;
}
// Files the pull adds may already sit untracked on the PC (e.g. .meta files Unity generated before they
// were committed). Remove such a file only when it is byte-identical to the incoming one; otherwise stop.
string added = git("diff --name-only --diff-filter=A HEAD FETCH_HEAD");
if (added.StartsWith("!ERR")) return result + "\nskip=fetch-failed\nerror=" + added;
var identical = new System.Collections.Generic.List<string>();
foreach (string rel in added.Split('\n')) {
    string f = rel.Trim();
    if (f.Length == 0) continue;
    string full = System.IO.Path.Combine(root, f);
    if (!System.IO.File.Exists(full)) continue;
    string mine = git("hash-object -- \"" + f + "\"");
    string theirs = git("rev-parse \"FETCH_HEAD:" + f + "\"");
    if (mine.StartsWith("!ERR") || mine != theirs) return result + "\nskip=untracked-differs\nerror=" + f;
    identical.Add(full);
}
foreach (string full in identical) System.IO.File.Delete(full);
string merge = git("merge --ff-only FETCH_HEAD");
if (merge.StartsWith("!ERR")) {
    // Diagnostics for the next run: what the index holds for the refused files.
    var refused = new System.Collections.Generic.List<string>();
    foreach (string line in merge.Split('\n')) if (line.StartsWith("\t") && line.Trim().Length > 0) refused.Add("\"" + line.Trim() + "\"");
    string diag = "\n--- git diff --cached --stat HEAD\n" + git("diff --cached --stat HEAD");
    if (refused.Count > 0) diag += "\n--- git ls-files -s\n" + git("ls-files -s -- " + string.Join(" ", refused.ToArray()));
    return result + "\nskip=not-fast-forward\nerror=" + merge + diag;
}
return result + "\nafter=" + git("rev-parse HEAD") + "\npulled=yes";
'''
SKIP_KO = {
    "other-branch": "PC 프로젝트가 다른 브랜치에 있음",
    "uncommitted-changes": "PC에 저장(커밋) 안 한 변경이 있음(받을 커밋과 내용이 다름)",
    "fetch-failed": "PC에서 GitHub fetch 실패",
    "not-fast-forward": "빨리 감기로 받을 수 없음(PC에만 있는 커밋이거나 로컬 변경과 겹침)",
    "untracked-differs": "받을 파일과 내용이 다른 git 밖 파일이 PC에 있음",
}


def parse_sync_result(text):
    """key=value lines from SYNC_CODE. A line that does not start with a key continues the previous value
    (multi-line git errors such as the file list of a refused merge), joined with newlines."""
    info, last = {}, None
    for line in text.splitlines():
        m = re.match(r"([a-z][a-z-]*)=(.*)", line)
        if m:
            last = m.group(1)
            info[last] = m.group(2)
        elif last is not None and line.strip():
            info[last] += "\n" + line
    return info


def step_sync(unity, branch, expect_sha, log):
    """Safely update the PC project to the PR commit: same branch, fast-forward only. Uncommitted changes stop the
    sync unless every changed tracked file is byte-identical to the incoming commit (editor output already copied
    into it). Never switches branch, stashes, resets or forces."""
    if not re.fullmatch(r"[A-Za-z0-9._/-]+", branch) or ".." in branch:
        raise Unreachable(f"bad branch name: {branch!r}")
    unity.wait_idle(log, "sync")
    log(f"sync: PC project -> {branch} (fast-forward only)")
    saved = mcp.TIMEOUT
    mcp.TIMEOUT = 900  # fetching a large repository can take minutes
    try:
        r = unity.call("execute_code", {"action": "execute", "code": SYNC_CODE.replace("__BRANCH__", branch),
                                        "safety_checks": False, "compiler": "codedom"})
    finally:
        mcp.TIMEOUT = saved
    if not r.get("success"):
        raise Unreachable("sync failed: " + json.dumps(r, ensure_ascii=False)[:300])
    info = parse_sync_result(str((r.get("data") or {}).get("result", "")))
    head = info.get("after") or info.get("before") or ""
    skip = info.get("skip")
    if expect_sha:
        expect = expect_sha.strip().lower()
        matches = len(expect) >= 7 and head.lower().startswith(expect)
    else:
        matches = not skip
    if info.get("index-restored", "0") not in ("", "0"):
        log(f"sync: index-restored={info['index-restored']} (index entries reset to HEAD content; working tree untouched)")
    if skip and "\n" in info.get("error", ""):
        # Keep the full git message (e.g. the file list after "would be overwritten by merge:") in the log.
        log("sync: git error:\n" + "\n".join("[verify]   " + l for l in info["error"].splitlines()))
    note = SKIP_KO.get(skip, skip) if skip else ("받아옴" if info.get("pulled") == "yes" else "")
    if skip and info.get("error"):
        note += f" ({one_line(info['error'], 120)})"
    if skip and info.get("dirty"):
        note += f" (다른 파일: {one_line(info['dirty'], 160)})"
    return {"branch": info.get("branch"), "before": info.get("before"), "head": head,
            "pulled": info.get("pulled") == "yes", "skip": skip, "note": note, "matches": matches}


def step_compile(unity, log, pulled=False):
    unity.wait_idle(log, "compile")
    # Old entries (earlier runs, play sessions) would count as errors; Unity keeps compile errors after a clear.
    unity.call("read_console", {"action": "clear"})
    # After a pull the PC has new files and folders: a scripts-only refresh imports them late, and the
    # compile then misses new types (CS0246). Force a full refresh in that case.
    mode, scope = ("force", "all") if pulled else ("if_dirty", "scripts")
    log(f"compile: refresh_unity ({scope}, {mode}, compile request)")
    r = unity.call("refresh_unity", {"mode": mode, "scope": scope, "compile": "request", "wait_for_ready": True})
    if not r.get("success"):
        # Not a compile error — the request itself was refused (e.g. tests running). Keep the raw answer.
        raise Unreachable("refresh_unity refused: " + json.dumps(r, ensure_ascii=False)[:300])
    # The request returns before a domain reload ends; compile errors then show up in the Console (next step).
    unity.wait_idle(log, "compile finish")
    return {"ok": True, "note": r.get("message") or ""}


def step_console(unity, log):
    log("console: read_console (errors, warnings)")
    counts = {}
    samples = []
    compile_lines = []
    for kind in ("error", "warning"):
        r = unity.call("read_console", {"action": "get", "types": [kind], "count": "200", "format": "json"})
        entries = []
        for e in r.get("data") or []:
            text = ((e.get("message") if isinstance(e, dict) else str(e)) or "").strip()
            if not any(p.search(text) for p in CONSOLE_IGNORE):
                entries.append(text)
        counts[kind] = len(entries)
        if kind == "error":
            compile_lines = [t for t in entries if re.search(r"error CS\d{4}", t)]
        if kind == "error":
            samples += [t.splitlines()[0][:200] for t in entries[:5] if t]
    return {"errors": counts.get("error", 0), "warnings": counts.get("warning", 0), "samples": samples,
            "compile_errors": sum(1 for s in compile_lines if s)}


def test_filter(names):
    """Test class or test names -> Unity group regexes (a class name also matches all its tests)."""
    return ["^" + re.escape(n) + r"(\.|$)" for n in names]


def step_tests(unity, log, names=None):
    unity.wait_idle(log, "tests")
    args = {"mode": "EditMode", "include_failed_tests": True}
    if names:
        args["group_names"] = test_filter(names)
    log("tests: run_tests EditMode " + (", ".join(names) if names else "(all)"))
    asked_ms = int(time.time() * 1000)
    # No automatic retry: starting the run can reload the domain and drop the answer while the run goes on.
    r = unity.call("run_tests", args, retry=False)
    job = (r.get("data") or {}).get("job_id")
    if not job:
        job = adopt_started_job(unity, asked_ms, log)
    if not job:
        raise Unreachable("run_tests gave no job_id: " + json.dumps(r, ensure_ascii=False)[:300])
    started = time.time()
    error = None
    while True:
        r = unity.call("get_test_job", {"job_id": job, "wait_timeout": POLL_SECONDS, "include_failed_tests": True})
        data = r.get("data") or {}
        status = data.get("status")
        if not r.get("success", True):
            error = r.get("error") or r.get("message") or error
        progress = data.get("progress") or {}
        log(f"tests: {status} {progress.get('completed')}/{progress.get('total')}")
        if status not in ("running", "pending", "queued", None):
            break
        if time.time() - started > RUN_LIMIT_SECONDS:
            raise Unreachable(f"test job {job} did not finish within {RUN_LIMIT_SECONDS // 60} minutes")
    failures = list(progress.get("failures_so_far") or [])
    result = data.get("result") or {}
    for f in result.get("failures") or result.get("failed_tests") or []:
        if all(f.get("full_name") != g.get("full_name") for g in failures):
            failures.append(f)
    total = progress.get("total") or result.get("total") or 0
    error = data.get("error") or result.get("error") or error
    return {"job": job, "status": status, "total": total, "failures": failures, "error": error,
            "seconds": round(((data.get("finished_unix_ms") or 0) - (data.get("started_unix_ms") or 0)) / 1000)}


def tests_not_run(tests_r, names=None):
    """Why the test step must not count as a pass even with no failures, or None if it really ran.

    The job counts as not run when it ran 0 tests, or when it ended in a failure state
    (JOB_FAILED_STATES) without reporting a single failed test — then nothing was verified.
    A failure state that does list failed tests is left to the normal classification (exit 1).
    """
    if tests_r is None:
        return None
    status = str(tests_r.get("status") or "").lower()
    total = tests_r.get("total") or 0
    broke = status in JOB_FAILED_STATES and not tests_r.get("failures")
    if total > 0 and not broke:
        return None
    error = f" · {one_line(tests_r['error'], 120)}" if tests_r.get("error") else ""
    if broke:
        return f"시험이 돌지 않음(작업 상태 {status}, 총 {total}){error}"
    if names:
        return f"선택한 시험이 하나도 없음(--tests 이름에 맞는 시험 0개, 작업 상태 {status or '?'}){error}"
    return f"시험이 돌지 않음(작업 상태 {status or '?'}, 총 0){error}"


def adopt_started_job(unity, asked_ms, log):
    """The answer to run_tests was lost: find the run that started after we asked (clocks may differ a little)."""
    for _ in range(12):
        s = unity.state() or {}
        tests = s.get("tests") or {}
        started = tests.get("started_unix_ms") or 0
        if tests.get("is_running") and tests.get("current_job_id") and started >= asked_ms - 30000:
            log(f"tests: answer lost, following job {tests['current_job_id']}")
            return tests["current_job_id"]
        time.sleep(5)
    return None


def classify(failures, known):
    groups = {"new": [], "known": [], "environment": []}
    for f in failures:
        name = f.get("full_name") or f.get("name") or "?"
        message = (f.get("message") or "").strip()
        if any(p.search(message) for p in ENVIRONMENT_PATTERNS):
            groups["environment"].append((name, message))
        elif name in known:
            groups["known"].append((name, known[name] or message))
        else:
            groups["new"].append((name, message))
    return groups


def one_line(text, limit=160):
    text = " ".join((text or "").replace("|", "\\|").split())
    return text if len(text) <= limit else text[: limit - 1] + "…"


def report(compile_r, console_r, tests_r, groups, known, unreachable, sync_r=None, names=None, expect_sha=None):
    lines = ["| 항목 | 결과 |", "|---|---|"]
    if unreachable:
        lines.append(f"| Unity 검증 | ⚠️ **하지 못함** — {one_line(unreachable)} |")
    if sync_r is not None:
        head = (sync_r["head"] or "?")[:8]
        if sync_r["matches"]:
            how = f"받아옴 {(sync_r['before'] or '?')[:8]} → {head}" if sync_r["pulled"] else f"이미 최신 {head}"
            lines.append(f"| PC 프로젝트 | ✅ {how} (`{sync_r['branch']}`) |")
        else:
            why = sync_r["note"] or "PR 커밋과 다름"
            want = f" · PR 커밋 {expect_sha[:8]}" if expect_sha else ""
            lines.append(f"| PC 프로젝트 | ⚠️ **참고용 결과** — {one_line(why)} · PC 커밋 {head}{want} |")
    if compile_r is not None:
        lines.append(f"| 컴파일 | {'✅ 성공' if compile_r['ok'] else '❌ 실패 — ' + one_line(compile_r['note'])} |")
    if console_r is not None:
        mark = "✅" if console_r["errors"] == 0 else "❌"
        lines.append(f"| Console | {mark} 오류 {console_r['errors']} · 경고 {console_r['warnings']} |")
    not_run = tests_not_run(tests_r, names)
    if tests_r is not None:
        failed = sum(len(v) for v in groups.values())
        passed = max(tests_r["total"] - failed, 0)
        mark = "✅" if not groups["new"] else "❌"
        label = "EditMode 선택(" + ", ".join(f"`{n}`" for n in names) + ")" if names else "EditMode 전체"
        if not_run and not groups["new"]:
            lines.append(f"| {label} | ⚠️ **{not_run}** |")
        else:
            lines.append(
                f"| {label} | {mark} {tests_r['total']}개 중 통과 {passed} · 새 실패 {len(groups['new'])} · "
                f"기존 실패 {len(groups['known'])} · 환경 문제 {len(groups['environment'])} ({tests_r['seconds']}초) |"
            )
    out = ["### Unity 검증 (tools/verify.py)", ""] + lines
    titles = {
        "new": "새 실패 — 이 PR에서 확인 필요",
        "known": "기존 실패 — tools/known_failures.txt",
        "environment": "환경 문제 — 에디터 설정 때문에 실패(코드 문제 아님)",
    }
    for key in ("new", "known", "environment"):
        if groups.get(key):
            out += ["", f"**{titles[key]}**", ""]
            out += [f"- `{name}` — {one_line(msg)}" for name, msg in groups[key]]
    if groups.get("environment"):
        out += ["", "> 환경 문제 해결: 에디터 메뉴 TagOfChaos/Network에서 방식을 photon으로 두거나 Steam 클라이언트를 켠 뒤 다시 돌린다."]
    if console_r and console_r["samples"]:
        out += ["", "**Console 오류(앞 5개)**", ""] + [f"- {one_line(s)}" for s in console_r["samples"]]
    return "\n".join(out) + "\n"


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--server", default=os.environ.get("MCP_SERVER", "unityMCP"))
    p.add_argument("--url")
    p.add_argument("--out", help="also write the Markdown report to this file")
    p.add_argument("--skip-compile", action="store_true")
    p.add_argument("--skip-tests", action="store_true")
    p.add_argument("--tests", help="comma-separated test classes or test names (default: all EditMode tests)")
    p.add_argument("--sync-branch", help="first update the PC project to this branch — only if it is already on it, "
                                         "has no uncommitted changes, and can fast-forward")
    p.add_argument("--expect-sha", help="the PR commit; results are marked as reference-only if the PC is elsewhere")
    args = p.parse_args()
    names = [n.strip() for n in (args.tests or "").split(",") if n.strip()] or None

    def log(msg):
        print(f"[verify] {msg}", file=sys.stderr, flush=True)

    known = load_known()
    compile_r = console_r = tests_r = sync_r = None
    groups = {"new": [], "known": [], "environment": []}
    unreachable = None
    try:
        unity = Unity(args.server, args.url)
        log(f"Unity MCP: {unity.url}")
        if args.sync_branch:
            sync_r = step_sync(unity, args.sync_branch, args.expect_sha, log)
            log(f"sync: {sync_r['note'] or 'ok'} (head {sync_r['head'][:8]})")
        if not args.skip_compile:
            compile_r = step_compile(unity, log, pulled=bool(sync_r and sync_r["pulled"]))
        console_r = step_console(unity, log)
        if compile_r is not None and console_r["compile_errors"]:
            compile_r = {"ok": False, "note": f"컴파일 오류 {console_r['compile_errors']}개 (Console)"}
        if not args.skip_tests:
            tests_r = step_tests(unity, log, names)
            groups = classify(tests_r["failures"], known)
    except Unreachable as e:
        unreachable = str(e)
    except SystemExit as e:  # mcp.die() on a missing URL
        unreachable = f"MCP setup error (exit {e.code})"

    text = report(compile_r, console_r, tests_r, groups, known, unreachable, sync_r, names, args.expect_sha)
    print(text)
    if args.out:
        with open(args.out, "w", encoding="utf-8") as f:
            f.write(text)

    if unreachable or (tests_r is None and not args.skip_tests):
        return 3
    bad = (compile_r is not None and not compile_r["ok"]) or (console_r and console_r["errors"] > 0) or groups["new"]
    if bad:
        return 1
    not_run = tests_not_run(tests_r, names)
    if not_run:
        log("tests: " + not_run)
        return 3
    return 4 if sync_r is not None and not sync_r["matches"] else 0


if __name__ == "__main__":
    sys.exit(main())
