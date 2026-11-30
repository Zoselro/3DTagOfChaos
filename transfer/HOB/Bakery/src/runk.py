import sys
sys.path.insert(0, "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad")
import bmcp
D = "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/bk/"
cfg = open(D + "cfgk.py").read()
code = open(D + sys.argv[1]).read().replace("exec(CFG)", "exec(%r)" % cfg)
for kv in sys.argv[2:]:
    k, v = kv.split("=", 1); code = code.replace(k, v)
print(bmcp.call("execute_blender_code", {"code": code}))
