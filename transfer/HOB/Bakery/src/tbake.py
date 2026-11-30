import bpy, numpy as np, time
sc = bpy.data.scenes["BK_Fruit"]; bpy.context.window.scene = sc
hi = sc.objects["HI_Fruit"]; lo = sc.objects["LO_Fruit"]
hi.hide_set(False); hi.hide_render = False
print("hi visible", hi.visible_get(), "sel", hi.select_get(), "lo uv", len(lo.data.uv_layers), "hi uv", [u.name for u in hi.data.uv_layers])
for o in sc.objects: o.select_set(False)
hi.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo
ml = lo.data.materials[0]; nt = ml.node_tree
for dev in ("GPU", "CPU"):
    sc.cycles.device = dev
    im = bpy.data.images.new("T_" + dev, 512, 512)
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = im
    for n in nt.nodes: n.select = n == t
    nt.nodes.active = t
    t0 = time.time(); bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, use_selected_to_active=True, cage_extrusion=0.1, max_ray_distance=0.8, margin=4)
    a = np.array(im.pixels[:]).reshape(-1, 4)[:, :3]
    print(dev, "%.1fs" % (time.time() - t0), a.mean(0).round(3))
    nt.nodes.remove(t)
hi.hide_set(True); hi.hide_render = True
