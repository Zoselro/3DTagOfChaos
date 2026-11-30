import bpy, bmesh, mathutils, json, math
from mathutils.bvhtree import BVHTree
V = mathutils.Vector
sc = bpy.data.scenes["BK_Inspect"]
meshes = sorted([o for o in sc.objects if o.type == 'MESH'], key=lambda o: o.location.x)
names = ["과일 창고", "딸기잼 공장", "밀공장", "사과 공방", "아몬드 공장", "오렌지 공방", "초콜릿 공장"]
out = {}
for i, o in enumerate(meshes):
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
    pts = [v.co for v in bm.verts]
    mn = V((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = V((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    s = 14.0 / (mx.x - mn.x); cx = (mn.x + mx.x) / 2; cy = (mn.y + mx.y) / 2
    for v in bm.verts: v.co = V(((v.co.x - cx) * s, (v.co.y - cy) * s, (v.co.z - mn.z) * s))
    bvh = BVHTree.FromBMesh(bm); bm.free()
    W, D, H = 14.0, (mx.y - mn.y) * s, (mx.z - mn.z) * s
    def hit(p, d):
        r = bvh.ray_cast(p, d); return r[0]
    def ztop(x, y):
        h = hit(V((x, y, H + 5)), V((0, 0, -1))); return h.z if h else 0.0
    def yfront(x, z):
        h = hit(V((x, -D, z)), V((0, 1, 0))); return h.y if h else 99
    def yback(x, z):
        h = hit(V((x, D, z)), V((0, -1, 0))); return h.y if h else -99
    def xleft(y, z):
        h = hit(V((-W, y, z)), V((1, 0, 0))); return h.x if h else 99
    def xright(y, z):
        h = hit(V((W, y, z)), V((-1, 0, 0))); return h.x if h else -99
    # floor level: ground under centre
    floor = hit(V((0, 0, H + 5)), V((0, 0, -1)))
    best = []
    m = 0.45
    for hroom in (5.6, 4.2, 3.2):
        cand = None
        for hx in [x * 0.5 for x in range(10, 3, -1)]:
            for hy in [y * 0.5 for y in range(int(D) // 1, 3, -1)]:
                for ox in (-1.5, -1.0, -0.5, 0, 0.5, 1.0, 1.5):
                    for oy in (-1.0, -0.5, 0, 0.5, 1.0, 1.5):
                        ok = True
                        x0, x1, y0, y1, z0, z1 = ox - hx, ox + hx, oy - hy, oy + hy, 0.4, 0.4 + hroom
                        for xs in [x0 + (x1 - x0) * t / 6 for t in range(7)]:
                            for ys in [y0 + (y1 - y0) * t / 6 for t in range(7)]:
                                if ztop(xs, ys) < z1 + m: ok = False; break
                            if not ok: break
                        if not ok: continue
                        for zs in [z0 + 0.3, (z0 + z1) / 2, z1 - 0.1]:
                            for xs in [x0 + (x1 - x0) * t / 6 for t in range(7)]:
                                if yfront(xs, zs) > y0 - m or yback(xs, zs) < y1 + m: ok = False; break
                            if not ok: break
                            for ys in [y0 + (y1 - y0) * t / 6 for t in range(7)]:
                                if xleft(ys, zs) > x0 - m or xright(ys, zs) < x1 + m: ok = False; break
                            if not ok: break
                        if ok:
                            area = 4 * hx * hy
                            if cand is None or area > cand[0]: cand = (area, ox, oy, hx, hy)
        best.append((hroom, cand))
    out[names[i]] = dict(D=round(D, 1), H=round(H, 1), rooms=best)
    print("==", names[i], "W 14 D %.1f H %.1f" % (D, H))
    for hroom, c in best: print("   room h %.1f:" % hroom, "none" if c is None else "area %.0f m2 centre (%.1f, %.1f) size %.1f x %.1f" % (c[0], c[1], c[2], 2 * c[3], 2 * c[4]))
json.dump(out, open(r"F:\3DTagOfChaos\베이커리 맵\_work\_preview\envelope.json", "w"), ensure_ascii=False)
