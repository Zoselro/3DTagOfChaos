# K2: 줄인 건물(LO)에 칠해진 문 모양대로 출입구를 뚫고(원본 문틀은 그대로 = 문틀 겹침 없음), 방(상자 여러 개를 합친 안쪽 껍데기) + 통로 안벽 + 다락·계단·난간.
# 방 상자: room.json(문 뒤 큰 방) + cfg "boxes"(통로·높은 칸 등). 다락은 cfg "loft_box"(기본 0) 안에서, 계단 위 머리 높이는 방 천장 높이로 확인.
# 결과: BLD_<KEY>(외관) + INT_<KEY>(내부, HOBHQ_* 재질) + build.json → out/<KEY>/bld.blend
import bpy, bmesh, json, os, math, sys
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
exec(CFG)
KEY = "KEYNAME"; c = K[KEY]; f = c["f"]
OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
R = json.load(open(OUT + "/room.json"))["room"]
sc = bpy.data.scenes.get("BK_" + KEY) or bpy.data.scenes.new("BK_" + KEY)
bpy.context.window.scene = sc
for o in list(bpy.data.objects):
    if o.name.split(".")[0] in ("BLD_" + KEY, "INT_" + KEY, "SHELL_" + KEY) or o.name.startswith(("MK_" + KEY, "CUBE_" + KEY)): bpy.data.objects.remove(o, do_unlink=True)
lo = bpy.data.objects.get("LO_" + KEY)
if lo is None:
    with bpy.data.libraries.load(os.path.join(OUT, "lo.blend")) as (src, dst): dst.objects = [n for n in src.objects if n.startswith("LO_")]
    lo = dst.objects[0]
if lo.name not in sc.collection.objects: sc.collection.objects.link(lo)
lo.hide_set(True); lo.hide_render = True
TH = c.get("theme", {})
MAT = dict(floor=TH.get("floor", "Plank"), wall=TH.get("wall", "Cream"), trim=TH.get("trim", "PlankDark"), ceil=TH.get("ceil", "Wood"), deck=TH.get("deck", "Plank"), rail=TH.get("rail", "PlankDark"))

# ---------------- 문 윤곽 P (x, z) ----------------
x0, x1, zb, zt = R["door"]; yl = R["leafy"]; INSET = 0.04
xa, xb = x0 + INSET, x1 - INSET; hw = (xb - xa) / 2; cx = (xa + xb) / 2
rise_a = min(0.36 * (xb - xa), (zt - INSET - zb) * 0.45); zs = zt - INSET - rise_a
P = [(xa, zb), (xa, zs)]
for k in range(1, 12):
    a = math.pi * (1 - k / 12); P.append((cx + hw * math.cos(a), zs + rise_a * math.sin(a)))
P += [(xb, zs), (xb, zb)]
def inside_P(x, z):
    n = len(P); ins = False; j = n - 1
    for i in range(n):
        (xi, zi), (xj, zj) = P[i], P[j]
        if (zi > z) != (zj > z) and x < (xj - xi) * (z - zi) / (zj - zi + 1e-12) + xi: ins = not ins
        j = i
    return ins
bm0 = bmesh.new(); bm0.from_mesh(lo.data); B0 = BVHTree.FromBMesh(bm0)
hits = []
for i in range(9):
    for k in range(9):
        x = xa + (xb - xa) * (i + 0.5) / 9; z = zb + (zt - zb) * (k + 0.5) / 9
        if not inside_P(x, z): continue
        h = B0.ray_cast(V((x, yl - 1.2, z)), V((0, 1, 0)), 2.4)
        if h[0] and abs(h[0].y - yl) < 0.45: hits.append(h[0].y)
yfront = min(hits) - 0.03 if hits else yl - 0.1
BOXES = [(list(R["lo"]), list(R["hi"]))] + [(list(b[0]), list(b[1])) for b in c.get("boxes", [])]
for b in BOXES: b[0][2] = zb                    # 모든 칸의 바닥 = 문턱 높이(한 층)
RX0, RY0, RZ0 = BOXES[0][0]; RX1, RY1, RZ1 = BOXES[0][1]
print("door P", [round(v, 2) for v in (xa, xb, zb, zs, zt)], "yfront %.2f" % yfront, "boxes", BOXES)
def ceil_at(x, y):
    zz = [b[1][2] for b in BOXES if b[0][0] - 1e-3 <= x <= b[1][0] + 1e-3 and b[0][1] - 1e-3 <= y <= b[1][1] + 1e-3]
    return max(zz) if zz else None

# ---------------- 외관 복사 + 자르기 ----------------
bld = lo.copy(); bld.data = lo.data.copy(); bld.name = "BLD_" + KEY; bld.data.name = "BLD_" + KEY; sc.collection.objects.link(bld)
bld.hide_set(False); bld.hide_render = False
bm = bmesh.new(); bm.from_mesh(bld.data)
def near(bmx, lo3, hi3):
    out = set()
    for fc in bmx.faces:
        vs = [v.co for v in fc.verts]
        if all(min(v[a] for v in vs) <= hi3[a] and max(v[a] for v in vs) >= lo3[a] for a in range(3)): out.add(fc)
    return out
def bisect(bmx, lo3, hi3, co, no):
    fs = near(bmx, lo3, hi3)
    if not fs: return
    es = set(e for fc in fs for e in fc.edges); vs = set(v for fc in fs for v in fc.verts)
    bmesh.ops.bisect_plane(bmx, geom=list(vs) + list(es) + list(fs), plane_co=V(co), plane_no=V(no), clear_inner=False, clear_outer=False)
def cut_P(bmx, ylo, yhi):
    dlo = (xa - 0.3, ylo, zb - 0.3); dhi = (xb + 0.3, yhi, zt + 0.3)
    for i in range(1, len(P)):
        (ax, az), (bx_, bz) = P[i - 1], P[i]
        d = V((bx_ - ax, 0, bz - az)).normalized(); bisect(bmx, dlo, dhi, (ax, 0, az), d.cross(V((0, 1, 0))))
    bisect(bmx, dlo, dhi, (0, 0, zb), (0, 0, 1))
cut_P(bm, yfront - 0.3, RY0 + 0.3)
bisect(bm, (xa - 0.3, yfront - 0.3, zb - 0.3), (xb + 0.3, RY0 + 0.3, zt + 0.3), (0, yfront, 0), (0, 1, 0))
E = 0.05
for (blo, bhi) in BOXES:
    rlo = (blo[0] - E, blo[1] - E, blo[2] - E); rhi = (bhi[0] + E, bhi[1] + E, bhi[2] + E)
    for a, val in ((0, rlo[0]), (0, rhi[0]), (1, rlo[1]), (1, rhi[1]), (2, rlo[2]), (2, rhi[2])):
        co = [0, 0, 0]; co[a] = val; no = [0, 0, 0]; no[a] = 1
        bisect(bm, rlo, rhi, co, no)
def in_boxes(p, e=E):
    return any(all(b[0][a] - e - 1e-4 <= p[a] <= b[1][a] + e + 1e-4 for a in range(3)) for b in BOXES)
dead = []
for fc in bm.faces:
    cc = fc.calc_center_median()
    if in_boxes(cc): dead.append(fc); continue
    if yfront + 1e-4 < cc.y < RY0 + 0.3 and zb - 1e-4 < cc.z and inside_P(cc.x, cc.z): dead.append(fc)
bmesh.ops.delete(bm, geom=dead, context="FACES")
loose = [v for v in bm.verts if not v.link_faces]; bmesh.ops.delete(bm, geom=loose, context="VERTS")
bm.to_mesh(bld.data); bm.free()
print("deleted faces", len(dead), "BLD tris", sum(len(p.vertices) - 2 for p in bld.data.polygons))

# ---------------- 방 껍데기: 상자들을 합쳐(EXACT) 안쪽을 보게 뒤집는다 ----------------
cubes = []
for i, (blo, bhi) in enumerate(BOXES):
    me = bpy.data.meshes.new("CUBE_%s_%d" % (KEY, i)); cb = bmesh.new(); bmesh.ops.create_cube(cb, size=1.0)
    for v in cb.verts: v.co = V(((v.co.x + 0.5) * (bhi[0] - blo[0]) + blo[0], (v.co.y + 0.5) * (bhi[1] - blo[1]) + blo[1], (v.co.z + 0.5) * (bhi[2] - blo[2]) + blo[2]))
    cb.to_mesh(me); cb.free(); o = bpy.data.objects.new(me.name, me); sc.collection.objects.link(o); cubes.append(o)
shell = cubes[0]; shell.name = "SHELL_" + KEY
for o in cubes[1:]:
    md = shell.modifiers.new("u", "BOOLEAN"); md.operation = "UNION"; md.object = o; md.solver = "EXACT"
    for x in sc.objects: x.select_set(x == shell)
    bpy.context.view_layer.objects.active = shell; bpy.ops.object.modifier_apply(modifier="u")
for o in cubes[1:]: bpy.data.objects.remove(o, do_unlink=True)
sb = bmesh.new(); sb.from_mesh(shell.data)
bmesh.ops.dissolve_limit(sb, angle_limit=0.01, verts=sb.verts[:], edges=sb.edges[:])
bmesh.ops.reverse_faces(sb, faces=sb.faces[:]); sb.normal_update()                  # 안쪽을 보게
# 정점 AO용 0.6 m 격자로 자르기 + 문 윤곽으로 앞벽 자르기
allx = [v.co.x for v in sb.verts]; ally = [v.co.y for v in sb.verts]; allz = [v.co.z for v in sb.verts]
BIG = ((min(allx) - 1, min(ally) - 1, min(allz) - 1), (max(allx) + 1, max(ally) + 1, max(allz) + 1))
for a, (lo_, hi_) in enumerate(((min(allx), max(allx)), (min(ally), max(ally)), (min(allz), max(allz)))):
    n = int((hi_ - lo_) / 0.6)
    for k in range(1, n + 1):
        co = [0, 0, 0]; co[a] = lo_ + (hi_ - lo_) * k / (n + 1); no = [0, 0, 0]; no[a] = 1
        bisect(sb, BIG[0], BIG[1], co, no)
cut_P(sb, RY0 - 0.05, RY0 + 0.05); sb.normal_update()
dead = [fc for fc in sb.faces if abs(fc.calc_center_median().y - RY0) < 0.02 and fc.normal.y > 0.9 and inside_P(fc.calc_center_median().x, fc.calc_center_median().z) and fc.calc_center_median().z > zb]
bmesh.ops.delete(sb, geom=dead, context="FACES")
mats = []
def mi(name):
    if name not in mats: mats.append(name)
    return mats.index(name)
for fc in sb.faces:
    n = fc.normal
    fc.material_index = mi(MAT["floor"] if n.z > 0.7 else MAT["ceil"] if n.z < -0.7 else MAT["wall"])
# 통로 안벽 + 통로 바닥(같은 메시에 붙임)
PART = sb.faces.layers.int.new("part"); CUR = [0]          # 0 껍데기 · 1 장식 · 2 다락 바닥 · 3 계단 · 4 난간
def quad(bmx, pts, m):
    vs = [bmx.verts.new(V(p)) for p in pts]; fc = bmx.faces.new(vs); fc.material_index = mi(m); fc[PART] = CUR[0]; return fc
for i in range(1, len(P)):
    (ax, az), (bx_, bz) = P[i - 1], P[i]
    quad(sb, [(ax, RY0, az), (bx_, RY0, bz), (bx_, yfront, bz), (ax, yfront, az)], MAT["wall"])
quad(sb, [(xb, yfront, zb), (xb, RY0, zb), (xa, RY0, zb), (xa, yfront, zb)], MAT["floor"])
ib = sb
# ---------------- 장식·다락(같은 bmesh에 상자로) ----------------
def boxm(lo3, hi3, m, skip=()):
    (a0, b0, c0), (a1, b1, c1) = lo3, hi3
    F = {"-z": [(a0, b0, c0), (a0, b1, c0), (a1, b1, c0), (a1, b0, c0)], "+z": [(a0, b0, c1), (a1, b0, c1), (a1, b1, c1), (a0, b1, c1)],
         "-y": [(a0, b0, c0), (a1, b0, c0), (a1, b0, c1), (a0, b0, c1)], "+y": [(a0, b1, c0), (a0, b1, c1), (a1, b1, c1), (a1, b1, c0)],
         "-x": [(a0, b0, c0), (a0, b0, c1), (a0, b1, c1), (a0, b1, c0)], "+x": [(a1, b0, c0), (a1, b1, c0), (a1, b1, c1), (a1, b0, c1)]}
    for k, pts in F.items():
        if k not in skip: quad(ib, pts, m)
CUR[0] = 1
# 천장 들보: 칸마다, 그 자리 천장이 그 칸 천장과 같을 때만(더 높은 칸 아래에 떠 있지 않게)
for bi, (blo, bhi) in enumerate(BOXES):
    W_ = bhi[0] - blo[0]; nb = max(1, int(W_ / 1.6))
    if W_ < 2.0 or bhi[1] - blo[1] < 2.0: continue
    for k in range(1, nb):
        x = blo[0] + W_ * k / nb
        ys = [y for y in [blo[1] + 0.05 + (bhi[1] - blo[1] - 0.1) * t / 20 for t in range(21)] if abs(ceil_at(x, y) - bhi[2]) < 1e-3]
        if len(ys) < 2: continue
        boxm((x - 0.11, min(ys), bhi[2] - 0.26), (x + 0.11, max(ys), bhi[2] - 0.005), MAT["trim"], skip=("+z",))
loft = None; sw = c.get("stair_w", 1.15)
OPEN = 1.4   # 계단 옆 난간을 발치에서 이만큼 비운다(발치가 앞벽·옆벽에 붙어 있어 옆에서 올라서야 한다)
def rail_line(p0, p1, z0, z1):
    p0 = V(p0); p1 = V(p1); Lr = (p1 - p0).length
    if Lr < 0.2: return
    n = max(1, int(Lr / 0.9)); d = (p1 - p0).normalized()
    for k in range(n + 1):
        qq = p0 + d * (Lr * k / n); zz = z0 + (z1 - z0) * k / n
        boxm((qq.x - 0.045, qq.y - 0.045, zz), (qq.x + 0.045, qq.y + 0.045, zz + 0.95), MAT["rail"])
    beam(V((p0.x, p0.y, z0 + 0.94)), V((p1.x, p1.y, z1 + 0.94)), 0.085, 0.07, MAT["rail"])   # 손잡이: 기울어진 막대 하나
def beam(a, b, w, h, m):
    d = (b - a); L_ = d.length
    if L_ < 1e-4: return
    fwd = d.normalized(); side = fwd.cross(V((0, 0, 1)))
    side = side.normalized() if side.length > 1e-4 else V((1, 0, 0)); up = side.cross(fwd).normalized()
    cs = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    r0 = [a + side * (sx * w / 2) + up * (sz * h / 2) for sx, sz in cs]; r1 = [b + side * (sx * w / 2) + up * (sz * h / 2) for sx, sz in cs]
    for i in range(4):
        j = (i + 1) % 4; quad(ib, [r0[i], r0[j], r1[j], r1[i]], m)
    quad(ib, r0[::-1], m); quad(ib, r1, m)
HEAD = 2.35
lb = c.get("loft_box", 0); LLO, LHI = BOXES[lb]
LX0, LY0 = LLO[0], LLO[1]; LX1, LY1, LZ1 = LHI
LW, LD, LH = LX1 - LX0, LY1 - LY0, LZ1 - zb
KM = c.get("keep_margin", 0.25)
# keep = [(xa - KM, RY0 - 0.1, xb + KM, RY0 + 1.7)] + [tuple(k) for k in c.get("keep", [])]
keep = [(xa - KM, RY0 - 0.1, xb + KM, RY0 + 1.7 * c.get("bscale", 1.0))] + [tuple(k) for k in c.get("keep", [])]   # B안: 술래가 문으로 들어오는 길도 같은 배율   # 문으로 들어오는 길(+ 칸 사이 통로)
def rect_hit(r, lst): return any(r[0] < b[2] and r[2] > b[0] and r[1] < b[3] and r[3] > b[1] for b in lst)
def stair_ok(s0, sdir, sside, run, rise):
    for t in [i / 12 for i in range(13)]:
        for u in (0.1, sw - 0.1):
            p = s0 + sdir * (run * t) + sside * u; cz = ceil_at(p.x, p.y)
            if cz is None or cz < zb + rise * t + HEAD: return False
    return True
if LH >= 4.9 and not c.get("no_loft"):
    zd = zb + c.get("deck_h", max(2.5, min(3.0, LH - 2.45))); rise = zd - zb
    MAXT = math.tan(math.radians(41)); GOODT = math.tan(math.radians(33))
    opts = []
    for side in (-1, 1):
        for mode in ("X", "Y"):
            # for dsz in [2.6, 2.3, 2.0, 1.8, 1.6]:
            for dsz in [d * c.get("loft_scale", 1.0) for d in (2.6, 2.3, 2.0, 1.8, 1.6)]:   # B안: 넓어진 방에 맞춰 다락도 넓게
                if mode == "X":                           # 옆벽 다락(폭 dsz) + 뒷벽 따라 계단
                    if dsz > LW - 1.6: continue
                    edge = LX0 + dsz if side < 0 else LX1 - dsz
                    deck = (LX0, LY0, edge, LY1) if side < 0 else (edge, LY0, LX1, LY1)
                    for run in [rise / GOODT, (rise / GOODT + rise / MAXT) / 2, rise / MAXT]:
                        s0 = V((edge - side * run, LY1 - sw - 0.01, zb)); sdir = V((side, 0, 0)); sside = V((0, 1, 0))
                        st = (min(s0.x, edge), LY1 - sw, max(s0.x, edge), LY1)
                        if rect_hit(deck, keep) and zd - 0.18 < max(zt, 3.95) or rect_hit(st, keep): continue
                        if not stair_ok(s0, sdir, sside, run, rise): continue
                        opts.append((dsz * LD - 0.5 * run, mode, side, dsz, run)); break
                else:                                     # 뒤쪽 다락(깊이 dsz) + 옆벽 따라 계단
                    if dsz > LD - 1.6: continue
                    edge = LY1 - dsz; deck = (LX0, edge, LX1, LY1)
                    for run in [rise / GOODT, (rise / GOODT + rise / MAXT) / 2, rise / MAXT]:
                        sx = LX0 + 0.01 if side < 0 else LX1 - sw - 0.01
                        s0 = V((sx, edge - run, zb)); sdir = V((0, 1, 0)); sside = V((1, 0, 0))
                        st = (sx, edge - run, sx + sw, edge)
                        if (rect_hit(deck, keep) and zd - 0.18 < max(zt, 3.95)) or rect_hit(st, keep): continue
                        if s0.y < RY0 - 0.01 and ceil_at(s0.x + 0.5, s0.y) is None: continue
                        if not stair_ok(s0, sdir, sside, run, rise): continue
                        opts.append((dsz * LW - 0.5 * run, mode, side, dsz, run)); break
    if opts:
        _, mode, side, dsz, run = max(opts)
        nst = max(8, int(round(rise / 0.22))); tr = run / nst
        if mode == "X":
            edge = LX0 + dsz if side < 0 else LX1 - dsz
            dlo3 = (LX0 + 0.01, LY0 + 0.01, zd - 0.18) if side < 0 else (edge, LY0 + 0.01, zd - 0.18)
            dhi3 = (edge, LY1 - 0.01, zd) if side < 0 else (LX1 - 0.01, LY1 - 0.01, zd)
            s0 = V((edge - side * run, LY1 - sw - 0.01, zb)); sdir = V((side, 0, 0)); sside = V((0, 1, 0))
            for y in (LY0 + 0.3, (LY0 + LY1 - sw) / 2, LY1 - sw - 0.3):
                boxm((edge - 0.11 - side * 0.16, y - 0.11, zb), (edge + 0.11 - side * 0.16, y + 0.11, zd - 0.18), MAT["trim"])
            CUR[0] = 2; boxm(dlo3, dhi3, MAT["deck"]); CUR[0] = 4
            rail_line((edge - side * 0.05, LY0 + 0.1, 0), (edge - side * 0.05, LY1 - sw - 0.15, 0), zd, zd)
            # rail_line((s0.x + side * 0.1, LY1 - sw - 0.05, 0), (edge, LY1 - sw - 0.05, 0), zb + rise / nst, zd)   # 계단 발치까지 막아 벽에 붙은 발치로 올라설 길이 없었다
            rail_line((s0.x + side * OPEN, LY1 - sw - 0.05, 0), (edge, LY1 - sw - 0.05, 0), zb + rise * OPEN / run, zd)   # 아래 OPEN m는 옆에서 올라서게 비운다
        else:
            edge = LY1 - dsz
            dlo3 = (LX0 + 0.01, edge, zd - 0.18); dhi3 = (LX1 - 0.01, LY1 - 0.01, zd)
            sx = LX0 + 0.01 if side < 0 else LX1 - sw - 0.01
            s0 = V((sx, edge - run, zb)); sdir = V((0, 1, 0)); sside = V((1, 0, 0))
            for x in (LX0 + 0.3, (LX0 + LX1) / 2, LX1 - 0.3):
                if (side < 0 and x < LX0 + sw + 0.2) or (side > 0 and x > LX1 - sw - 0.2): continue
                boxm((x - 0.11, edge + 0.05, zb), (x + 0.11, edge + 0.27, zd - 0.18), MAT["trim"])
            CUR[0] = 2; boxm(dlo3, dhi3, MAT["deck"]); CUR[0] = 4
            ra, rb_ = (LX0 + sw + 0.15, LX1 - 0.1) if side < 0 else (LX0 + 0.1, LX1 - sw - 0.15)
            rail_line((ra, edge + 0.05, 0), (rb_, edge + 0.05, 0), zd, zd)
            rx = LX0 + sw + 0.05 if side < 0 else LX1 - sw - 0.05
            # rail_line((rx, s0.y + 0.1, 0), (rx, edge, 0), zb + rise / nst, zd)
            rail_line((rx, s0.y + OPEN, 0), (rx, edge, 0), zb + rise * OPEN / run, zd)
        CUR[0] = 3
        for k in range(nst):
            a0 = s0 + sdir * (tr * k); h = rise * (k + 1) / nst; p1 = a0 + sdir * tr + sside * sw
            boxm((min(a0.x, p1.x), min(a0.y, p1.y), zb), (max(a0.x, p1.x), max(a0.y, p1.y), zb + h), MAT["deck"], skip=("-z",))
        loft = dict(zd=zd, deck_lo=list(dlo3), deck_hi=list(dhi3), stair_start=[s0.x, s0.y], stair_dir=list(sdir), stair_side=list(sside), run=run, width=sw,
                    mode=mode, side=side, along_x=(mode == "X"), slope=round(math.degrees(math.atan(rise / run)), 1), box=lb)
        print("loft", {k: (round(v, 2) if isinstance(v, float) else v) for k, v in loft.items()})
    else:
        print("loft: no layout fits", round(LW, 2), round(LD, 2), round(LH, 2))
me = bpy.data.meshes.new("INT_" + KEY); ib.to_mesh(me); ib.free()
bpy.data.objects.remove(shell, do_unlink=True)
for n in mats:
    m = bpy.data.materials.get("HOBHQ_" + n) or bpy.data.materials.new("HOBHQ_" + n); me.materials.append(m)
intr = bpy.data.objects.new("INT_" + KEY, me); sc.collection.objects.link(intr)
# 정점 AO(광선): 방 모서리·다락 아래 어둡게
sys.path.insert(0, r"F:\3DTagOfChaos\베이커리 맵\_work\hobsrc")
from hq_ao import vertex_ao
aom = vertex_ao(intr, dist=1.2, rays=20, strength=0.75, sky=0.15)
# ---------------- 재료 꽂는 자리(문 들어오는 길 끝, 다락·계단 피함) ----------------
cands = []
for i in range(25):
    for j in range(25):
        x = RX0 + 1.3 + (RX1 - RX0 - 2.6) * i / 24; y = RY0 + 1.6 + (RY1 - RY0 - 2.6) * j / 24
        r = (x - 1.0, y - 1.0, x + 1.0, y + 1.0)
        bad = []
        if loft:
            dl, dh = loft["deck_lo"], loft["deck_hi"]; bad.append((dl[0], dl[1], dh[0], dh[1]))
            s0_, sd_, ss_ = V(loft["stair_start"] + [0]), V(loft["stair_dir"]), V(loft["stair_side"]); e_ = s0_ + sd_ * loft["run"] + ss_ * sw
            bad.append((min(s0_.x, e_.x) - 0.6, min(s0_.y, e_.y) - 0.6, max(s0_.x, e_.x) + 0.6, max(s0_.y, e_.y) + 0.6))
        if rect_hit(r, bad): continue
        cands.append(((x - cx) ** 2 * 0.6 + (y - (RY0 + RY1) / 2) ** 2, x, y))
_, fx, fy = min(cands) if cands else (0, (RX0 + RX1) / 2, (RY0 + RY1) / 2)
info = dict(door=dict(xa=xa, xb=xb, zb=zb, zs=zs, zt=zt, yfront=yfront), room=dict(lo=[RX0, RY0, zb], hi=[RX1, RY1, RZ1]), boxes=BOXES, loft=loft, socket=[fx, fy, zb], P=P)
json.dump(info, open(OUT + "/build.json", "w"), indent=1)
print("INT tris", sum(len(p.vertices) - 2 for p in me.polygons), "mats", mats, "ao %.2f" % aom, "socket", round(fx, 2), round(fy, 2))
bpy.data.libraries.write(os.path.join(OUT, "bld.blend"), {bld, intr}, fake_user=True, compress=True)
bm0.free()
