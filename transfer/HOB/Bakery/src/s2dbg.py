import bpy, bmesh, json, os
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
KEY = "KEYNAME"; OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
lo = bpy.data.objects["LO_" + KEY]; ext = json.load(open(OUT + "/ext_faces.json"))
bm = bmesh.new(); bm.from_mesh(lo.data); bm.faces.ensure_lookup_table()
bx = bmesh.new()
for i in ext: bx.faces.new([bx.verts.new(v.co) for v in bm.faces[i].verts])
EXT = BVHTree.FromBMesh(bx)
# 방 높이(z=Z) 단면: x, y 격자에서 위/아래/앞/뒤/좌/우 외피까지 거리(가장 짧은 것)
for Z in ZS:
    print("== z", Z, " cols x", XS)
    for y in YS:
        row = []
        for x in XS:
            p = V((x, y, Z)); ds = []
            for d in ((1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)):
                h = EXT.ray_cast(p, V(d), 80.0); ds.append(h[3] if h[0] else 99)
            m = min(ds)
            row.append("  X " if m > 90 else "%4.1f" % m)
        print(" y%+5.1f " % y + " ".join(row))
