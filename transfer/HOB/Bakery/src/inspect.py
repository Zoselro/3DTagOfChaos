import bpy, os, glob, mathutils
work = r"F:\3DTagOfChaos\베이커리 맵\_work"
# 새 장면에서 작업(사용자 장면 보존)
sc = bpy.data.scenes.get("BK_Inspect") or bpy.data.scenes.new("BK_Inspect")
bpy.context.window.scene = sc
for o in list(sc.collection.all_objects): bpy.data.objects.remove(o, do_unlink=True)
x = 0.0
for d in sorted(os.listdir(work)):
    if d.startswith("_"): continue
    fbx = glob.glob(os.path.join(work, d, "**", "*.fbx"), recursive=True)
    if not fbx: continue
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fbx[0])
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH']
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes)
    pts = [o.matrix_world @ mathutils.Vector(c) for o in meshes for c in o.bound_box]
    mn = mathutils.Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = mathutils.Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    size = mx - mn
    mats = sorted({s.material.name for o in meshes for s in o.material_slots if s.material})
    imgs = sorted({n.image.name + "%dx%d" % tuple(n.image.size) for m in bpy.data.materials if m.node_tree for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image})
    print("==", d, "| objs", len(new), "meshes", len(meshes), "tris", tris, "size %.2f x %.2f x %.2f" % tuple(size), "min", tuple(round(v, 2) for v in mn), "| scale", tuple(round(v, 3) for v in meshes[0].scale), "| mats", mats[:4])
    for o in new:
        o.location.x += x - mn.x; o.location.y -= (mn.y + mx.y) / 2
    x += size.x + 2
print("images", imgs[:10])
