import bpy, numpy as np, os
OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", "KEYNAME")
for n in ("albedo", "normal", "rough", "metal"):
    im = bpy.data.images.load(os.path.join(OUT, "KEYNAME_" + n + ".png"), check_existing=True); im.reload()
    a = np.array(im.pixels[:]).reshape(-1, 4)[:, :3]
    print(n, im.size[:], "mean", a.mean(0).round(3), "black frac %.3f" % (a.sum(1) < 0.02).mean())
sc = bpy.data.scenes["BK_KEYNAME"]; print([o.name for o in sc.objects], sc.world.name if sc.world else None)
