import bpy, numpy as np
o = bpy.data.objects["BLD_KEYNAME"]; me = o.data
v = np.array([x.co for x in me.vertices])
top = v[v[:, 2] > ZMIN]
cx, cy = (top[:, 0].min() + top[:, 0].max()) / 2, (top[:, 1].min() + top[:, 1].max()) / 2
print("center", round(cx, 2), round(cy, 2), "zmax", round(v[:, 2].max(), 2))
for z in np.arange(ZMIN, v[:, 2].max(), 0.25):
    s = top[(top[:, 2] >= z) & (top[:, 2] < z + 0.25)]
    if len(s) == 0: continue
    r = np.hypot(s[:, 0] - cx, s[:, 1] - cy)
    print("z%5.2f r95 %.2f rmax %.2f n %d" % (z, np.percentile(r, 95), r.max(), len(s)))
