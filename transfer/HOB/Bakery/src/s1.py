# K1: 원본 → 크기 맞춤 → 줄인 메시 + 새 UV(여백) → GPU로 원본 텍스처 굽기 (사용자 장면은 건드리지 않음)
import bpy, bmesh, glob, os, math, time, json
from mathutils import Vector as V
exec(CFG)
KEY = "KEYNAME"; TRIS = 110000; TEX = 4096; TEX2 = 2048; MARGIN = 16
c = K[KEY]; WORK = r"F:\3DTagOfChaos\베이커리 맵\_work"; d = glob.glob(os.path.join(WORK, c["dir"], "*"))[0]
OUT = os.path.join(WORK, "out", KEY); os.makedirs(OUT, exist_ok=True)
sc = bpy.data.scenes.get("BK_" + KEY)
if sc: bpy.data.scenes.remove(sc)
for o in list(bpy.data.objects):
    if o.name.startswith(("HI_" + KEY, "LO_" + KEY)): bpy.data.objects.remove(o, do_unlink=True)
sc = bpy.data.scenes.new("BK_" + KEY); bpy.context.window.scene = sc
for m in list(bpy.data.meshes):
    if m.users == 0: bpy.data.meshes.remove(m)
before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=glob.glob(d + "/*.fbx")[0])
new = [o for o in bpy.data.objects if o not in before]
hi = [o for o in new if o.type == "MESH"][0]
for o in new:
    if o != hi: bpy.data.objects.remove(o, do_unlink=True)
hi.name = "HI_" + KEY
me = hi.data; mw = hi.matrix_world.copy(); me.transform(mw); hi.matrix_world.identity()
vs = [v.co for v in me.vertices]
mn = V((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); mx = V((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
s = 14.0 / (mx.x - mn.x) * c["f"]; cx, cy = (mn.x + mx.x) / 2, (mn.y + mx.y) / 2
for v in me.vertices: v.co = V(((v.co.x - cx) * s, (v.co.y - cy) * s, (v.co.z - mn.z) * s))
me.update()
json.dump(dict(cx=cx, cy=cy, mnz=mn.z, s=s, f=c["f"]), open(OUT + "/meta.json", "w"))
def tex(suf): return [f for f in glob.glob(d + "/*.png") if f.endswith("texture%s.png" % suf)][0]
m = bpy.data.materials.new("SRC_" + KEY); m.use_nodes = True; nt = m.node_tree
b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
def img(p, col):
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(p, check_existing=True); t.interpolation = "Cubic"
    if not col: t.image.colorspace_settings.name = "Non-Color"
    return t
tb = img(tex(""), 1); nt.links.new(tb.outputs[0], b.inputs["Base Color"])
tr = img(tex("_roughness"), 0); nt.links.new(tr.outputs[0], b.inputs["Roughness"])
tm = img(tex("_metallic"), 0); tm.name = "METAL"
nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(img(tex("_normal"), 0).outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], b.inputs["Normal"])
b.inputs["Metallic"].default_value = 0
me.materials.clear(); me.materials.append(m)
lo = hi.copy(); lo.data = me.copy(); lo.name = "LO_" + KEY; sc.collection.objects.link(lo)
tris = sum(len(p.vertices) - 2 for p in lo.data.polygons)
mod = lo.modifiers.new("dec", "DECIMATE"); mod.ratio = TRIS / tris; mod.use_collapse_triangulate = True
for o in sc.objects: o.select_set(False)
bpy.context.view_layer.objects.active = lo; lo.select_set(True)
bpy.ops.object.modifier_apply(modifier="dec")
while len(lo.data.uv_layers): lo.data.uv_layers.remove(lo.data.uv_layers[0])
lo.data.uv_layers.new(name="UVMap")
# UV: 줄인 Meshy 메시는 면 방향이 거칠어 섬이 1만 개 넘게 쪼개진다 → 매끈하게 다듬은 사본(같은 위상)에서 펼친 UV를 그대로 복사
import numpy as np
sm = lo.copy(); sm.data = lo.data.copy(); sm.name = "UVSM_" + KEY; sc.collection.objects.link(sm)
md = sm.modifiers.new("s", "SMOOTH"); md.factor = 1.0; md.iterations = 40
for o in sc.objects: o.select_set(o == sm)
bpy.context.view_layer.objects.active = sm; bpy.ops.object.modifier_apply(modifier="s")
win = bpy.context.window; area = next(a for a in win.screen.areas if a.type == "VIEW_3D"); reg = next(r for r in area.regions if r.type == "WINDOW")
with bpy.context.temp_override(window=win, area=area, region=reg, active_object=sm, object=sm, selected_objects=[sm], selected_editable_objects=[sm]):
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.0, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    # CONCAVE/CONVEX 묶기는 이 Blender(5.2)에서 섬이 많으면 UV가 0으로 무너짐 → AABB(회전 없음)
    bpy.ops.uv.pack_islands(shape_method="AABB", rotate=False, margin_method="FRACTION", margin=(MARGIN - 6) / TEX)
    bpy.ops.object.mode_set(mode="OBJECT")
_uv = np.zeros(len(sm.data.loops) * 2); sm.data.uv_layers.active.data.foreach_get("uv", _uv)
lo.data.uv_layers.active.data.foreach_set("uv", _uv); bpy.data.objects.remove(sm, do_unlink=True)
_t = _uv.reshape(-1, 3, 2); _area = np.abs(np.cross(_t[:, 1] - _t[:, 0], _t[:, 2] - _t[:, 0])).sum() / 2
print("uv area %.3f" % _area, _uv.min().round(3), _uv.max().round(3))
assert _uv.max() <= 1.0001 and _uv.min() >= -0.0001 and _area > 0.15, "uv bad %.3f" % _area
for p in lo.data.polygons: p.use_smooth = True
ml = bpy.data.materials.new(c["unity"] + "_Ext"); ml.use_nodes = True
lo.data.materials.clear(); lo.data.materials.append(ml)
try: sc.render.engine = "CYCLES"
except TypeError as e: print(e)
pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices()
for dv in pr.devices: dv.use = dv.type == "OPTIX"
sc.cycles.device = "GPU"; sc.cycles.samples = 1
for o in sc.objects: o.select_set(False)
hi.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo
bk = sc.render.bake; bk.use_selected_to_active = True; bk.cage_extrusion = 0.10; bk.max_ray_distance = 0.8; bk.margin = MARGIN; bk.margin_type = "EXTEND"
def bake(kind, name, size, cs):
    im = bpy.data.images.new(name, size, size, alpha=False); im.colorspace_settings.name = cs
    lnt = ml.node_tree
    t = lnt.nodes.get("BAKE") or lnt.nodes.new("ShaderNodeTexImage"); t.name = "BAKE"; t.image = im
    for n in lnt.nodes: n.select = n == t
    lnt.nodes.active = t
    if kind == "DIFFUSE": bk.use_pass_direct = False; bk.use_pass_indirect = False; bk.use_pass_color = True
    t0 = time.time(); bpy.ops.object.bake(type=kind)
    im.filepath_raw = os.path.join(OUT, name + ".png"); im.file_format = "PNG"; im.save()
    print("  bake", kind, size, "%.0fs" % (time.time() - t0))
    return im
bake("DIFFUSE", KEY + "_albedo", TEX, "sRGB")
bake("NORMAL", KEY + "_normal", TEX, "Non-Color")
bake("ROUGHNESS", KEY + "_rough", TEX2, "Non-Color")
# 금속 맵: 금속 텍스처를 잠깐 Emission으로 이어 EMIT로 굽기
ol = [l for l in nt.links if l.to_socket == b.inputs["Emission Color"]]
nt.links.new(tm.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 1.0
bake("EMIT", KEY + "_metal", TEX2, "Non-Color")
b.inputs["Emission Strength"].default_value = 0.0
for l in list(nt.links):
    if l.to_socket == b.inputs["Emission Color"]: nt.links.remove(l)
# 원본은 메모리에서 지우고(7채 × 64만 삼각형이 쌓이면 Blender가 죽음) 줄인 메시는 .blend로 저장
_hm = hi.data; bpy.data.objects.remove(hi, do_unlink=True); bpy.data.meshes.remove(_hm)
for _im in list(bpy.data.images):
    if _im.users == 0 or _im.name.startswith("Meshy_AI"): bpy.data.images.remove(_im)
ml.node_tree.nodes.remove(ml.node_tree.nodes["BAKE"])
bpy.data.libraries.write(os.path.join(OUT, "lo.blend"), {lo}, fake_user=True, compress=True)
print("[s1]", KEY, "s %.3f" % s, "saved lo.blend", "tris", sum(len(p.vertices) - 2 for p in lo.data.polygons), "size", [round(v, 2) for v in lo.dimensions])
bpy.context.window.scene = bpy.data.scenes.get("Scene") or bpy.data.scenes[0]
