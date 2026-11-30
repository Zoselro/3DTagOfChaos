import bpy, numpy as np, math
lo = bpy.data.objects["LO_Fruit"]; sc = lo.users_scene[0]; bpy.context.window.scene = sc
def rng(tag):
    me = lo.data; u = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", u); u = u.reshape(-1, 2)
    print(tag, u.min(0).round(3), u.max(0).round(3), len(np.unique(u.round(4), axis=0)), "loops", len(me.loops))
rng("start")
win = bpy.context.window; area = next(a for a in win.screen.areas if a.type == "VIEW_3D"); reg = next(r for r in area.regions if r.type == "WINDOW")
for o in sc.objects: o.select_set(o == lo)
bpy.context.view_layer.objects.active = lo
with bpy.context.temp_override(window=win, area=area, region=reg):
    print(bpy.ops.object.mode_set(mode="EDIT"), lo.mode)
    bpy.ops.mesh.select_all(action="SELECT")
    print(bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.0, area_weight=0.0, scale_to_bounds=False))
    bpy.ops.object.mode_set(mode="OBJECT"); rng("smart"); bpy.ops.object.mode_set(mode="EDIT")
    print(bpy.ops.uv.select_all(action="SELECT"))
    print(bpy.ops.uv.pack_islands(rotate=True, margin_method="FRACTION", margin=20 / 4096, shape_method="CONCAVE"))
    bpy.ops.object.mode_set(mode="OBJECT"); rng("pack")
