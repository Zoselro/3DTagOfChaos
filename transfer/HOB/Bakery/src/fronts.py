import bpy, math, mathutils, os, json
sc = bpy.data.scenes["BK_Inspect"]; bpy.context.window.scene = sc
out = r"F:\3DTagOfChaos\베이커리 맵\_work\_preview"
meshes = sorted([o for o in sc.objects if o.type == 'MESH'], key=lambda o: o.location.x)
names = ["과일 창고", "딸기잼 공장", "밀공장", "사과 공방", "아몬드 공장", "오렌지 공방", "초콜릿 공장"]
cam = bpy.data.objects["BKCam"]; cam.data.type = 'ORTHO'
info = {}
for i, o in enumerate(meshes):
    pts = [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
    mn = mathutils.Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))); mx = mathutils.Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    w = mx.x - mn.x; s = 14.0 / w
    for other in meshes: other.hide_render = other is not o
    span = max(w, mx.z - mn.z) * 1.08
    cam.data.ortho_scale = span
    cx = (mn.x + mx.x) / 2; cz = mn.z + span / 2 - 0.02 * span
    for view, rot, loc in (("F", (math.radians(90), 0, 0), (cx, mn.y - 5, cz)), ("S", (math.radians(90), 0, math.radians(90)), (mx.x + 5, (mn.y + mx.y) / 2, cz)), ("T", (0, 0, 0), (cx, (mn.y + mx.y) / 2, mx.z + 5))):
        cam.rotation_euler = rot; cam.location = loc
        sc.render.resolution_x = 900; sc.render.resolution_y = 900
        sc.render.filepath = os.path.join(out, "b%d_%s.png" % (i, view)); bpy.ops.render.render(write_still=True, scene=sc.name)
    info[i] = dict(name=names[i], mn=list(mn), mx=list(mx), span=span, cx=cx, cz=cz, scale=s)
for o in meshes: o.hide_render = False
json.dump(info, open(os.path.join(out, "fronts.json"), "w"), ensure_ascii=False)
print(json.dumps(info, ensure_ascii=False)[:1500])
