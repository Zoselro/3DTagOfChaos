import bpy, numpy as np
KEY = "KEYNAME"; o = bpy.data.objects["BLD_" + KEY]; me = o.data
LO_, HI_ = BOX
c = np.array([p.center for p in me.polygons]); a = np.array([p.area for p in me.polygons])
m = np.all((c >= LO_) & (c <= HI_), axis=1)
pts = c[m]; w = a[m]
cen = (pts * w[:, None]).sum(0) / w.sum()
cov = ((pts - cen) * w[:, None]).T @ (pts - cen) / w.sum()
ev, evec = np.linalg.eigh(cov); n = evec[:, 0]
d = (pts - cen) @ n
r = np.linalg.norm((pts - cen) - np.outer(d, n), axis=1)
print(KEY, "faces", m.sum(), "centroid", cen.round(2), "normal", n.round(3), "eig", ev.round(3), "plane dist p5/p95", np.percentile(d, [5, 95]).round(2), "radius p95", np.percentile(r, 95).round(2))
for it in range(5):
    d = (c - cen) @ n; r = np.linalg.norm((c - cen) - np.outer(d, n), axis=1)
    mm = (np.abs(d) < 0.3) & (r < RMAX)
    pts = c[mm]; w = a[mm]; cen = (pts * w[:, None]).sum(0) / w.sum()
    cov = ((pts - cen) * w[:, None]).T @ (pts - cen) / w.sum(); ev, evec = np.linalg.eigh(cov); n = evec[:, 0]
    print(" it", it, "faces", mm.sum(), "cen", cen.round(2), "n", n.round(3), "eig", ev.round(3), "rmax", np.percentile(r[mm], 98).round(2))
