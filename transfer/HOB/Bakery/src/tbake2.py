import bpy, numpy as np, time
sc = bpy.data.scenes["BK_Fruit"]; bpy.context.window.scene = sc
hi = sc.objects["HI_Fruit"]; lo = sc.objects["LO_Fruit"]
hi.hide_set(False); hi.hide_render = False
for o in sc.objects: o.select_set(False)
hi.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo
print("selected", [o.name for o in bpy.context.selected_objects], "active", bpy.context.active_object.name, "win scene", bpy.context.window.scene.name, "ctx scene", bpy.context.scene.name)
ml = lo.data.materials[0]; nt = ml.node_tree
sc.cycles.device = "GPU"
for ext, mrd in ((0.1, 0.8), (0.3, 0.0)):
    for typ in ("NORMAL", "EMIT", "DIFFUSE"):
        im = bpy.data.images.new("T", 256, 256)
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = im
        for n in nt.nodes: n.select = n == t
        nt.nodes.active = t
        with bpy.context.temp_override(scene=sc, view_layer=sc.view_layers[0], active_object=lo, selected_objects=[hi, lo]):
            bpy.ops.object.bake(type=typ, use_selected_to_active=True, cage_extrusion=ext, max_ray_distance=mrd, margin=2)
        a = np.array(im.pixels[:]).reshape(-1, 4)
        print(ext, mrd, typ, a.mean(0).round(3))
        nt.nodes.remove(t); bpy.data.images.remove(im)
hi.hide_set(True); hi.hide_render = True
