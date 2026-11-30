import bpy, bmesh, numpy as np, os, json
KEY = "KEYNAME"; OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
bld = bpy.data.objects["BLD_" + KEY]; me = bld.data
im = bpy.data.images.load(os.path.join(OUT, KEY + "_albedo.png")); W, H = im.size
px = np.array(im.pixels[:], dtype=np.float32).reshape(H, W, 4)
uv = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
res = []
for p in me.polygons:
    u = uv[list(p.loop_indices)].mean(0); c = px[min(H - 1, int(u[1] * H)), min(W - 1, int(u[0] * W)), :3]
    res.append((p.center.x, p.center.y, p.center.z, c[0], c[1], c[2]))
a = np.array(res); zmax = a[:, 2].max()
red = a[(a[:, 3] > 0.45) & (a[:, 4] < 0.2) & (a[:, 5] < 0.2) & (a[:, 2] > zmax - 3.0)]
yel = a[(a[:, 3] > 0.55) & (a[:, 4] > 0.38) & (a[:, 5] < 0.22) & (a[:, 2] < 4.5)]
print(KEY, "zmax %.2f" % zmax, "red-top", len(red), (red[:, :3].min(0).round(2).tolist(), red[:, :3].max(0).round(2).tolist()) if len(red) else "")
if len(yel):
    # 노란 면 덩어리(격자 1 m)
    cells = {}
    for r in yel: cells.setdefault((int(np.floor(r[0])), int(np.floor(r[1]))), []).append(r)
    print(" yellow", len(yel), "cells", sorted([(k, len(v), round(max(x[2] for x in v), 2)) for k, v in cells.items() if len(v) > 15]))
np.save(OUT + "/facecol.npy", a)
