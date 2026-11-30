# 초콜릿 공장 퐁듀 단: 가장자리에서 흘러내리는 초콜릿 줄기(표면을 따라 3.5 cm 떠서) → ANIM_<KEY>_Drip(UV v = 길이 방향, Unity TextureScroll로 흐름)
import bpy, bmesh, math, random, os, json
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
KEY = "KEYNAME"; OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
sc = bpy.data.scenes["BK_" + KEY]; bld = sc.objects["BLD_" + KEY]
for o in list(sc.objects):
    if o.name.startswith("ANIM_" + KEY + "_Drip"): bpy.data.objects.remove(o, do_unlink=True)
bmx = bmesh.new(); bmx.from_mesh(bld.data); B = BVHTree.FromBMesh(bmx)
CX, CY = CEN
def surf(theta, z):
    d = V((math.cos(theta), math.sin(theta), 0)); o = V((CX, CY, z)) + d * 9
    h = B.ray_cast(o, -d, 9.5)
    return (h[0], h[1]) if h[0] else (None, None)
rng = random.Random(5)
db = bmesh.new(); uvl = db.loops.layers.uv.new("UVMap")
n_str = 0
for (zr, n, lmin, lmax) in TIERS:
    for k in range(n):
        th = 2 * math.pi * (k + rng.uniform(-0.3, 0.3)) / n
        L = rng.uniform(lmin, lmax); w = rng.uniform(0.18, 0.32); segs = max(4, int(L / 0.08))
        rings = []
        top_p, top_n = surf(th, zr)
        if top_p is None: continue
        for s in range(segs + 1):
            t = s / segs; z = zr + 0.02 - L * t
            p, nrm = surf(th, z)
            out = V((top_p.x - CX, top_p.y - CY, 0)).normalized()
            r_top = (V((top_p.x, top_p.y, 0)) - V((CX, CY, 0))).length
            r_s = (V((p.x, p.y, 0)) - V((CX, CY, 0))).length if p is not None else 0
            r = max(r_s, r_top - 0.04 * t)                 # 그릇 옆이 안으로 들어가면 가장자리에서 곧게 늘어뜨림
            p = V((CX, CY, z)) + out * r
            tang = V((-out.y, out.x, 0))
            wid = w * (1 - 0.35 * t) * (0.55 if s == segs else 1.0)
            ring = []
            for j in range(5):
                a = math.pi * j / 4                      # 반원 단면(바깥으로 볼록)
                ring.append(db.verts.new(p + out * (0.035 + 0.05 * math.sin(a) * (1 - 0.3 * t)) + tang * (math.cos(a) * wid / 2)))
            rings.append((ring, t * L))
        if len(rings) < 3: continue
        for r0, r1 in zip(rings, rings[1:]):
            for j in range(4):
                f = db.faces.new((r0[0][j], r1[0][j], r1[0][j + 1], r0[0][j + 1]))
                for l, (u, vv) in zip(f.loops, ((j / 4, r0[1]), (j / 4, r1[1]), ((j + 1) / 4, r1[1]), ((j + 1) / 4, r0[1]))): l[uvl].uv = (u * 0.3 + k * 0.17, vv)
        # 끝 방울
        last = rings[-1][0]; c = sum((v.co for v in last), V()) / 5; out = (c - V((CX, CY, c.z))).normalized()
        tip = db.verts.new(c + V((0, 0, -0.09)) + out * 0.01)
        for j in range(4):
            f = db.faces.new((last[j], tip, last[j + 1]))
            for l in f.loops: l[uvl].uv = (j / 4 * 0.3, rings[-1][1] + 0.1)
        n_str += 1
bmesh.ops.recalc_face_normals(db, faces=db.faces[:])
me = bpy.data.meshes.new("ANIM_" + KEY + "_Drip"); db.to_mesh(me); db.free(); bmx.free()
for p in me.polygons: p.use_smooth = True
m = bpy.data.materials.get("HOB_ChocoDrip") or bpy.data.materials.new("HOB_ChocoDrip"); me.materials.append(m)
m.use_nodes = True; _b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"); _b.inputs["Base Color"].default_value = (0.32, 0.14, 0.06, 1); _b.inputs["Roughness"].default_value = 0.2
o = bpy.data.objects.new(me.name, me); sc.collection.objects.link(o)
a = json.load(open(OUT + "/anim.json")) if os.path.exists(OUT + "/anim.json") else {}
a["drips"] = dict(center=[CX, CY], tiers=TIERS, strands=n_str); json.dump(a, open(OUT + "/anim.json", "w"), indent=1)
print(KEY, "drip strands", n_str, "tris", sum(len(p.vertices) - 2 for p in me.polygons))
