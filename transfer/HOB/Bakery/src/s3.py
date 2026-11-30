# K3: 내보내기 — 외관(BLD) + 내부(INT) + 움직이는 부품(ANIM_*) + 충돌체(COL_*) + 표시점(MK_/LIGHT_/PROP_/WHEAT_) → Unity 폴더의 <이름>.fbx
#      텍스처: albedo·normal 복사, ms(R 금속, A 매끄러움 = 1 − 거칠기) 만들기. 소품 배치표는 <이름>.json.
import bpy, bmesh, json, os, math, shutil
import numpy as np
from mathutils import Vector as V, Matrix
exec(CFG)
KEY = "KEYNAME"; c = K[KEY]; NAME = c["unity"]
WORK = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
DST = os.path.join(r"F:\3DTagOfChaos\TagOfChaos\Assets\09. Environment\HeavenOfBakery\Bakery", NAME); os.makedirs(DST, exist_ok=True)
info = json.load(open(WORK + "/build.json"))
sc = bpy.data.scenes["BK_" + KEY]; bpy.context.window.scene = sc
bld = sc.objects["BLD_" + KEY]; intr = sc.objects["INT_" + KEY]
for o in list(sc.objects):
    if o.name.startswith(("COL_", "MKX_", "EXP_")): bpy.data.objects.remove(o, do_unlink=True)
# ---- 텍스처 ----
shutil.copyfile(os.path.join(WORK, KEY + "_albedo.png"), os.path.join(DST, NAME + "_albedo.png"))
shutil.copyfile(os.path.join(WORK, KEY + "_normal.png"), os.path.join(DST, NAME + "_normal.png"))
rough = bpy.data.images.load(os.path.join(WORK, KEY + "_rough.png")); metal = bpy.data.images.load(os.path.join(WORK, KEY + "_metal.png"))
w, h = rough.size
r = np.array(rough.pixels[:], dtype=np.float32).reshape(-1, 4); m = np.array(metal.pixels[:], dtype=np.float32).reshape(-1, 4)
ms = np.zeros_like(r); ms[:, 0] = m[:, 0]; ms[:, 1] = m[:, 0]; ms[:, 2] = m[:, 0]; ms[:, 3] = 1.0 - r[:, 0]
im = bpy.data.images.new(NAME + "_ms", w, h, alpha=True); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "STRAIGHT"
im.pixels.foreach_set(ms.ravel()); im.filepath_raw = os.path.join(DST, NAME + "_ms.png"); im.file_format = "PNG"; im.save()
for x in (rough, metal, im): bpy.data.images.remove(x)
# ---- 재질 이름(Unity가 이름으로 다시 잇는다) ----
bld.data.materials[0].name = NAME + "_Ext"
# ---- 충돌체 ----
def dup(o, name):
    d = o.copy(); d.data = o.data.copy(); d.name = name; d.data.name = name; sc.collection.objects.link(d); return d
D = info["door"]; RL, RH = info["room"]["lo"], info["room"]["hi"]; P = [tuple(p) for p in info["P"]]
def inside_P(x, z):
    n = len(P); ins = False; j = n - 1
    for i in range(n):
        (xi, zi), (xj, zj) = P[i], P[j]
        if (zi > z) != (zj > z) and x < (xj - xi) * (z - zi) / (zj - zi + 1e-12) + xi: ins = not ins
        j = i
    return ins
shell = dup(bld, "COL_" + NAME + "_Shell")
md = shell.modifiers.new("d", "DECIMATE"); md.ratio = 14000 / max(1, len(shell.data.polygons)); md.use_collapse_triangulate = True
for o in sc.objects: o.select_set(o == shell)
bpy.context.view_layer.objects.active = shell; bpy.ops.object.modifier_apply(modifier="d")
bm = bmesh.new(); bm.from_mesh(shell.data)
# 줄이면서 문 통로로 삐져나온 면(쿠키 캡슐이 걸림)은 지운다: 통로 상자(앞 0.6 m ~ 방 앞벽) 안을 가로지르는 면
dead = []
for fc in bm.faces:
    for p in [fc.calc_center_median()] + [(fc.verts[i].co + fc.verts[(i + 1) % len(fc.verts)].co) / 2 for i in range(len(fc.verts))]:
        if D["yfront"] - 0.6 < p.y < RL[1] + 0.05 and D["zb"] + 0.02 < p.z < D["zt"] - 0.05 and D["xa"] + 0.05 < p.x < D["xb"] - 0.05 and inside_P(p.x, p.z):
            dead.append(fc); break
bmesh.ops.delete(bm, geom=dead, context="FACES"); bm.to_mesh(shell.data); bm.free()
shell.data.materials.clear()
# 방 충돌: 내부 껍데기(벽·바닥·천장·통로, part 0) + 다락 바닥(part 2) + 계단 대신 보이지 않는 경사판 + 난간 상자
cb = bmesh.new(); cb.from_mesh(intr.data)
pl = cb.faces.layers.int.get("part")
bmesh.ops.delete(cb, geom=[fc for fc in cb.faces if pl is not None and fc[pl] not in (0, 2)], context="FACES")
for e in list(cb.edges):
    if not e.link_faces: cb.edges.remove(e)
for v in [v for v in cb.verts if not v.link_faces]: cb.verts.remove(v)
def q(pts):
    cb.faces.new([cb.verts.new(V(p)) for p in pts])
def box(lo3, hi3):
    (a0, b0, c0), (a1, b1, c1) = lo3, hi3
    for pts in ([(a0, b0, c0), (a0, b1, c0), (a1, b1, c0), (a1, b0, c0)], [(a0, b0, c1), (a1, b0, c1), (a1, b1, c1), (a0, b1, c1)],
                [(a0, b0, c0), (a1, b0, c0), (a1, b0, c1), (a0, b0, c1)], [(a0, b1, c0), (a0, b1, c1), (a1, b1, c1), (a1, b1, c0)],
                [(a0, b0, c0), (a0, b0, c1), (a0, b1, c1), (a0, b1, c0)], [(a1, b0, c0), (a1, b1, c0), (a1, b1, c1), (a1, b0, c1)]): q(pts)
L = info["loft"]
if L:
    box(tuple(L["deck_lo"]), tuple(L["deck_hi"]))
    s0 = V((L["stair_start"][0], L["stair_start"][1], RL[2])); sd = V(L["stair_dir"]); ss = V(L["stair_side"]); run = L["run"]; sw = L["width"]; zd = L["zd"]
    a = s0; b = s0 + ss * sw; c2 = s0 + sd * run + ss * sw + V((0, 0, zd - RL[2])); d2 = s0 + sd * run + V((0, 0, zd - RL[2]))
    pts = [a, b, c2, d2]
    nrm = (b - a).cross(d2 - a)
    q(pts if nrm.z > 0 else pts[::-1])                                                  # 경사판(위를 봄)
    # 계단 아래 열린 옆(난간 없는 곳)에서 올라서기: 옆면이 0.3~0.5 m 턱이라 쿠키 캡슐이 걸렸다 → 아래쪽 구간에 낮은 쐐기
    op_out = ss if (L["mode"] == "Y" and L["side"] < 0) else -ss                        # 열린 옆의 바깥 방향
    e0 = s0 + (ss * sw if (L["mode"] == "Y" and L["side"] < 0) else V((0, 0, 0)))      # 열린 옆 모서리의 발치
    # TW = 0.9; WW = 0.45 → 쐐기 옆 경사가 45~60°라 캡슐이 못 올랐다. 0.7 m 구간·폭 0.85 m(옆 경사 35° 이하)
    TW = 0.7; WW = 0.85; hT = (zd - RL[2]) * TW / run
    wa = e0; wb = e0 + sd * TW + V((0, 0, hT)); wc = e0 + sd * TW + op_out * WW; wd = e0 + op_out * WW
    wp = [wa, wb, wc, wd]; wn = (wb - wa).cross(wd - wa)
    q(wp if wn.z > 0 else wp[::-1])
    # 난간 충돌(얇은 상자): 다락 앞 가장자리(계단 머리 비움)·계단 바깥
    LB0, LB1 = info["boxes"][L.get("box", 0)]
    dl, dh = L["deck_lo"], L["deck_hi"]
    if L["mode"] == "X":
        ex_ = dh[0] if L["side"] < 0 else dl[0]
        box((ex_ - 0.05, LB0[1], zd), (ex_ + 0.05, LB1[1] - sw - 0.1, zd + 1.0))
        # box((min(s0.x, ex_), LB1[1] - sw - 0.1, RL[2]), (max(s0.x, ex_), LB1[1] - sw, zd + 1.0))      # 계단 바깥 난간(벽처럼) — 발치까지 막아 올라설 길이 없었다
        rs_ = s0.x + sd.x * 1.4                                                                       # 아래 1.4 m는 옆에서 올라서게 비운다(s2 OPEN)
        box((min(rs_, ex_), LB1[1] - sw - 0.1, RL[2]), (max(rs_, ex_), LB1[1] - sw, zd + 1.0))
    else:
        ey_ = dl[1]
        xa_, xb_ = (LB0[0] + sw + 0.1, LB1[0]) if L["side"] < 0 else (LB0[0], LB1[0] - sw - 0.1)
        box((xa_, ey_ - 0.05, zd), (xb_, ey_ + 0.05, zd + 1.0))
        rx = LB0[0] + sw if L["side"] < 0 else LB1[0] - sw - 0.1
        # box((rx, s0.y, RL[2]), (rx + 0.1, ey_, zd + 1.0))
        box((rx, s0.y + 1.4, RL[2]), (rx + 0.1, ey_, zd + 1.0))
# 문 앞 진입 경사: 외관의 문 앞 계단이 충돌체(줄인 껍데기)에서 빠져 문턱(땅 위 0.8~2.6 m)으로 못 올라갔다 —
# 계단 위를 덮는 보이지 않는 경사판(36° 이하) + 문턱부터 방 앞벽 안쪽까지 평판
from mathutils.bvhtree import BVHTree
_bm = bmesh.new(); _bm.from_mesh(bld.data); _bvh = BVHTree.FromBMesh(_bm); _bm.free()
cxd = (D["xa"] + D["xb"]) / 2; yf = D["yfront"]; zb = D["zb"]
def surf(y):
    best = None
    for dx in (-0.3, 0.0, 0.3):
        o = V((cxd + dx, y, zb + 0.15))
        # hit = _bvh.ray_cast(o, V((0, 0, -1)), zb + 3.0)
        hit = _bvh.ray_cast(o, V((0, 0, -1)), zb + 3.0 * c.get("bscale", 1.0))
        if hit[0] is not None and (best is None or hit[0].z > best): best = hit[0].z
    return best if best is not None else 0.0
# zg = min(0.0, surf(yf - 7.0))
zg = min(0.0, surf(yf - 7.0 * c.get("bscale", 1.0)))
Lr = max(0.6, (zb - zg) / math.tan(math.radians(36)))
y0 = yf - Lr
# while surf(y0) > zg + 0.12 and y0 > yf - 6.0: y0 -= 0.2
while surf(y0) > zg + 0.12 and y0 > yf - 6.0 * c.get("bscale", 1.0): y0 -= 0.2      # 경사 앞 끝은 땅(첫 계단 앞) — 계단 위에서 시작하면 턱이 남는다
z0r = max(zg, min(surf(y0), zb - 0.05)); Lr = yf - y0
xa_, xb_ = D["xa"] + 0.05, D["xb"] - 0.05
q([(xa_, y0, z0r), (xb_, y0, z0r), (xb_, yf, zb), (xa_, yf, zb)])                       # 진입 경사(위를 봄: 앞이 낮다)
q([(xa_, yf, zb), (xb_, yf, zb), (xb_, RL[1] + 0.4, zb), (xa_, RL[1] + 0.4, zb)])         # 문턱 평판
# 껍데기 충돌체의 문 앞 계단 면(경사판 위로 턱이 튀어나와 쿠키가 막혔다)은 경사판 구간에서 지운다
_sb = bmesh.new(); _sb.from_mesh(shell.data)
_dead = [fc for fc in _sb.faces if xa_ - 0.15 < fc.calc_center_median().x < xb_ + 0.15 and y0 - 0.15 < fc.calc_center_median().y < yf + 0.3 and fc.calc_center_median().z < zb + 0.35]
bmesh.ops.delete(_sb, geom=_dead, context="FACES"); _sb.to_mesh(shell.data); _sb.free()
print("[s3] entry ramp", NAME, "from y %.2f z %.2f to door y %.2f z %.2f (%.0f deg)" % (y0, z0r, yf, zb, math.degrees(math.atan2(zb - z0r, Lr))))
cmesh = bpy.data.meshes.new("COL_" + NAME + "_Room"); cb.to_mesh(cmesh); cb.free()
croom = bpy.data.objects.new("COL_" + NAME + "_Room", cmesh); sc.collection.objects.link(croom)
# ---- 표시점 ----
def mk(name, p, rot_z=0.0):
    e = bpy.data.objects.new(name, None); e.location = V(p); e.rotation_euler = (0, 0, rot_z); e.empty_display_size = 0.3; sc.collection.objects.link(e); return e
marks = [mk("MKX_Socket", info["socket"]), mk("MKX_RefX", (1, 0, 0)), mk("MKX_RefY", (0, 1, 0)), mk("MKX_RefZ", (0, 0, 1))]
RZ = RH[2]; cxr = (RL[0] + RH[0]) / 2; cyr = (RL[1] + RH[1]) / 2
lights = [((RL[0] + cxr) / 2, cyr, RL[2] + 2.3), ((RH[0] + cxr) / 2, cyr, RL[2] + 2.3)]
if L: lights.append(((L["deck_lo"][0] + L["deck_hi"][0]) / 2, (L["deck_lo"][1] + L["deck_hi"][1]) / 2, L["zd"] + 1.9))
for i, p in enumerate(lights): marks.append(mk("MKX_Light_%d" % i, p))
props = json.load(open(WORK + "/props.json")) if os.path.exists(WORK + "/props.json") else []
for i, pr in enumerate(props): marks.append(mk("MKX_Prop_%02d_%s" % (i, pr["p"]), pr["pos"], math.radians(pr.get("yaw", 0))))
extra = json.load(open(WORK + "/anim.json")) if os.path.exists(WORK + "/anim.json") else {}
for i, wp in enumerate(extra.get("wheat", [])): marks.append(mk("MKX_Wheat_%02d" % i, wp[:3], math.radians(wp[3] if len(wp) > 3 else 0)))
# ---- 내보내기 ----
anim = [o for o in sc.objects if o.name.startswith("ANIM_" + KEY)]
exp = [bld, intr, shell, croom] + anim + marks
names = {bld: NAME, intr: NAME + "_Interior"}
old = {}
for o, n in names.items(): old[o] = o.name; o.name = n
for o in anim: old[o] = o.name; o.name = o.name.replace("ANIM_" + KEY, NAME + "_Anim")
for o in marks: old[o] = o.name; o.name = o.name.replace("MKX_", "MK_")
try:
    for o in sc.objects: o.select_set(o in exp); o.hide_set(False) if o in exp else None
    bpy.context.view_layer.objects.active = bld
    bpy.ops.export_scene.fbx(filepath=os.path.join(DST, NAME + ".fbx"), use_selection=True, object_types={"MESH", "EMPTY"}, apply_unit_scale=True,
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False, colors_type="LINEAR", path_mode="STRIP")
finally:
    for o, n in old.items(): o.name = n
json.dump(dict(name=NAME, key=KEY, f=c["f"], bscale=c.get("bscale", 1.0), dims=list(bld.dimensions), door=D, room=info["room"], loft=L, socket=info["socket"], props=props, anim=extra),
          open(os.path.join(DST, NAME + ".json"), "w"), indent=1)
print("[s3]", NAME, "exported", len(exp), "objects; shell tris", len(shell.data.polygons), "room col faces", len(cmesh.polygons), "props", len(props))
