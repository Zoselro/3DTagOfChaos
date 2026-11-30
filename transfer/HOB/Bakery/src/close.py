import bpy, os, math
from mathutils import Vector as V
KEY = "KEYNAME"; OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY); sc = bpy.data.scenes["BK_" + KEY]
for o in list(sc.objects):
    if o.name.startswith("PV_"): o.hide_render = not o.name.startswith(("PV_Sun", "PV_Cam"))
cam = sc.objects.get("PV_Cam") or bpy.data.objects.new("PV_Cam", bpy.data.cameras.new("PV_Cam"))
if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
sc.camera = cam
mk = bpy.data.objects.get("PV_mark")
if mk is None:
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.12); mk = bpy.context.active_object; mk.name = "PV_mark"
    if mk.name not in sc.collection.objects: sc.collection.objects.link(mk)
mk.location = V(HUB); mk.hide_render = False
n = V(NRM).normalized(); cam.data.type = "ORTHO"; cam.data.ortho_scale = SIZE
cam.location = V(HUB) + n * 20; cam.rotation_euler = (-n).to_track_quat("-Z", "Y").to_euler()
sc.render.engine = "CYCLES"; sc.render.resolution_x = 600; sc.render.resolution_y = 600; sc.cycles.samples = 12
if not sc.world:
    w = bpy.data.worlds.new("BKW"); sc.world = w
if "PV_Sun" not in sc.objects:
    sun = bpy.data.objects.new("PV_Sun", bpy.data.lights.new("PV_Sun", "SUN")); sun.data.energy = 3; sun.rotation_euler = (0.85, 0.15, -0.5); sc.collection.objects.link(sun)
bl = sc.objects.get("ANIM_" + KEY + "_Blades")
if bl: bl.rotation_mode = "AXIS_ANGLE"; bl.rotation_axis_angle = (math.radians(ROT), n.x, n.y, n.z)
mk.hide_render = True
sc.render.filepath = os.path.join(OUT, "close.png"); bpy.ops.render.render(write_still=True)
if bl: bl.rotation_axis_angle = (0, n.x, n.y, n.z)
