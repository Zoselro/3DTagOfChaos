import bpy, json, os, math
from mathutils import Vector as V
exec(CFG)
KEY = "KEYNAME"; c = K[KEY]
WORK = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
info = json.load(open(WORK + "/build.json")); D = info["door"]
sc = bpy.data.scenes["BK_" + KEY]
for o in sc.objects: o.hide_render = not (o.name.startswith(("BLD_", "INT_", "ANIM_")))
cx = (D["xa"] + D["xb"]) / 2
cam = bpy.data.objects.new("ShotCam", bpy.data.cameras.new("ShotCam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 28
sun = bpy.data.objects.new("ShotSun", bpy.data.lights.new("ShotSun", "SUN")); sc.collection.objects.link(sun); sun.rotation_euler = (0.9, 0.3, 0.4); sun.data.energy = 3
if sc.world is None: sc.world = bpy.data.worlds.new("w")
sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs[1].default_value = 0.8
sc.render.engine = "CYCLES"; sc.cycles.samples = 12; sc.render.resolution_x = 640; sc.render.resolution_y = 480
for nm, loc in (("front", (cx + 3.0, D["yfront"] - 7.5, 1.6)), ("side", (cx + 7.0, D["yfront"] - 2.0, 1.2))):
    cam.location = loc
    d = V((cx, D["yfront"] + 0.5, D["zb"] + 0.6)) - V(loc); cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = "/home/user/Blender/sfx_preview/bk2/door_%s_%s.png" % (KEY, nm); bpy.ops.render.render(write_still=True, scene=sc.name)
bpy.data.objects.remove(cam); bpy.data.objects.remove(sun)
print("[shot] done")
