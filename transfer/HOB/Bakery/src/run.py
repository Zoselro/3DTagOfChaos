# run.py <script> [KEY=VALUE substitutions...] : send a bk script to Blender MCP
import sys, json, subprocess
sys.path.insert(0, "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad")
import bmcp
code = open(sys.argv[1]).read()
for kv in sys.argv[2:]:
    k, v = kv.split("=", 1); code = code.replace(k, v)
print(bmcp.call("execute_blender_code", {"code": code}))
