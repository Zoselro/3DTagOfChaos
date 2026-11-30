# 구운 텍스처로 외관 재질 구성 + 미리보기 렌더
import bpy, os, math
from mathutils import Vector as V
exec(CFG)
KEY = "KEYNAME"; c = K[KEY]; OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
sc = bpy.data.scenes.get("BK_" + KEY) or bpy.data.scenes.get("BK_Work"); sc.name = "BK_" + KEY
lo = next(o for o in sc.objects if o.name.startswith("LO_"))
ml = lo.data.materials[0]; nt = ml.node_tree
for n in list(nt.nodes):
    if n.type not in ("OUTPUT_MATERIAL", "BSDF_PRINCIPLED"): nt.nodes.remove(n)
b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
def img(name, col):
    p = os.path.join(OUT, KEY + "_" + name + ".png"); im = bpy.data.images.load(p, check_existing=True); im.reload()
    if not col: im.colorspace_settings.name = "Non-Color"
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = im; return t
nt.links.new(img("albedo", 1).outputs[0], b.inputs["Base Color"])
nt.links.new(img("rough", 0).outputs[0], b.inputs["Roughness"])
nt.links.new(img("metal", 0).outputs[0], b.inputs["Metallic"])
nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(img("normal", 0).outputs[0], nm.inputs["Color"]); nt.links.new(nm.outputs[0], b.inputs["Normal"])
if PREVIEW:
    cam = bpy.data.objects.get("BKCam2") or bpy.data.objects.new("BKCam2", bpy.data.cameras.new("BKCam2"))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    sun = bpy.data.objects.get("BKSun") or bpy.data.objects.new("BKSun", bpy.data.lights.new("BKSun", "SUN"))
    sun.rotation_euler = (0.8, 0.2, 0.6); sun.data.energy = 3
    if sun.name not in sc.collection.objects: sc.collection.objects.link(sun)
    w = bpy.data.worlds.get("BKW") or bpy.data.worlds.new("BKW"); w.use_nodes = True
    next(n for n in w.node_tree.nodes if n.type == "BACKGROUND").inputs[1].default_value = 1.0
    sc.world = w
    sc.camera = cam; cam.data.type = "PERSP"; cam.data.lens = 40
    dim = lo.dimensions; H = dim.z
    sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.device = "GPU"
    sc.render.resolution_x = 1200; sc.render.resolution_y = 900
    for nm_, ang in VIEWS:
        a = math.radians(ang); r = max(dim.x, dim.z) * 1.55
        cam.location = V((math.sin(a) * r, -math.cos(a) * r, H * 0.55)); look = V((0, 0, H * 0.42))
        cam.rotation_euler = (look - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(OUT, "pv_%s.png" % nm_); bpy.ops.render.render(write_still=True, scene=sc.name)
print("ok", KEY)
