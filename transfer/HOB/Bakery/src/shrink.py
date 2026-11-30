import bpy, os
root = r"F:\3DTagOfChaos\베이커리 맵"
out = os.path.join(root, "_work", "_preview"); os.makedirs(out, exist_ok=True)
for n in ["베이커리 맵 배치도.png", "베이커리 맵 구상도.png", "보조 오브젝트.png"]:
    img = bpy.data.images.load(os.path.join(root, n))
    w, h = img.size
    s = min(1.0, 1400 / max(w, h))
    img.scale(max(1, int(w * s)), max(1, int(h * s)))
    p = os.path.join(out, n.replace(" ", "_"))
    img.filepath_raw = p; img.file_format = 'PNG'; img.save()
    print(n, w, h, "->", img.size[0], img.size[1])
    bpy.data.images.remove(img)
