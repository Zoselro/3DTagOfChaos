# 미리보기: 문 앞(바깥) · 문 안에서 안쪽 · 방 구석 위에서(외관 숨김 없이) · 단면(외관 숨김)
import bpy, os, math, json, sys
from mathutils import Vector as V
exec(CFG)
KEY = "KEYNAME"; OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
info = json.load(open(OUT + "/build.json")); sc = bpy.data.scenes["BK_" + KEY]; bpy.context.window.scene = sc
SB = K[KEY].get("bscale", 1.0)   # B안: 카메라·조명 거리를 같은 배율로
sys.path.insert(0, r"F:\3DTagOfChaos\베이커리 맵\_work\hobsrc")
import importlib, lib; importlib.reload(lib)
PAL = dict(lib.PAL); PAL.update({"Plank": (0.72, 0.50, 0.30), "PlankDark": (0.52, 0.33, 0.18), "StoneTile": (0.85, 0.82, 0.78), "Pane": (0.62, 0.84, 0.96)})
for m in bpy.data.materials:
    if m.name.startswith(("HOBHQ_", "HOB_")):
        n = m.name.split("_", 1)[1].split(".")[0]; m.use_nodes = True
        b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
        col = PAL.get(n, (0.8, 0.8, 0.8)); b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Roughness"].default_value = 0.6
        b.inputs["Metallic"].default_value = 0.7 if n == "Gold" else 0
        if n == "Glow": b.inputs["Emission Color"].default_value = (1, 0.7, 0.4, 1); b.inputs["Emission Strength"].default_value = 4
# 외관 재질(구운 텍스처)
bld = sc.objects["BLD_" + KEY]; ml = bld.data.materials[0]; ml.use_nodes = True; nt = ml.node_tree
if not any(n.type == "TEX_IMAGE" for n in nt.nodes):
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    def img(nm, col):
        im = bpy.data.images.load(os.path.join(OUT, KEY + "_" + nm + ".png"), check_existing=True)
        if not col: im.colorspace_settings.name = "Non-Color"
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = im; return t
    nt.links.new(img("albedo", 1).outputs[0], b.inputs["Base Color"]); nt.links.new(img("rough", 0).outputs[0], b.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(img("normal", 0).outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], b.inputs["Normal"])
for o in list(sc.objects):
    if o.name.startswith("PV_"): bpy.data.objects.remove(o, do_unlink=True)
sun = bpy.data.objects.new("PV_Sun", bpy.data.lights.new("PV_Sun", "SUN")); sun.data.energy = 3.0; sun.rotation_euler = (0.85, 0.15, -0.5); sc.collection.objects.link(sun)
w = bpy.data.worlds.get("BKW") or bpy.data.worlds.new("BKW"); w.use_nodes = True
next(n for n in w.node_tree.nodes if n.type == "BACKGROUND").inputs[1].default_value = 0.6; sc.world = w
RL, RH = info["room"]["lo"], info["room"]["hi"]; D = info["door"]
for i, p in enumerate([((RL[0] * 0.7 + RH[0] * 0.3), (RL[1] + RH[1]) / 2, RL[2] + 2.2 * SB), ((RL[0] * 0.3 + RH[0] * 0.7), (RL[1] + RH[1]) / 2, RL[2] + 2.2 * SB)] + ([((info["loft"]["deck_lo"][0] + info["loft"]["deck_hi"][0]) / 2, (info["loft"]["deck_lo"][1] + info["loft"]["deck_hi"][1]) / 2, info["loft"]["zd"] + 1.8)] if info["loft"] else [])):
    l = bpy.data.objects.new("PV_L%d" % i, bpy.data.lights.new("PV_L%d" % i, "POINT")); l.data.energy = 90 * SB * SB * (4.0 if SB > 1 else 1.0); l.data.color = (1, 0.85, 0.65); l.location = p; sc.collection.objects.link(l)
# 소품(있으면) 불러오기
pj = OUT + "/props.json"
if os.path.exists(pj):
    for pr in json.load(open(pj)):
        fbx = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work\props", pr["p"] + ".fbx")
        if not os.path.exists(fbx):
            fbx = os.path.join(r"F:\3DTagOfChaos\TagOfChaos\Assets\09. Environment\HeavenOfBakery\HQ\Models", pr["p"] + ".fbx")
        if not os.path.exists(fbx): continue
        before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=fbx)
        for o in set(bpy.data.objects) - before:
            o.name = "PV_" + o.name
            if o.name not in sc.collection.objects:
                for cc in o.users_collection: cc.objects.unlink(o)
                sc.collection.objects.link(o)
            if o.parent is None: o.location = V(pr["pos"]); o.rotation_euler[2] += math.radians(pr["yaw"])
# B안 키 비교: 술래(빨강 6.47 m)를 문 안쪽에, 쿠키(파랑 2.27 m)를 문 안쪽 옆과 다락 위에
def _fig(nm, x, y, z, h, r, col):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=h, location=(x, y, z + h / 2))
    o = bpy.context.active_object; o.name = "PV_" + nm
    m = bpy.data.materials.new("PV_M_" + nm); m.use_nodes = True; next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*col, 1)
    o.data.materials.append(m)
    if o.name not in sc.collection.objects:
        for cc in o.users_collection: cc.objects.unlink(o)
        sc.collection.objects.link(o)
if SB > 1.0:
    _mx = (RL[0] + RH[0]) / 2; _my = RL[1] + (RH[1] - RL[1]) * 0.55
    _fig("Seeker", _mx - 2.0, _my, RL[2], 6.47, 1.0, (0.9, 0.15, 0.1))
    _fig("Cookie", _mx + 1.5, _my, RL[2], 2.27, 0.45, (0.15, 0.35, 0.9))
    if info["loft"]:
        Lf = info["loft"]; _fig("CookieLoft", (Lf["deck_lo"][0] + Lf["deck_hi"][0]) / 2, (Lf["deck_lo"][1] + Lf["deck_hi"][1]) / 2, Lf["zd"], 2.27, 0.45, (0.15, 0.35, 0.9))
for _o in sc.objects:   # s3 뒤에 돌리면 충돌체(COL_·SHELL_)가 방 면과 겹쳐 검게 보였다 — 그리기에서 뺀다
    if _o.name.startswith(("COL_", "SHELL_", "MK_")) or "_COL" in _o.name: _o.hide_render = True
cam = bpy.data.objects.new("PV_Cam", bpy.data.cameras.new("PV_Cam")); sc.collection.objects.link(cam); sc.camera = cam
sc.render.engine = "CYCLES"; sc.cycles.samples = 20; sc.render.resolution_x = 800; sc.render.resolution_y = 600
try: sc.cycles.use_denoising = True
except Exception: pass
cxr = (D["xa"] + D["xb"]) / 2
shots = {"out": ((cxr + 2.5 * SB, D["yfront"] - 7.5 * SB, D["zb"] + 2.2 * SB), (cxr, D["yfront"], D["zb"] + 1.6 * SB), 30),
         "in": ((cxr, RL[1] + 0.3, RL[2] + 1.7 * SB), (cxr * 0.5 + (RL[0] + RH[0]) / 4, RH[1], RL[2] + 2.2 * SB), 16),
         "back": ((RH[0] - 0.4, RH[1] - 0.4, RH[2] - 0.6), (cxr, RL[1], RL[2] + 1.0), 14)}
for nm, (p, t, lens) in shots.items():
    cam.location = V(p); cam.rotation_euler = (V(t) - V(p)).to_track_quat("-Z", "Y").to_euler(); cam.data.lens = lens; cam.data.clip_start = 0.05
    sc.render.filepath = os.path.join(OUT, "pv2_%s.png" % nm); bpy.ops.render.render(write_still=True, scene=sc.name)
print("rendered")
