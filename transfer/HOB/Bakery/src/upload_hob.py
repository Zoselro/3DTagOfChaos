# upload hob/*.py to the PC work folder via Blender MCP
import sys, os, base64, glob
sys.path.insert(0, "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad")
import bmcp
D = "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/hob/"
files = {os.path.basename(p): base64.b64encode(open(p, "rb").read()).decode() for p in glob.glob(D + "*.py")}
code = "import base64, os\nd = r'F:\\3DTagOfChaos\\베이커리 맵\\_work\\hobsrc'\nos.makedirs(d, exist_ok=True)\nF = %r\nfor n, b in F.items(): open(os.path.join(d, n), 'wb').write(base64.b64decode(b))\nprint('wrote', len(F))" % files
print(bmcp.call("execute_blender_code", {"code": code}))
