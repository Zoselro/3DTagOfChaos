import bpy, bmesh, mathutils
from mathutils.bvhtree import BVHTree
V = mathutils.Vector
ns = bpy.app.driver_namespace
sc = bpy.data.scenes["BK_Inspect"]
meshes = sorted([o for o in sc.objects if o.type == 'MESH'], key=lambda o: o.location.x)
if "bk_bvh" not in ns:
    ns["bk_bvh"] = {}
    for i, o in enumerate(meshes):
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
        pts = [v.co for v in bm.verts]
        mn = V((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = V((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        s = 14.0 / (mx.x - mn.x); cx = (mn.x + mx.x) / 2; cy = (mn.y + mx.y) / 2
        for v in bm.verts: v.co = V(((v.co.x - cx) * s, (v.co.y - cy) * s, (v.co.z - mn.z) * s))
        ns["bk_bvh"][i] = (BVHTree.FromBMesh(bm), (mx.y - mn.y) * s, (mx.z - mn.z) * s, (cx, cy, mn.z, s))
        bm.free()
DOORS = DOORS_PLACEHOLDER
for i, dx in DOORS:
    bvh, D, H, _ = ns["bk_bvh"][i]
    print("== b%d door x %.2f" % (i, dx))
    z = 4.0
    while z >= -0.01:
        row = []
        x = dx - 2.0
        while x <= dx + 2.0 + 1e-6:
            r = bvh.ray_cast(V((x, -D, z)), V((0, 1, 0)))
            row.append(r[0].y if r[0] else 99)
            x += 0.1
        ref = min(row)
        print(" z%4.1f " % z + "".join(" " if v > 90 else "%d" % min(9, int((v - ref) * 10)) for v in row) + "  ref %.2f" % ref)
        z -= 0.1
