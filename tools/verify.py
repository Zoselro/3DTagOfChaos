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

Exit code: 0 = verified, 1 = compile errors or new test failures,
           3 = Unity MCP unreachable or the run did not finish (PR must be a draft).
"""

import argparse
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
DISCONNECT_RETRIES = 20
# Messages that mean "the editor setup is wrong", not "the code is wrong"
ENVIRONMENT_PATTERNS = [
    re.compile(r"Network mode '\w+' \(editor\) could not start"),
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


def step_compile(unity, log):
    unity.wait_idle(log, "compile")
    # Old entries (earlier runs, play sessions) would count as errors; Unity keeps compile errors after a clear.
    unity.call("read_console", {"action": "clear"})
    log("compile: refresh_unity (scripts, compile request)")
    r = unity.call("refresh_unity", {"mode": "if_dirty", "scope": "scripts", "compile": "request", "wait_for_ready": True})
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
    for kind in ("error", "warning"):
        r = unity.call("read_console", {"action": "get", "types": [kind], "count": "200", "format": "json"})
        entries = r.get("data") or []
        counts[kind] = len(entries)
        if kind == "error":
            for e in entries[:5]:
                text = e.get("message") if isinstance(e, dict) else str(e)
                samples.append((text or "").strip().splitlines()[0][:200] if text else "")
    return {"errors": counts.get("error", 0), "warnings": counts.get("warning", 0), "samples": samples}


def step_tests(unity, log):
    unity.wait_idle(log, "tests")
    log("tests: run_tests EditMode (all)")
    asked_ms = int(time.time() * 1000)
    # No automatic retry: starting the run can reload the domain and drop the answer while the run goes on.
    r = unity.call("run_tests", {"mode": "EditMode", "include_failed_tests": True}, retry=False)
    job = (r.get("data") or {}).get("job_id")
    if not job:
        job = adopt_started_job(unity, asked_ms, log)
    if not job:
        raise Unreachable("run_tests gave no job_id: " + json.dumps(r, ensure_ascii=False)[:300])
    started = time.time()
    while True:
        r = unity.call("get_test_job", {"job_id": job, "wait_timeout": POLL_SECONDS, "include_failed_tests": True})
        data = r.get("data") or {}
        status = data.get("status")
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
    return {"job": job, "status": status, "total": total, "failures": failures,
            "seconds": round(((data.get("finished_unix_ms") or 0) - (data.get("started_unix_ms") or 0)) / 1000)}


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


def report(compile_r, console_r, tests_r, groups, known, unreachable):
    lines = ["| 항목 | 결과 |", "|---|---|"]
    if unreachable:
        lines.append(f"| Unity 검증 | ⚠️ **하지 못함** — {one_line(unreachable)} |")
    if compile_r is not None:
        lines.append(f"| 컴파일 | {'✅ 성공' if compile_r['ok'] else '❌ 실패 — ' + one_line(compile_r['note'])} |")
    if console_r is not None:
        mark = "✅" if console_r["errors"] == 0 else "❌"
        lines.append(f"| Console | {mark} 오류 {console_r['errors']} · 경고 {console_r['warnings']} |")
    if tests_r is not None:
        failed = sum(len(v) for v in groups.values())
        passed = max(tests_r["total"] - failed, 0)
        mark = "✅" if not groups["new"] else "❌"
        lines.append(
            f"| EditMode 전체 | {mark} {tests_r['total']}개 중 통과 {passed} · 새 실패 {len(groups['new'])} · "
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
    args = p.parse_args()

    def log(msg):
        print(f"[verify] {msg}", file=sys.stderr, flush=True)

    known = load_known()
    compile_r = console_r = tests_r = None
    groups = {"new": [], "known": [], "environment": []}
    unreachable = None
    try:
        unity = Unity(args.server, args.url)
        log(f"Unity MCP: {unity.url}")
        if not args.skip_compile:
            compile_r = step_compile(unity, log)
        console_r = step_console(unity, log)
        if not args.skip_tests:
            tests_r = step_tests(unity, log)
            groups = classify(tests_r["failures"], known)
    except Unreachable as e:
        unreachable = str(e)
    except SystemExit as e:  # mcp.die() on a missing URL
        unreachable = f"MCP setup error (exit {e.code})"

    text = report(compile_r, console_r, tests_r, groups, known, unreachable)
    print(text)
    if args.out:
        with open(args.out, "w", encoding="utf-8") as f:
            f.write(text)

    if unreachable or (tests_r is None and not args.skip_tests):
        return 3
    bad = (compile_r is not None and not compile_r["ok"]) or (console_r and console_r["errors"] > 0) or groups["new"]
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
