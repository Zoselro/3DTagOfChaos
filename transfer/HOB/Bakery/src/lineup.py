import bpy, math, mathutils, os
sc = bpy.data.scenes["BK_Inspect"]
objs = [o for o in sc.objects if o.type == 'MESH']
pts = [o.matrix_world @ mathutils.Vector(c) for o in objs for c in o.bound_box]
mn = mathutils.Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
mx = mathutils.Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
c = (mn + mx) / 2
cam = bpy.data.objects.get("BKCam") or bpy.data.objects.new("BKCam", bpy.data.cameras.new("BKCam"))
if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = (mx.x - mn.x) * 1.05
for name, rot, loc in [("front", (math.radians(80), 0, 0), (c.x, mn.y - 10, c.z + 1.5)), ("back", (math.radians(80), 0, math.radians(180)), (c.x, mx.y + 10, c.z + 1.5))]:
    cam.rotation_euler = rot; cam.location = loc
    if "BKSun" not in bpy.data.objects:
        s = bpy.data.objects.new("BKSun", bpy.data.lights.new("BKSun", 'SUN')); sc.collection.objects.link(s); s.rotation_euler = (0.8, 0.2, 0.6); s.data.energy = 3
    if sc.world is None: sc.world = bpy.data.worlds.new("BKW")
    sc.world.use_nodes = True; bg = next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[1].default_value = 1.0
    try: sc.render.engine = 'BLENDER_EEVEE_NEXT'
    except TypeError:
        try: sc.render.engine = 'BLENDER_EEVEE'
        except TypeError as e: print(e)
    sc.render.resolution_x = 2000; sc.render.resolution_y = 520
    sc.render.filepath = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work\_preview", "lineup_%s.png" % name)
    bpy.ops.render.render(write_still=True, scene=sc.name)
    print("rendered", name, sc.render.engine)
