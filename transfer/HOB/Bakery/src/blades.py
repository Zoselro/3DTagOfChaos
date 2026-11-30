# 풍차 날개를 BLD에서 떼어 ANIM_<KEY>_Blades(원점 = 바퀴 축, 회전축 = 날개 면 법선)로
import bpy, bmesh, json, os
from mathutils import Vector as V, Matrix
KEY = "KEYNAME"; OUT = os.path.join(r"F:\3DTagOfChaos\베이커리 맵\_work", "out", KEY)
sc = bpy.data.scenes["BK_" + KEY]; bld = sc.objects["BLD_" + KEY]
for o in list(sc.objects):
    if o.name.startswith("ANIM_" + KEY + "_Blades"): bpy.data.objects.remove(o, do_unlink=True)
hub = V(HUB); n = V(NRM).normalized(); DLO, DHI = DR
bm = bmesh.new(); bm.from_mesh(bld.data)
def inside(fc, dlo, dhi, rmax, frac):
    k = 0
    for v in fc.verts:
        q = v.co - hub; d = q.dot(n); r = (q - n * d).length
        if dlo <= d <= dhi and r <= rmax: k += 1
    return k >= frac * len(fc.verts)
seed = set(fc for fc in bm.faces if inside(fc, DLO, DHI, RMAX, 1.0))
# 이어진 면을 따라 넓힘(느슨한 범위): 날개 뒷면·옆면·축
L0, L1 = DLOOSE
sel = set(seed); st = list(seed)
while st:
    fc = st.pop()
    for e in fc.edges:
        for g in e.link_faces:
            if g not in sel and inside(g, L0, L1, RMAX + 0.2, 0.75): sel.add(g); st.append(g)
sel = list(sel)
# 날개 메시
nb = bmesh.new(); uvl = bm.loops.layers.uv.active; nuv = nb.loops.layers.uv.new("UVMap"); vm = {}
for fc in sel:
    vs = []
    for v in fc.verts:
        if v not in vm: vm[v] = nb.verts.new(v.co - hub)
        vs.append(vm[v])
    try: nf = nb.faces.new(vs)
    except ValueError: continue
    for l0, l1 in zip(fc.loops, nf.loops): l1[nuv].uv = l0[uvl].uv
bmesh.ops.delete(bm, geom=sel, context="FACES")
bm.to_mesh(bld.data); bm.free()
me = bpy.data.meshes.new("ANIM_" + KEY + "_Blades"); nb.to_mesh(me); nb.free()
me.materials.append(bld.data.materials[0])
for p in me.polygons: p.use_smooth = True
o = bpy.data.objects.new(me.name, me); o.location = hub; sc.collection.objects.link(o)
a = json.load(open(OUT + "/anim.json")) if os.path.exists(OUT + "/anim.json") else {}
a["blades"] = dict(hub=list(hub), axis=list(n), radius=RMAX, faces=len(sel)); json.dump(a, open(OUT + "/anim.json", "w"), indent=1)
print(KEY, "blade faces", len(sel))
