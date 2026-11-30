import bpy, subprocess, os, tempfile
lo = bpy.data.objects["LO_Fruit"]
tmp = r"F:\3DTagOfChaos\베이커리 맵\_work\out\Fruit"
bpy.data.libraries.write(os.path.join(tmp, "lo_test.blend"), {lo}, fake_user=True)
scr = os.path.join(tmp, "hl_test.py")
open(scr, "w", encoding="utf-8").write(r'''
import bpy, numpy as np, math, os
with bpy.data.libraries.load(r"%s") as (src, dst): dst.objects = src.objects
lo = dst.objects[0]; bpy.context.scene.collection.objects.link(lo)
bpy.context.view_layer.objects.active = lo; lo.select_set(True)
def rng(tag):
    me = lo.data; u = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", u); u = u.reshape(-1, 3, 2)
    a = np.abs(np.cross(u[:, 1] - u[:, 0], u[:, 2] - u[:, 0])).sum() / 2
    print(tag, u.reshape(-1,2).min(0).round(3), u.reshape(-1,2).max(0).round(3), "area %%.3f" %% a, flush=True)
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.0, area_weight=0.0, scale_to_bounds=False)
bpy.ops.object.mode_set(mode="OBJECT"); rng("smart"); bpy.ops.object.mode_set(mode="EDIT")
import bmesh
for kw in (dict(shape_method="AABB", rotate=False), dict(shape_method="CONVEX", rotate=True, margin_method="SCALED", margin=0.002), dict(shape_method="AABB", rotate=False, scale=False)):
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.0, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    r = bpy.ops.uv.pack_islands(**kw)
    bpy.ops.object.mode_set(mode="OBJECT"); rng("pack %%s %%s" %% (kw, r))
bpy.ops.mesh.primitive_monkey_add(); m = bpy.context.active_object
bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.smart_project(); bpy.ops.uv.select_all(action="SELECT"); bpy.ops.uv.pack_islands(margin=0.01)
bpy.ops.object.mode_set(mode="OBJECT"); lo = m; rng("pack monkey")
''' % os.path.join(tmp, "lo_test.blend"))
r = subprocess.run([bpy.app.binary_path, "--background", "--factory-startup", "--python", scr], capture_output=True, text=True, timeout=900)
print("\n".join(l for l in (r.stdout + r.stderr).splitlines() if any(k in l for k in ("smart", "pack", "rror")))[-2000:])
