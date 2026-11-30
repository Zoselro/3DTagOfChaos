# K2 분석: 앞·뒤·좌·우·위 다섯 방향 외곽 깊이 지도(가장 바깥 면)로 문 뒤 가장 큰 방 상자(외곽에서 MARGIN 안쪽)를 찾는다
import bpy, json, os, math
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
exec(CFG)
KEY = "KEYNAME"; c = K[KEY]; f = c["f"]; MARGIN = 0.4; G = 0.2
OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
lo = bpy.data.objects["LO_" + KEY]
import bmesh
_bm = bmesh.new(); _bm.from_mesh(lo.data); B = BVHTree.FromBMesh(_bm); _bm.free()
dim = lo.dimensions; X = dim.x / 2 + 1; Y = dim.y / 2 + 1; H = dim.z + 1
def rng(a, b): n = int(round((b - a) / G)); return [a + G * i for i in range(n + 1)]
xs = rng(-X, X); ys = rng(-Y, Y); zs = rng(0, H)
def cast(o, d):
    h = B.ray_cast(V(o), V(d), 200.0); return h[0]
yF = {}; yB = {}; xL = {}; xR = {}; zT = {}
for i, x in enumerate(xs):
    for k, z in enumerate(zs):
        p = cast((x, -Y - 1, z), (0, 1, 0)); yF[i, k] = p.y if p else None
        p = cast((x, Y + 1, z), (0, -1, 0)); yB[i, k] = p.y if p else None
for j, y in enumerate(ys):
    for k, z in enumerate(zs):
        p = cast((-X - 1, y, z), (1, 0, 0)); xL[j, k] = p.x if p else None
        p = cast((X + 1, y, z), (-1, 0, 0)); xR[j, k] = p.x if p else None
for i, x in enumerate(xs):
    for j, y in enumerate(ys):
        p = cast((x, y, H + 1), (0, 0, -1)); zT[i, j] = p.z if p else None
def idx(arr, a, b): return [i for i, v in enumerate(arr) if a - 1e-6 <= v <= b + 1e-6]
def ok(lo_, hi_):
    I = idx(xs, lo_[0], hi_[0]); J = idx(ys, lo_[1], hi_[1]); Kz = idx(zs, lo_[2], hi_[2])
    if not I or not J or not Kz: return False
    for i in I:
        for k in Kz:
            a, b = yF[i, k], yB[i, k]
            if a is None or b is None or a > lo_[1] - MARGIN or b < hi_[1] + MARGIN: return False
    for j in J:
        for k in Kz:
            a, b = xL[j, k], xR[j, k]
            if a is None or b is None or a > lo_[0] - MARGIN or b < hi_[0] + MARGIN: return False
    for i in I:
        for j in J:
            t = zT[i, j]
            if t is None or t < hi_[2] + MARGIN: return False
    return True
x0, x1, zb, zt = [v * f for v in c["door"]]; yl = c["leafy"] * f; dcx = (x0 + x1) / 2
def grow(lo_, hi_, moves):
    changed = True
    while changed:
        changed = False
        for ax, s in moves:
            tl, th = list(lo_), list(hi_)
            if s > 0: th[ax] += G
            else: tl[ax] -= G
            if ok(tl, th): lo_, hi_ = tl, th; changed = True
    return lo_, hi_
best = None
for y0 in [yl + MARGIN + G * k for k in range(0, 8)]:
    lo_ = [dcx - 0.8, y0, zb]; hi_ = [dcx + 0.8, y0 + 1.0, zb + SEEDH]
    if not ok(lo_, hi_): continue
    l2, h2 = grow(lo_, hi_, [(1, 1), (0, -1), (0, 1), (2, 1)])
    vol = (h2[0] - l2[0]) * (h2[1] - l2[1]) * min(h2[2] - l2[2], 6.5)
    if best is None or vol > best[0]: best = (vol, l2, h2)
if best is None: print(KEY, "NO ROOM")   # (raise SystemExit는 Blender를 통째로 끈다)
else:
    _, lo_, hi_ = best
    # 다락용: 같은 바닥 면적에서 키가 5.6 m 이상 되는 가장 넓은 부분 상자
    tall = None
    if hi_[2] - zb < 5.6:
        for xa in idx(xs, lo_[0], hi_[0]):
            pass
    room = dict(lo=[round(v, 2) for v in lo_], hi=[round(v, 2) for v in hi_], door=[round(x0, 2), round(x1, 2), round(zb, 2), round(zt, 2)], leafy=round(yl, 2))
    print(KEY, "room", room, "size", [round(hi_[i] - lo_[i], 2) for i in range(3)])
    # 단면 지도: 방 높이에서 앞·뒤 외곽 y (방 안 x 범위)
    json.dump(dict(room=room, xs=xs, zs=zs, ys=ys, yF={"%d,%d" % k: v for k, v in yF.items()}, yB={"%d,%d" % k: v for k, v in yB.items()}, zT={"%d,%d" % k: v for k, v in zT.items()}), open(OUT + "/room_tall.json", "w"))
