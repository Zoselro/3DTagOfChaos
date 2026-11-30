import zipfile, os
root = r"F:\3DTagOfChaos\베이커리 맵"
out = os.path.join(root, "_work")
os.makedirs(out, exist_ok=True)
for z in sorted(os.listdir(root)):
    if not z.endswith(".zip"): continue
    name = z[:-4]
    dst = os.path.join(out, name)
    with zipfile.ZipFile(os.path.join(root, z)) as zf:
        infos = zf.infolist()
        if not os.path.isdir(dst): zf.extractall(dst)
        print("==", name)
        for i in infos:
            print("   ", i.filename, i.file_size // 1024, "KB")
