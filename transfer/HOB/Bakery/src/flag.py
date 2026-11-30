# 과일 창고 깃발: 구운 깃발 천(빨간 면)을 지우고 펄럭이는 새 깃발(ANIM_<KEY>_Flag, 정점 색 R = 깃대 0 ~ 끝 1, UV u = 같은 방향)
import bpy, bmesh, numpy as np, os, json
from mathutils import Vector as V
KEY = "KEYNAME"; OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
sc = bpy.data.scenes["BK_" + KEY]; bld = sc.objects["BLD_" + KEY]; me = bld.data
for o in list(sc.objects):
    if o.name.startswith("ANIM_" + KEY + "_Flag"): bpy.data.objects.remove(o, do_unlink=True)
im = bpy.data.images.load(os.path.join(OUT, KEY + "_albedo.png")); W_, H_ = im.size
px = np.array(im.pixels[:], dtype=np.float32).reshape(H_, W_, 4)
X0, X1, Y0, Y1, Z0, Z1 = BOX
bm = bmesh.new(); bm.from_mesh(me); uvl = bm.loops.layers.uv.active
dead = []
for fc in bm.faces:
    c = fc.calc_center_median()
    if not (X0 <= c.x <= X1 and Y0 <= c.y <= Y1 and Z0 <= c.z <= Z1): continue
    u = sum((l[uvl].uv for l in fc.loops), V((0, 0))) / len(fc.loops)
    col = px[min(H_ - 1, int(u.y * H_)), min(W_ - 1, int(u.x * W_)), :3]
    if c.x > XCLEAR or (col[0] > 0.35 and col[1] < 0.25 and col[2] < 0.25): dead.append(fc)
bmesh.ops.delete(bm, geom=dead, context="FACES"); bm.to_mesh(me); bm.free()
# 새 깃발(제비꼬리)
PX, PY, ZB, ZT, L = FLAG
nu, nv = 14, 6; fb = bmesh.new(); uv = fb.loops.layers.uv.new("UVMap"); col = fb.loops.layers.color.new("Col")
grid = []
for j in range(nv + 1):
    row = []
    for i in range(nu + 1):
        u = i / nu; t = j / nv
        notch = 0.28 * L * (1 - abs(2 * t - 1)) * (u ** 6)     # 끝 가운데가 들어감
        x = PX + u * L - notch
        row.append(fb.verts.new((x, PY, ZB + (ZT - ZB) * t)))
    grid.append(row)
for j in range(nv):
    for i in range(nu):
        f = fb.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))   # 법선 −Y
        for l in f.loops:
            k = [(j, i), (j, i + 1), (j + 1, i + 1), (j + 1, i)][list(f.loops).index(l)]
            u = k[1] / nu; l[uv].uv = (u, k[0] / nv); l[col] = (u, 0, 0, 1)
fm = bpy.data.meshes.new("ANIM_" + KEY + "_Flag"); fb.to_mesh(fm); fb.free()
m = bpy.data.materials.get("HOB_Flag") or bpy.data.materials.new("HOB_Flag"); fm.materials.append(m)
o = bpy.data.objects.new(fm.name, fm); sc.collection.objects.link(o)
a = json.load(open(OUT + "/anim.json")) if os.path.exists(OUT + "/anim.json") else {}
a["flag"] = dict(pole=[PX, PY], z=[ZB, ZT], length=L, removed=len(dead)); json.dump(a, open(OUT + "/anim.json", "w"), indent=1)
print(KEY, "flag removed faces", len(dead))
