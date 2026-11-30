import bpy, bmesh, mathutils, json, os
from mathutils.bvhtree import BVHTree
sc = bpy.data.scenes["BK_Inspect"]
meshes = sorted([o for o in sc.objects if o.type == 'MESH'], key=lambda o: o.location.x)
names = ["과일 창고", "딸기잼 공장", "밀공장", "사과 공방", "아몬드 공장", "오렌지 공방", "초콜릿 공장"]
SIX = [mathutils.Vector(v) for v in ((1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1))]
res = {}
for i, o in enumerate(meshes):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
    pts = [v.co for v in bm.verts]
    mn = mathutils.Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = mathutils.Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    s = 14.0 / (mx.x - mn.x); cx = (mn.x + mx.x) / 2; cy = (mn.y + mx.y) / 2
    for v in bm.verts: v.co = mathutils.Vector(((v.co.x - cx) * s, (v.co.y - cy) * s, (v.co.z - mn.z) * s))
    bvh = BVHTree.FromBMesh(bm); bm.free()
    def inside(p):
        votes = 0
        for d in SIX:
            r = bvh.ray_cast(p, d)
            if r[0] is not None and r[1].dot(d) > 0: votes += 1
        return votes >= 4
    D = (mx.y - mn.y) * s
    # base top: first z above 0 where center column becomes inside (floor)
    rows = []
    best = (0, None)
    grid = {}
    for gx in range(-6, 7):
        for gy in range(-int(D / 2) + 1, int(D / 2)):
            col = []
            for k in range(0, 60):
                z = 0.25 + k * 0.25
                col.append(inside(mathutils.Vector((gx, gy, z))))
            # longest run of inside from bottom-most inside start
            run = 0; start = None; bestrun = (0, 0)
            for k, c in enumerate(col):
                if c:
                    if start is None: start = k
                    run = k - start + 1
                    if run > bestrun[0]: bestrun = (run, start)
                else: start = None
            grid[(gx, gy)] = (round(0.25 + bestrun[1] * 0.25, 2), round(bestrun[0] * 0.25, 2))
    # summary: per row y, list of heights for x -6..6
    lines = []
    for gy in range(-int(D / 2) + 1, int(D / 2)):
        lines.append("y%+d: " % gy + " ".join("%4.1f" % grid[(gx, gy)][1] for gx in range(-6, 7)))
    res[names[i]] = dict(scale=s, depth=D, H=(mx.z - mn.z) * s, rows=lines, z0=[grid[(gx, 0)][0] for gx in range(-6, 7)])
json.dump(res, open(r"F:\3DTagOfChaos\베이커리 맵\_work\_preview\volume.json", "w"), ensure_ascii=False)
for k, v in res.items():
    print("==", k, "H %.1f depth %.1f" % (v["H"], v["depth"]), "floor z0 row y0:", v["z0"])
    for l in v["rows"]: print("  ", l)
