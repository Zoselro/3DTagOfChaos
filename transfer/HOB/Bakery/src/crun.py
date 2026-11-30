# crun.py <script> <KEY> [A=B ...] : 클라우드 bpy(5.1)에서 bk 스크립트 실행 — 건물마다 cloud/work/<KEY>.blend(장면 BK_<KEY>)를 열고 끝나면 저장
import sys, os, re, subprocess
D = "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/"
CL = D + "cloud"
script, key = sys.argv[1], sys.argv[2]
cfg = open(D + "bk/cfgk.py").read()
code = open(D + "bk/" + script).read().replace("exec(CFG)", "exec(%r)" % cfg).replace("KEYNAME", key)
for kv in sys.argv[3:]:
    k, v = kv.split("=", 1); code = code.replace(k, v)
code = code.replace(r'r"F:\3DTagOfChaos\베이커리 맵\_work"', repr(CL)).replace(r'r"F:\3DTagOfChaos\베이커리 맵\_work\hobsrc"', repr(D + "hob")).replace(r'r"F:\3DTagOfChaos\베이커리 맵\_work\props"', repr(CL + "/props"))
code = code.replace(r'r"F:\3DTagOfChaos\TagOfChaos\Assets\09. Environment\HeavenOfBakery\Bakery"', repr(CL + "/export")).replace(r'r"F:\3DTagOfChaos\TagOfChaos\Assets\09. Environment\HeavenOfBakery\HQ\Models"', repr(CL + "/props"))
code = re.sub(r"bpy\.context\.window\.scene = [^\n]*", "pass", code)
code = code.replace("os.path.join(", "_J(")
work = f"{CL}/work/{key}.blend"; os.makedirs(CL + "/work", exist_ok=True)
head = f'''
import bpy, os, sys
def _J(*a): return os.path.join(*[x.replace("\\\\", "/") if isinstance(x, str) else x for x in a]).replace("\\\\", "/")
_WORKFILE = {work!r}
if os.path.exists(_WORKFILE): bpy.ops.wm.open_mainfile(filepath=_WORKFILE)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.name = "BK_{key}"
    with bpy.data.libraries.load({CL + "/out/" + key + "/lo.blend"!r}) as (src, dst): dst.objects = [n for n in src.objects if n.startswith("LO_")]
    for o in dst.objects: bpy.context.scene.collection.objects.link(o)
try:
    _p = bpy.context.preferences.addons["cycles"].preferences; _p.compute_device_type = "NONE"
except Exception: pass
'''
foot = f'''
bpy.ops.wm.save_as_mainfile(filepath=_WORKFILE, compress=True)
print("[crun] saved", _WORKFILE)
'''
tmp = f"{CL}/work/_run_{key}.py"
open(tmp, "w").write(head + "\n" + code + "\n" + foot)
r = subprocess.run(["python3.13", tmp], capture_output=True, text=True, cwd=CL)
out = r.stdout + r.stderr
keep = [l for l in out.splitlines() if not l.startswith(("Read blend", "Info:", "Fra:", "Saved:", "Blender quit", "Color management", "  Time:")) and "Warning: Unable" not in l]
print("\n".join(keep[-60:]))
