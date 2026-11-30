# 조각 FBX 미리보기(첫 프레임·마지막 프레임) — Cycles CPU 저해상도. 사용: python3.13 prev.py <fbx> <outpng_prefix>
import bpy, sys, math
from mathutils import Vector
fbx, outp = sys.argv[-2], sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
bpy.ops.import_scene.fbx(filepath=fbx)
meshes = [o for o in sc.objects if o.type == 'MESH']
acts = [o.animation_data.action for o in sc.objects if o.animation_data and o.animation_data.action]
end = int(max(a.frame_range[1] for a in acts)) if acts else 1
sc.frame_set(1)
pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
cen = (lo + hi) / 2; size = max((hi - lo).length, 0.5)
for m in bpy.data.materials:
    m.use_nodes = True
    pb = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if pb is None: continue
    nm = m.name.lower()
    col = (0.55, 0.42, 0.3) if "inner" in nm else (0.9, 0.6, 0.7) if "pink" in nm else (0.35, 0.6, 0.3) if any(k in nm for k in ("leaf", "foliage", "grass", "pine", "moss")) else \
          (0.85, 0.7, 0.3) if "gold" in nm else (0.8, 0.2, 0.2) if any(k in nm for k in ("berry", "red", "cherry", "apple")) else (0.75, 0.68, 0.6)
    pb.inputs["Base Color"].default_value = (*col, 1)
g = bpy.data.meshes.new("g"); R = size * 4; z = lo.z
g.from_pydata([(-R + cen.x, -R + cen.y, z), (R + cen.x, -R + cen.y, z), (R + cen.x, R + cen.y, z), (-R + cen.x, R + cen.y, z)], [], [(0, 1, 2, 3)])
sc.collection.objects.link(bpy.data.objects.new("g", g))
cd = bpy.data.cameras.new("c"); cam = bpy.data.objects.new("c", cd); sc.collection.objects.link(cam); sc.camera = cam
d = Vector((0.8, -1.1, 0.75)).normalized(); cam.location = cen + d * size * 1.7
cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); cd.lens = 35
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", 'SUN')); sun.data.energy = 4; sun.rotation_euler = (0.8, 0.2, 0.6); sc.collection.objects.link(sun)
if sc.world is None: sc.world = bpy.data.worlds.new("w")
sc.world.color = (0.5, 0.55, 0.62)
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 6; sc.cycles.use_denoising = False
sc.render.resolution_x, sc.render.resolution_y = 300, 220
for f in (1, end):
    sc.frame_set(f); sc.render.filepath = "%s_%02d.png" % (outp, 0 if f == 1 else 1); bpy.ops.render.render(write_still=True)
print("PREV", end)
