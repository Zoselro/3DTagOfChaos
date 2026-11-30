# B안: out_A/<KEY>(문 2.7 m)의 lo.blend·room.json을 BSCALE배로 키워 out/<KEY>에 쓴다(UV·텍스처 그대로). 두 번 돌려도 out_A에서 시작하므로 겹쳐 커지지 않는다.
import bpy, json, os
from mathutils import Matrix
D = "/tmp/claude-0/-home-user-Blender/64119a3e-1dc9-5521-8758-e4f5bdde9bb8/scratchpad/cloud"
S = 7.0 / 2.7
def sc(v):
    if isinstance(v, float) or isinstance(v, int) and not isinstance(v, bool): return v * S
    if isinstance(v, list): return [sc(x) for x in v]
    if isinstance(v, dict): return {k: sc(x) for k, x in v.items()}
    return v
for key in os.environ["KEYS"].split(","):
    src, dst = f"{D}/out_A/{key}", f"{D}/out/{key}"
    room = json.load(open(src + "/room.json"))
    json.dump(sc(room), open(dst + "/room.json", "w"))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(src + "/lo.blend") as (a, b): b.objects = [n for n in a.objects if n.startswith("LO_")]
    lo = b.objects[0]; bpy.context.scene.collection.objects.link(lo)
    lo.data.transform(Matrix.Scale(S, 4)); lo.data.update()
    for img in bpy.data.images:
        if img.filepath: img.filepath = bpy.path.abspath(img.filepath)
    bpy.data.libraries.write(dst + "/lo.blend", {lo}, fake_user=True, compress=True, path_remap="ABSOLUTE")
    print("[bscale]", key, "dims", [round(v, 2) for v in lo.dimensions], "door", [round(v, 2) for v in sc(room)["room"]["door"]])
