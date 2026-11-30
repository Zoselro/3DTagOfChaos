# 밀 공장 앞 구운 밀(노란 면)을 지우고, 그 자리에 흔들리는 밀(HOB_WheatPatch 2 m) 자리를 anim.json["wheat"]로
import bpy, bmesh, numpy as np, os, json, math
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
KEY = "KEYNAME"; OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
sc = bpy.data.scenes["BK_" + KEY]; bld = sc.objects["BLD_" + KEY]; me = bld.data
im = bpy.data.images.load(os.path.join(OUT, KEY + "_albedo.png")); W_, H_ = im.size
px = np.array(im.pixels[:], dtype=np.float32).reshape(H_, W_, 4)
bm = bmesh.new(); bm.from_mesh(me); uvl = bm.loops.layers.uv.active
dead = []; spots = []
for (x0, x1, y0, y1, zmax) in ZONES:
    pts = []
    for fc in bm.faces:
        c = fc.calc_center_median()
        if not (x0 <= c.x <= x1 and y0 <= c.y <= y1 and c.z <= zmax): continue
        u = sum((l[uvl].uv for l in fc.loops), V((0, 0))) / len(fc.loops)
        col = px[min(H_ - 1, int(u.y * H_)), min(W_ - 1, int(u.x * W_)), :3]
        if col[0] > 0.5 and col[1] > 0.33 and col[2] < 0.25 and col[0] > col[2] * 2.2: dead.append(fc); pts.append(c)
    if pts:
        a = np.array([[p.x, p.y] for p in pts]); spots.append((a[:, 0].min(), a[:, 0].max(), a[:, 1].min(), a[:, 1].max()))
bmesh.ops.delete(bm, geom=list(set(dead)), context="FACES")
loose = [v for v in bm.verts if not v.link_faces]; bmesh.ops.delete(bm, geom=loose, context="VERTS")
bm.to_mesh(me)
B = BVHTree.FromBMesh(bm); wheat = []
for (ax0, ax1, ay0, ay1) in spots:
    nx = max(1, int(round((ax1 - ax0) / 1.7))); ny = max(1, int(round((ay1 - ay0) / 1.7)))
    for i in range(nx):
        for j in range(ny):
            x = ax0 + (ax1 - ax0) * (i + 0.5) / nx; y = ay0 + (ay1 - ay0) * (j + 0.5) / ny
            h = B.ray_cast(V((x, y, 8)), V((0, 0, -1)), 12)
            if h[0]: wheat.append([round(x, 3), round(y, 3), round(h[0].z, 3), (i * 37 + j * 71) % 360])
bm.free()
a = json.load(open(OUT + "/anim.json")) if os.path.exists(OUT + "/anim.json") else {}
a["wheat"] = wheat; json.dump(a, open(OUT + "/anim.json", "w"), indent=1)
print(KEY, "wheat faces removed", len(set(dead)), "spots", [tuple(round(v, 2) for v in s) for s in spots], "patches", len(wheat))
