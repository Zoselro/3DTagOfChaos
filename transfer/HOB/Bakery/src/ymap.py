import bpy, bmesh
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
KEY = "KEYNAME"; o = bpy.data.objects["BLD_" + KEY]
bm = bmesh.new(); bm.from_mesh(o.data); B = BVHTree.FromBMesh(bm)
X0, X1, Z0, Z1, ST = XR
print(KEY, "front y map (rows z top→bottom, cols x", X0, "..", X1, "step", ST, ")")
z = Z1
while z >= Z0:
    row = []; x = X0
    while x <= X1 + 1e-6:
        h = B.ray_cast(V((x, -30, z)), V((0, 1, 0)), 60)
        row.append(" .." if not h[0] else "%3d" % int(round(h[0].y * 10)))
        x += ST
    print("z%5.1f " % z + "".join(row)); z -= ST
