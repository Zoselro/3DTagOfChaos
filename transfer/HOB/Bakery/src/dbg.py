import bpy
sc = bpy.data.scenes["BK_Fruit"]
hi = sc.objects["HI_Fruit"]; lo = sc.objects["LO_Fruit"]
print("hi mw", [list(r) for r in hi.matrix_world], "dims", hi.dimensions[:], "parent", hi.parent)
print("lo mw", [list(r) for r in lo.matrix_world], "dims", lo.dimensions[:])
m = hi.data.materials[0]; print(m.name)
for n in m.node_tree.nodes:
    if n.type == "TEX_IMAGE": print(" img", n.image.name, n.image.size[:], n.image.has_data, n.image.filepath[-40:], [l.to_socket.name for l in n.outputs[0].links])
print("lo mat", lo.data.materials[0].name, [n.type for n in lo.data.materials[0].node_tree.nodes])
print("render engine", sc.render.engine, "layers", [vl.name for vl in sc.view_layers], "hi in vl", hi.name in bpy.context.view_layer.objects)
print("hi polys", len(hi.data.polygons), "hi mat slots", len(hi.material_slots), [s.link for s in hi.material_slots])
