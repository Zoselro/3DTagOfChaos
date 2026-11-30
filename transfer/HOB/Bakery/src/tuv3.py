import bpy, numpy as np, math
lo = bpy.data.objects["LO_Fruit"]; sc = lo.users_scene[0]; bpy.context.window.scene = sc
def rng(tag):
    me = lo.data; u = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", u); u = u.reshape(-1, 3, 2)
    a = np.abs(np.cross(u[:, 1] - u[:, 0], u[:, 2] - u[:, 0])).sum() / 2
    print(tag, u.reshape(-1,2).min(0).round(3), u.reshape(-1,2).max(0).round(3), "area %.3f" % a)
print([p.identifier for p in bpy.ops.uv.pack_islands.get_rna_type().properties])
print([e.identifier for e in bpy.ops.uv.pack_islands.get_rna_type().properties["udim_source"].enum_items])
rng("start")
win = bpy.context.window; area = next(a for a in win.screen.areas if a.type == "VIEW_3D"); reg = next(r for r in area.regions if r.type == "WINDOW")
for o in sc.objects: o.select_set(o == lo)
bpy.context.view_layer.objects.active = lo
with bpy.context.temp_override(window=win, area=area, region=reg):
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT")
    for src in [e.identifier for e in bpy.ops.uv.pack_islands.get_rna_type().properties["udim_source"].enum_items]:
        r = bpy.ops.uv.pack_islands(udim_source=src, rotate=True, margin_method="FRACTION", margin=20 / 4096, shape_method="CONCAVE")
        bpy.ops.object.mode_set(mode="OBJECT"); rng("pack " + src + str(r)); bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
