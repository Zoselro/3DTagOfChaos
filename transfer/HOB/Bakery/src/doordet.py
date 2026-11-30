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
import json
res = {}
G = 0.04
for key, i, dx, zs in DOORS:
    bvh, D, H, _ = ns["bk_bvh"][i]
    r = bvh.ray_cast(V((dx, -D, zs)), V((0, 1, 0))); leafy = r[0].y
    nx, nz = int(3.6 / G), int(4.4 / G)
    Y = {}
    for a in range(nx):
        x = dx - 1.8 + a * G
        for b in range(nz):
            z = b * G
            h = bvh.ray_cast(V((x, leafy - 0.45, z)), V((0, 1, 0)), 1.0)
            Y[(a, b)] = h[0].y if h[0] else 9
    seed = (int(1.8 / G), int(zs / G)); seen = {seed}; st = [seed]
    while st:
        a, b = st.pop()
        for q in ((a+1,b),(a-1,b),(a,b+1),(a,b-1)):
            if q in Y and q not in seen and abs(Y[q] - leafy) < 0.12 and abs(Y[q] - Y[(a, b)]) < 0.05:
                seen.add(q); st.append(q)
    cols = {}
    for a, b in seen: cols.setdefault(a, []).append(b)
    xs = sorted(cols)
    # fill holes per column
    prof = [(round(dx - 1.8 + a * G, 3), round(min(cols[a]) * G, 3), round(max(cols[a]) * G, 3)) for a in xs if len(cols[a]) > 5]
    zb = sorted(p[1] for p in prof)[len(prof)//2]; zt = max(p[2] for p in prof)
    res[key] = dict(i=i, leafy=round(leafy, 3), x0=prof[0][0], x1=prof[-1][0], zb=zb, zt=zt, prof=prof)
    print(key, "leafy %.2f x %.2f..%.2f (w %.2f) z %.2f..%.2f (h %.2f)" % (leafy, prof[0][0], prof[-1][0], prof[-1][0]-prof[0][0], zb, zt, zt-zb))
    print("   ", " ".join("%.2f:%.2f-%.2f" % p for p in prof[::3]))
json.dump(res, open(r"F:\3DTagOfChaos\베이커리 맵\_work\_preview\doors.json", "w"))
