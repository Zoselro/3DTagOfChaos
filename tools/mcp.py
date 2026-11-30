#!/usr/bin/env python3
"""Minimal MCP (Streamable HTTP) client CLI.

Claude Code reads MCP server URLs only once, when a session starts. Quick
Cloudflare tunnels (trycloudflare.com) change their URL on every restart, so a
running session loses its MCP tools. This CLI re-reads the URL on every run,
which lets any session reach the server through Bash.

URL resolution order:
  1. --url <url>
  2. env var MCP_URL
  3. .mcp.json -> mcpServers.<--server> (default: unityMCP)

Usage:
  python3 tools/mcp.py set-url <url>          # update .mcp.json
  python3 tools/mcp.py ping                   # handshake, print server info
  python3 tools/mcp.py tools [--full]         # list tools
  python3 tools/mcp.py schema <tool>          # print one tool's input schema
  python3 tools/mcp.py call <tool> ['<json>'] # call a tool (args JSON or @file)
  python3 tools/mcp.py resources              # list resources
  python3 tools/mcp.py read <uri>             # read a resource
  python3 tools/mcp.py reset                  # forget cached MCP session

The MCP session id is cached in ~/.cache/mcp-cli/ per URL, so state set on the
server (e.g. set_active_instance) persists across calls.
"""

import argparse
import hashlib
import json
import os
import sys
import urllib.error
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MCP_JSON = os.path.join(ROOT, ".mcp.json")
CACHE_DIR = os.path.expanduser("~/.cache/mcp-cli")
PROTOCOL = "2025-06-18"
TIMEOUT = float(os.environ.get("MCP_TIMEOUT", "120"))


def die(msg, code=1):
    print(f"error: {msg}", file=sys.stderr)
    sys.exit(code)


def load_mcp_json():
    try:
        with open(MCP_JSON, encoding="utf-8") as f:
            return json.load(f)
    except FileNotFoundError:
        return {"mcpServers": {}}


def resolve_url(args):
    if args.url:
        return args.url
    if os.environ.get("MCP_URL"):
        return os.environ["MCP_URL"]
    server = load_mcp_json().get("mcpServers", {}).get(args.server)
    if not server or not server.get("url"):
        die(f"no URL for server '{args.server}' in {MCP_JSON}; use set-url or --url")
    return server["url"]


class Client:
    def __init__(self, url):
        self.url = url
        self.next_id = 1
        key = hashlib.sha256(url.encode()).hexdigest()[:16]
        self.cache_file = os.path.join(CACHE_DIR, f"{key}.json")
        self.session_id = None
        try:
            with open(self.cache_file) as f:
                self.session_id = json.load(f).get("session_id")
        except (OSError, ValueError):
            pass

    def _save(self):
        os.makedirs(CACHE_DIR, exist_ok=True)
        with open(self.cache_file, "w") as f:
            json.dump({"url": self.url, "session_id": self.session_id}, f)

    def reset(self):
        self.session_id = None
        try:
            os.remove(self.cache_file)
        except OSError:
            pass

    def _post(self, payload):
        headers = {
            "Content-Type": "application/json",
            "Accept": "application/json, text/event-stream",
            "MCP-Protocol-Version": PROTOCOL,
        }
        if self.session_id:
            headers["Mcp-Session-Id"] = self.session_id
        req = urllib.request.Request(
            self.url, data=json.dumps(payload).encode(), headers=headers, method="POST"
        )
        with urllib.request.urlopen(req, timeout=TIMEOUT) as resp:
            sid = resp.headers.get("mcp-session-id")
            if sid:
                self.session_id = sid
            ctype = resp.headers.get("content-type", "")
            body = resp.read().decode("utf-8", "replace")
        return ctype, body

    @staticmethod
    def _parse(ctype, body, want_id):
        msgs = []
        if "text/event-stream" in ctype:
            data = []
            for line in body.splitlines() + [""]:
                if line.startswith("data:"):
                    data.append(line[5:].lstrip())
                elif line == "" and data:
                    try:
                        msgs.append(json.loads("\n".join(data)))
                    except ValueError:
                        pass
                    data = []
        elif body.strip():
            parsed = json.loads(body)
            msgs = parsed if isinstance(parsed, list) else [parsed]
        for m in msgs:
            if isinstance(m, dict) and m.get("id") == want_id:
                return m
        return None

    def _request_raw(self, method, params=None):
        rid = self.next_id
        self.next_id += 1
        payload = {"jsonrpc": "2.0", "id": rid, "method": method}
        if params is not None:
            payload["params"] = params
        ctype, body = self._post(payload)
        msg = self._parse(ctype, body, rid)
        if msg is None:
            die(f"no response for '{method}' (body: {body[:300]!r})")
        if "error" in msg:
            raise RpcError(msg["error"])
        return msg.get("result")

    def initialize(self):
        self.session_id = None
        result = self._request_raw(
            "initialize",
            {
                "protocolVersion": PROTOCOL,
                "capabilities": {},
                "clientInfo": {"name": "mcp-cli", "version": "1.0"},
            },
        )
        self._post({"jsonrpc": "2.0", "method": "notifications/initialized"})
        self._save()
        return result

    def request(self, method, params=None):
        if not self.session_id:
            self.initialize()
        try:
            return self._request_raw(method, params)
        except urllib.error.HTTPError as e:
            # Expired/unknown session -> re-handshake once.
            if e.code in (400, 404):
                self.initialize()
                return self._request_raw(method, params)
            raise


class RpcError(Exception):
    pass


def print_tool_result(result):
    if result.get("structuredContent") is not None and not result.get("content"):
        print(json.dumps(result["structuredContent"], indent=2, ensure_ascii=False))
    for item in result.get("content", []):
        t = item.get("type")
        if t == "text":
            text = item.get("text", "")
            try:
                print(json.dumps(json.loads(text), indent=2, ensure_ascii=False))
            except ValueError:
                print(text)
        elif t == "image":
            print(f"[image {item.get('mimeType')} {len(item.get('data', ''))} b64 chars]")
        else:
            print(json.dumps(item, indent=2, ensure_ascii=False))
    if result.get("isError"):
        sys.exit(2)


def parse_args_json(raw):
    if raw is None:
        return {}
    if raw.startswith("@"):
        with open(raw[1:], encoding="utf-8") as f:
            raw = f.read()
    try:
        val = json.loads(raw)
    except ValueError as e:
        die(f"tool arguments must be JSON: {e}")
    if not isinstance(val, dict):
        die("tool arguments must be a JSON object")
    return val


def main():
    p = argparse.ArgumentParser(description="MCP Streamable HTTP client")
    p.add_argument("--server", default=os.environ.get("MCP_SERVER", "unityMCP"))
    p.add_argument("--url")
    sub = p.add_subparsers(dest="cmd", required=True)
    s = sub.add_parser("set-url")
    s.add_argument("new_url")
    sub.add_parser("ping")
    s = sub.add_parser("tools")
    s.add_argument("--full", action="store_true")
    s = sub.add_parser("schema")
    s.add_argument("tool")
    s = sub.add_parser("call")
    s.add_argument("tool")
    s.add_argument("arguments", nargs="?")
    sub.add_parser("resources")
    s = sub.add_parser("read")
    s.add_argument("uri")
    sub.add_parser("reset")
    args = p.parse_args()

    if args.cmd == "set-url":
        cfg = load_mcp_json()
        cfg.setdefault("mcpServers", {}).setdefault(args.server, {"type": "http"})
        cfg["mcpServers"][args.server]["url"] = args.new_url
        with open(MCP_JSON, "w", encoding="utf-8") as f:
            json.dump(cfg, f, indent=2, ensure_ascii=False)
            f.write("\n")
        print(f"{args.server} -> {args.new_url}")
        return

    url = resolve_url(args)
    c = Client(url)
    try:
        if args.cmd == "reset":
            c.reset()
            print("session cache cleared")
        elif args.cmd == "ping":
            info = c.initialize()
            si = info.get("serverInfo", {})
            print(f"OK {url}\nserver: {si.get('name')} {si.get('version')}")
        elif args.cmd in ("tools", "schema"):
            tools, cursor = [], None
            while True:
                r = c.request("tools/list", {"cursor": cursor} if cursor else {})
                tools += r.get("tools", [])
                cursor = r.get("nextCursor")
                if not cursor:
                    break
            if args.cmd == "schema":
                match = [t for t in tools if t["name"] == args.tool]
                if not match:
                    die(f"tool '{args.tool}' not found")
                print(json.dumps(match[0], indent=2, ensure_ascii=False))
            elif args.full:
                print(json.dumps(tools, indent=2, ensure_ascii=False))
            else:
                for t in tools:
                    desc = (t.get("description") or "").strip().splitlines()
                    print(f"{t['name']}: {desc[0][:120] if desc else ''}")
        elif args.cmd == "call":
            r = c.request(
                "tools/call", {"name": args.tool, "arguments": parse_args_json(args.arguments)}
            )
            print_tool_result(r)
        elif args.cmd == "resources":
            r = c.request("resources/list", {})
            for res in r.get("resources", []):
                print(f"{res.get('uri')}  {res.get('name', '')}")
        elif args.cmd == "read":
            r = c.request("resources/read", {"uri": args.uri})
            for item in r.get("contents", []):
                text = item.get("text")
                if text is None:
                    print(json.dumps(item, indent=2, ensure_ascii=False))
                    continue
                try:
                    print(json.dumps(json.loads(text), indent=2, ensure_ascii=False))
                except ValueError:
                    print(text)
    except RpcError as e:
        die(f"MCP error: {e}")
    except urllib.error.HTTPError as e:
        die(f"HTTP {e.code} from {url}: {e.read()[:300]!r}")
    except urllib.error.URLError as e:
        die(f"cannot reach {url}: {e.reason} (tunnel down or URL changed? use set-url)")


if __name__ == "__main__":
    main()
