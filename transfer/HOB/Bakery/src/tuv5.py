import bpy, numpy as np, math
lo = bpy.data.objects["LO_Fruit"]; sc = lo.users_scene[0]; bpy.context.window.scene = sc
def rng(tag):
    me = lo.data; u = np.zeros(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", u); u = u.reshape(-1, 3, 2)
    a = np.abs(np.cross(u[:, 1] - u[:, 0], u[:, 2] - u[:, 0])).sum() / 2
    print(tag, u.reshape(-1,2).min(0).round(3), u.reshape(-1,2).max(0).round(3), "area %.3f" % a)
win = bpy.context.window
area = next(a for a in win.screen.areas if a.type == "DOPESHEET_EDITOR"); old = area.ui_type
for o in sc.objects: o.select_set(o == lo)
bpy.context.view_layer.objects.active = lo
import bmesh
bm = bmesh.new(); bm.from_mesh(lo.data); n0 = len(bm.faces)
bmesh.ops.dissolve_degenerate(bm, dist=1e-4, edges=bm.edges)
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_area() < 1e-7], context="FACES")
bmesh.ops.triangulate(bm, faces=bm.faces)
print("faces", n0, "->", len(bm.faces)); bm.to_mesh(lo.data); bm.free()
try:
    area.ui_type = "UV"
    reg = next(r for r in area.regions if r.type == "WINDOW")
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.0, area_weight=0.0, scale_to_bounds=False)
        bpy.ops.object.mode_set(mode="OBJECT"); rng("smart"); bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.uv.select_all(action="SELECT")
        bpy.ops.uv.pack_islands(udim_source="CLOSEST_UDIM", rotate=True, margin_method="FRACTION", margin=20 / 4096, shape_method="CONCAVE")
        bpy.ops.object.mode_set(mode="OBJECT"); rng("pack")
finally:
    area.ui_type = old
