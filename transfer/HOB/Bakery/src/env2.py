import bpy, bmesh, mathutils, json
from mathutils.bvhtree import BVHTree
V = mathutils.Vector
sc = bpy.data.scenes["BK_Inspect"]
meshes = sorted([o for o in sc.objects if o.type == 'MESH'], key=lambda o: o.location.x)
names = ["과일 창고", "딸기잼 공장", "밀공장", "사과 공방", "아몬드 공장", "오렌지 공방", "초콜릿 공장"]
for i, o in enumerate(meshes):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
    pts = [v.co for v in bm.verts]
    mn = V((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = V((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    s = 14.0 / (mx.x - mn.x); cx = (mn.x + mx.x) / 2; cy = (mn.y + mx.y) / 2
    for v in bm.verts: v.co = V(((v.co.x - cx) * s, (v.co.y - cy) * s, (v.co.z - mn.z) * s))
    bvh = BVHTree.FromBMesh(bm); bm.free()
    D = (mx.y - mn.y) * s; H = (mx.z - mn.z) * s
    print("==", names[i], "D %.1f H %.1f" % (D, H))
    print("  ztop rows (y from -D/2 front to back), x -6..6:")
    y = -D / 2 + 0.5
    while y < D / 2:
        row = []
        for x in range(-7, 8):
            r = bvh.ray_cast(V((x, y, H + 3)), V((0, 0, -1))); row.append("%4.1f" % (r[0].z if r[0] else 0))
        print("   y%+5.1f " % y + " ".join(row)); y += 1.0
    for z in (1.5, 3.0):
        f = []; b = []
        for x in range(-7, 8):
            r = bvh.ray_cast(V((x, -D, z)), V((0, 1, 0))); f.append("%5.1f" % (r[0].y if r[0] else 99))
            r = bvh.ray_cast(V((x, D, z)), V((0, -1, 0))); b.append("%5.1f" % (r[0].y if r[0] else -99))
        print("  z%.1f front y:" % z, " ".join(f)); print("  z%.1f back  y:" % z, " ".join(b))
