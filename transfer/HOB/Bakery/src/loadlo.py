import bpy, os
WORK = r"F:\3DTagOfChaos\베이커리 맵\_work\out"
for k in ("Fruit", "Jam", "Mill", "Apple", "Almond", "Orange", "Choco"):
    if ("LO_" + k) in bpy.data.objects: continue
    sc = bpy.data.scenes.get("BK_" + k) or bpy.data.scenes.new("BK_" + k)
    with bpy.data.libraries.load(os.path.join(WORK, k, "lo.blend")) as (src, dst): dst.objects = [n for n in src.objects if n.startswith("LO_")]
    for o in dst.objects: sc.collection.objects.link(o)
print([o.name for o in bpy.data.objects if o.name.startswith("LO_")])
