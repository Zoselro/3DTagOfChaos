import os
p = r"F:\3DTagOfChaos\베이커리 맵\_work\hobsrc\props.log"
t = open(p, encoding="utf-8", errors="replace").read()
print("\n".join(l for l in t.splitlines() if l.startswith(("OBJ", "Traceback", "  File", "Error", "Blender quit")) or "Error" in l)[-4000:])
