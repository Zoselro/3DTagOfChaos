import os, bpy
root = r"F:\3DTagOfChaos\베이커리 맵\_work"
for d, ds, fs in os.walk(root):
    if "_preview" in d: continue
    for f in fs: print(os.path.join(d, f)[len(root):], os.path.getsize(os.path.join(d, f)) // 1024)
print([s.name for s in bpy.data.scenes], bpy.app.version_string, bpy.data.filepath)
for o in bpy.data.scenes["BK_Inspect"].objects: print(o.name, o.type, len(o.data.polygons) if o.type=='MESH' else '', [m.name for m in o.data.materials] if o.type=='MESH' else '')
